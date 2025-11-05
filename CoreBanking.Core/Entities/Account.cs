
using System.Xml.Schema;
using CoreBanking.APP.Common;
using CoreBanking.Core.Common;
using CoreBanking.Core.Enums;
using CoreBanking.Core.Events;
using CoreBanking.Core.Interfaces;
using CoreBanking.Core.ValueObjects;
namespace CoreBanking.Core.Entities;

public class Account : AggregateRoot<AccountId>, ISoftDelete
{
    public AccountId AccountId { get; private set; }
    public AccountNumber AccountNumber { get; private set; }
    public AccountType AccountType { get; private set; }
    public Money Balance { get; private set; }
    public CustomerId CustomerId { get; private set; }
    public Customer Customer { get; private set; }
    public DateTime DateOpened { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public string? DeletedBy { get; private set; }


    // Domain events collection
    private readonly List<DomainEvent> _domainEvents = new();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Navigation properties - private to enforce aggregate boundary
    private readonly List<Transaction> _transactions = new();
    public IReadOnlyCollection<Transaction> Transactions => _transactions.AsReadOnly();



    private Account() { } // EF Core needs this

    // Option 1: Keep existing constructor for internal use
    private Account(AccountNumber accountNumber, AccountType accountType, CustomerId customerId)
    {
        AccountId = AccountId.Create();
        AccountNumber = accountNumber;
        AccountType = accountType;
        CustomerId = customerId;
        Balance = new Money(0);
        DateOpened = DateTime.UtcNow;
        IsActive = true;
    }

    // Core banking operations - these are the aggregate's public API
    public Transaction Deposit(Money amount, string description = "Deposit")
    {
        if (!IsActive)
            throw new InvalidOperationException("Cannot deposit to inactive account");

        if (amount.Amount <= 0)
            throw new ArgumentException("Deposit amount must be positive");

        Balance += amount;

        var transaction = new Transaction(
            accountId: AccountId,
            type: TransactionType.Deposit,
            amount: amount,
            description: description
        );

        _transactions.Add(transaction);
        return transaction;
    }



    public Transaction Withdraw(Money amount, string description = "Withdrawal")
    {
        if (!IsActive)
            throw new InvalidOperationException("Cannot withdraw from inactive account");

        if (amount.Amount <= 0)
            throw new ArgumentException("Withdrawal amount must be positive");

        if (Balance.Amount < amount.Amount)
            throw new InvalidOperationException("Insufficient funds");

        // Special business rule for Savings accounts
        if (AccountType == AccountType.Savings && _transactions.Count(t => t.Type == TransactionType.Withdrawal) >= 6)
            throw new InvalidOperationException("Savings account withdrawal limit reached");

        Balance -= amount;

        var transaction = new Transaction(
            accountId: AccountId,
            type: TransactionType.Withdrawal,
            amount: amount,
            description: description
        );

        _transactions.Add(transaction);
        return transaction;
    }

    public static Account Create(
        CustomerId customerId,
        AccountNumber accountNumber,
        AccountType accountType,
        Money initialBalance)
    {
        // Domain validation
        if (initialBalance.Amount < 0)
            throw new InvalidOperationException("Initial balance cannot be negative");

        if (initialBalance.Amount > 1000000)
            throw new InvalidOperationException("Initial deposit too large");

        // Create account using private constructor
        var account = new Account(
            accountNumber: accountNumber,
            accountType: accountType,
            customerId: customerId
        )
        {
            Balance = initialBalance // Set initial balance after construction
        };

        // Raise domain event if needed
        account.AddDomainEvent(new AccountCreatedEvent(accountId: account.AccountId, accountNumber: account.AccountNumber, customerId: account.CustomerId, accountType: account.AccountType, initialDeposit: account.Balance));

        return account;
    }
    public Result Transfer(Money amount, Account destination, string reference, string description)
    {
        // Validate inputs
        if (destination is null)
            return Result.Failure("Destination account cannot be null");

        if (amount is null || amount.Amount <= 0)
            return Result.Failure("Transfer amount must be positive");

        if (this == destination)
            return Result.Failure("Cannot transfer to the same account");

        if (!IsActive)
            return Result.Failure("Source account is not active");

        if (!destination.IsActive)
            return Result.Failure("Destination account is not active");

        // Sufficient funds check
        if (Balance.Amount < amount.Amount)
        {
            _domainEvents.Add(new InsufficientFundsEvent(
                AccountNumber, amount, Balance, "Transfer"));

            return Result.Failure("Insufficient funds for transfer");
        }

        // Business rule: Savings account withdrawal limit
        if (AccountType == AccountType.Savings &&
            _transactions.Count(t => t.Type == TransactionType.Withdrawal) >= 6)
        {
            return Result.Failure("Savings account withdrawal limit reached");
        }

        // Execute transfer
        // Execute transfer
        var debitResult = Debit(amount, $"Transfer to {destination.AccountNumber.Value}", reference);
        if (!debitResult.IsSuccess) return debitResult;

        var creditResult = destination.Credit(amount, $"Transfer from {AccountNumber.Value}", description);
        if (!creditResult.IsSuccess) return creditResult;


        // Raise event
        var transactionId = TransactionId.Create();
        _domainEvents.Add(new MoneyTransferedEVent(
            transactionId, AccountNumber, destination.AccountNumber, amount, reference));

        return Result.Success();
    }


    public Result Debit(Money amount, string description, string reference)
    {
        if (IsDeleted)
            return Result.Failure("Cannot debit a deleted account");

        if (amount.Amount <= 0)
            return Result.Failure("Debit amount must be positive");

        if (Balance.Amount < amount.Amount)
            return Result.Failure("Insufficient funds");

        // Apply debit
        Balance -= amount;

        // Record transaction (matches your Transaction constructor)
        var transaction = new Transaction(
            AccountId,
            TransactionType.Withdrawal,
            amount,
            description,
            reference

        );

        _transactions.Add(transaction);

        // Raise domain event
        //AddDomainEvent(new AccountDebitedEvent(Id, amount, reference));

        return Result.Success();
    }

    public Result Credit(Money amount, string description, string reference)
    {
        if (IsDeleted)
            return Result.Failure("Cannot credit a deleted account");

        if (amount.Amount <= 0)
            return Result.Failure("Credit amount must be positive");

        // Apply credit
        Balance += amount;

        // Record transaction (matches your Transaction constructor)
        var transaction = new Transaction(
           AccountId,
            TransactionType.Deposit,
            amount,
            description,
            reference
        );

        _transactions.Add(transaction);

        // Raise domain event
        //AddDomainEvent(new AccountCreditedEvent(Id, amount, reference));

        return Result.Success();
    }

    public void AddDomainEvent(DomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    public void CloseAccount()
    {
        if (Balance.Amount != 0)
            throw new InvalidOperationException("Cannot close account with non-zero balance");

        IsActive = false;
    }

    public void UpdateBalance(Money newBalance)
    {
        if (!IsActive)
            throw new InvalidOperationException("Cannot update balance for inactive account.");

        Balance = newBalance;
    }
}

