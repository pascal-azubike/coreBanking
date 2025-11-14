

using CoreBanking.Core.Enums;
using CoreBanking.Core.Interfaces;
using CoreBanking.Core.ValueObjects;

namespace CoreBanking.Core.Entities
{
    public class Transaction : ISoftDelete
    {
        public TransactionId TransactionId { get; private set; }
        public AccountId AccountId { get; private set; }
        public Account Account { get; private set; }
        public TransactionType Type { get; private set; }
        public Money Amount { get; private set; }
        public string Description { get; private set; }
        public DateTime Timestamp { get; private set; }
        public string Reference { get; private set; }
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }
        public string? DeletedBy { get; private set; }

        public IReadOnlyCollection<IDomainEvent> DomainEvents => throw new NotImplementedException();

        // Add this property for archiving
        public bool IsArchived { get; private set; } = false;

        // Method for maintenance
        public void MarkAsArchived()
        {
            IsArchived = true;
        }

        private Transaction() { } // for materializing EF Core

        public Transaction(AccountId accountId, TransactionType type, Money amount, string description, string reference = "")
        {
            TransactionId = TransactionId.Create();
            AccountId = accountId;
            Type = type;
            Amount = amount;
            Description = description ?? throw new ArgumentNullException(nameof(description));
            Timestamp = DateTime.UtcNow;
            Reference = string.IsNullOrEmpty(reference) ? GenerateReference() : Reference;
        }

        private string GenerateReference()
        {
            return $"{Timestamp:yyyyMMddHHmmss}-{TransactionId.ToString().Substring(0, 8)}";
        }

        public static Transaction CreateInterestCredit(AccountId accountId, decimal interestAmount, string description)
        {
            if (interestAmount <= 0)
            {
                throw new ArgumentException("Interest amount must be positive", nameof(interestAmount));
            }
            var amount = new Money(interestAmount);

            return new Transaction(
                 accountId,
                 TransactionType.Interest,
                 amount,
                 description
                );
        }

    }
}
