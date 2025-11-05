# 🔄 Complete Execution Flow - Visual Guide

## Example: Creating a Bank Account

---

## 📊 VISUAL FLOW DIAGRAM

```
┌──────────────────────────────────────────────────────────────────────────────┐
│                         HTTP REQUEST LAYER                                  │
├──────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  🌐 Client sends:                                                            │
│     POST http://localhost:5000/api/accounts/create                         │
│     {                                                                        │
│       "customerId": "a1b2c3d4-1234-5678-9abc-123456789abc",               │
│       "accountType": "Savings",                                             │
│       "initialDeposit": 5000,                                               │
│       "currency": "NGN"                                                     │
│     }                                                                        │
│                                                                              │
└───────────────────────────────┬──────────────────────────────────────────────┘
                                │
                                ↓
┌──────────────────────────────────────────────────────────────────────────────┐
│                      STEP 1: ASP.NET CORE ROUTING                            │
├──────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  ASP.NET Core framework receives request and routes to:                    │
│                                                                              │
│  ✅ Route: /api/accounts/create                                            │
│  ✅ Controller: AccountController                                           │
│  ✅ Action: CreateAccount() [HttpPost]                                      │
│                                                                              │
│  Framework automatically:                                                    │
│    • Deserializes JSON body                                                 │
│    • Binds to CreateAccountCommand parameter                                │
│    • Injects IMediator dependency                                           │
│                                                                              │
└───────────────────────────────┬──────────────────────────────────────────────┘
                                │
                                ↓
┌──────────────────────────────────────────────────────────────────────────────┐
│                    STEP 2: ACCOUNTCONTROLLER                               │
├──────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  [ApiController]                                                             │
│  [Route("api/[controller]")]                                                │
│  public class AccountController : ControllerBase                             │
│  {                                                                           │
│      private readonly IMediator _mediator;                                  │
│                                                                              │
│      [HttpPost("create")]                                                    │
│      public async Task<IActionResult> CreateAccount(                        │
│          CreateAccountCommand command)  ← Command created from HTTP body   │
│      {                                                                       │
│          var result = await _mediator.Send(command);  ← SEND TO MEDIATR     │
│          return result.IsSuccess                                            │
│              ? Ok(result.Data)                                               │
│              : BadRequest(result.Errors);                                    │
│      }                                                                       │
│  }                                                                           │
│                                                                              │
│  ⚡ What happens here:                                                       │
│     • Controller receives HTTP request                                      │
│     • Maps JSON to CreateAccountCommand                                      │
│     • Sends command to MediatR                                              │
│     • Waits for result                                                      │
│     • Returns HTTP response                                                 │
│                                                                              │
└───────────────────────────────┬──────────────────────────────────────────────┘
                                │
                                ↓ _mediator.Send(command)
┌──────────────────────────────────────────────────────────────────────────────┐
│                         STEP 3: MEDIATR PIPELINE                           │
├──────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  MediatR receives CreateAccountCommand and processes through pipeline:     │
│                                                                              │
│  ┌────────────────────────────────────────────────────────────┐           │
│  │ BEHAVIOR 1: ValidationBehavior                               │           │
│  │                                                               │           │
│  │ Checks if request has validation rules (FluentValidation)    │           │
│  │ • Is customerId valid?                                       │           │
│  │ • Is initialDeposit > 0?                                     │           │
│  │ • Is accountType valid enum value?                           │           │           │
│  │                                                               │           │
│  │ If invalid → Returns Result<Guid>.Failure(errors)           │           │
│  │ If valid → Continues to next behavior                        │           │
│  └───────────────────────┬────────────────────────────────────┘           │
│                          │                                                  │
│                          ↓ next()                                           │
│  ┌────────────────────────────────────────────────────────────┐           │
│  │ BEHAVIOR 2: LoggingBehavior                                  │           │
│  │                                                               │           │
│  │ Logs:                                                         │           │
│  │ • Request received: CreateAccountCommand                     │           │
│  │ • Start timer                                                │           │
│  │                                                               │           │
│  │ Continues to handler                                         │           │
│  └───────────────────────┬────────────────────────────────────┘           │
│                          │                                                  │
│                          ↓ next()                                           │
│  ┌────────────────────────────────────────────────────────────┐           │
│  │ ROUTING: Finds Handler                                      │           │
│  │                                                               │           │
│  │ MediatR looks for:                                           │           │
│  │ IRequestHandler<CreateAccountCommand, Result<Guid>>         │           │
│  │                                                               │           │
│  │ Found: CreateAccountCommandHandler                          │           │
│  └───────────────────────┬────────────────────────────────────┘           │
│                          │                                                  │
│                          ↓                                                  │
│  ┌────────────────────────────────────────────────────────────┐           │
│  │ HANDLER: CreateAccountCommandHandler                        │           │
│  │                                                               │           │
│  │ Now executes the actual handler...                           │           │
│  └────────────────────────────────────────────────────────────┘           │
│                                                                              │
└───────────────────────────────┬──────────────────────────────────────────────┘
                                │
                                ↓ Handler.Handle() executes
┌──────────────────────────────────────────────────────────────────────────────┐
│              STEP 4: CREATEACCOUNTCOMMANDHANDLER                            │
├──────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  public class CreateAccountCommandHandler                                    │
│      : IRequestHandler<CreateAccountCommand, Result<Guid>>                 │
│  {                                                                           │
│      private readonly IAccountRepository _accountRepository;                │
│      private readonly ICustomerRepository _customerRepository;              │
│      private readonly IUnitOfWork _unitOfWork;                              │
│                                                                              │
│      public async Task<Result<Guid>> Handle(                                │
│          CreateAccountCommand request,                                      │
│          CancellationToken cancellationToken)                                │
│      {                                                                       │
│          // ───────────────────────────────────────────────────            │
│          // STEP 4.1: Validate Customer Exists                               │
│          // ───────────────────────────────────────────────────            │
│          var customer = await _customerRepository                            │
│              .GetByIdAsync(request.CustomerId);                             │
│          if (customer == null)                                              │
│              return Result<Guid>.Failure("Customer not found");             │
│                                                                              │
│          // ───────────────────────────────────────────────────            │
│          // STEP 4.2: Generate Unique Account Number                        │
│          // ───────────────────────────────────────────────────            │
│          var accountNumber = await GenerateUniqueAccountNumberAsync();      │
│          // Loop until unique:                                              │
│          //   1. Generate: "1430259876"                                     │
│          //   2. Check if exists: _accountRepository.AccountNumberExists   │
│          //   3. If exists, generate again                                   │
│          //   4. If unique, proceed                                         │
│                                                                              │
│          // ───────────────────────────────────────────────────            │
│          // STEP 4.3: Create Account (DOMAIN FACTORY)                      │
│          // ───────────────────────────────────────────────────            │
│          var account = Account.Create(                                      │
│              customerId: request.CustomerId,                                │
│              accountNumber: accountNumber,                                  │
│              accountType: Enum.Parse<AccountType>(request.AccountType),    │
│              initialBalance: new Money(request.InitialDeposit,             │
│                                      request.Currency)                      │
│          );                                                                 │
│          // ⚠️ This calls Domain Layer - see Step 5                        │
│                                                                              │
│          // ───────────────────────────────────────────────────            │
│          // STEP 4.4: Add to Repository (Change Tracker)                   │
│          // ───────────────────────────────────────────────────            │
│          await _accountRepository.AddAsync(account);                        │
│          // ⚠️ Does NOT save yet! Just adds to EF Core change tracker     │
│                                                                              │
│          // ───────────────────────────────────────────────────            │
│          // STEP 4.5: Save Changes (COMMIT TRANSACTION)                    │
│          // ───────────────────────────────────────────────────            │
│          await _unitOfWork.SaveChangesAsync(cancellationToken);              │
│          // ⚠️ This is where database INSERT happens - see Step 7         │
│                                                                              │
│          // ───────────────────────────────────────────────────            │
│          // STEP 4.6: Return Success Result                                 │
│          // ───────────────────────────────────────────────────            │
│          return Result<Guid>.Success(account.AccountId.Value);            │
│      }                                                                       │
│  }                                                                           │
│                                                                              │
│  ⚡ Key Points:                                                              │
│     • Handler orchestrates the workflow                                     │
│     • Delegates business rules to Domain                                    │
│     • Uses repositories for data access                                       │
│     • Uses UnitOfWork for transaction management                            │
│                                                                              │
└───────────────────────────────┬──────────────────────────────────────────────┘
                                │
                                ↓ Account.Create() called
┌──────────────────────────────────────────────────────────────────────────────┐
│                    STEP 5: ACCOUNT.CREATE() - DOMAIN LAYER                  │
├──────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  File: CoreBanking.Core/Entities/Account.cs                                  │
│                                                                              │
│  public static Account Create(                                               │
│      CustomerId customerId,                                                 │
│      AccountNumber accountNumber,                                           │
│      AccountType accountType,                                                │
│      Money initialBalance)                                                   │
│  {                                                                           │
│      // ───────────────────────────────────────────────────                │
│      // DOMAIN VALIDATION (Business Rules)                                  │
│      // ───────────────────────────────────────────────────                │
│      if (initialBalance.Amount < 0)                                         │
│          throw new InvalidOperationException(                               │
│              "Initial balance cannot be negative");                          │
│                                                                              │
│      if (initialBalance.Amount > 1000000)                                   │
│          throw new InvalidOperationException(                               │
│              "Initial deposit too large");                                   │
│                                                                              │
│      // ───────────────────────────────────────────────────                │
│      // CREATE ENTITY (Private Constructor)                                 │
│      // ───────────────────────────────────────────────────                │
│      var account = new Account(                                              │
│          accountNumber: accountNumber,                                      │
│          accountType: accountType,                                          │
│          customerId: customerId                                             │
│      )                                                                       │
│      {                                                                       │
│          Balance = initialBalance  // Set after construction               │
│      };                                                                      │
│                                                                              │
│      // Account is now created with:                                        │
│      //   • AccountId = new Guid()                                          │
│      //   • AccountNumber = "1430259876"                                    │
│      //   • AccountType = Savings                                           │
│      //   • Balance = Money(5000, "NGN")                                    │
│      //   • DateOpened = DateTime.UtcNow                                    │
│      //   • IsActive = true                                                 │
│                                                                              │
│      // ───────────────────────────────────────────────────                │
│      // RAISE DOMAIN EVENT                                                  │
│      // ───────────────────────────────────────────────────                │
│      account.AddDomainEvent(new AccountCreatedEvent(account));              │
│      // Event stored in account._domainEvents collection                    │
│      // Can be published later (email, notifications, etc.)               │
│                                                                              │
│      return account;  // Return entity                                      │
│  }                                                                           │
│                                                                              │
│  ⚡ Key Points:                                                             │
│     • Business rules enforced HERE (not in handler)                        │
│     • Private constructor ensures proper creation                          │
│     • Domain events allow decoupled side effects                            │
│                                                                              │
└───────────────────────────────┬──────────────────────────────────────────────┘
                                │
                                ↓ account returned
┌──────────────────────────────────────────────────────────────────────────────┐
│              STEP 6: ACCOUNTREPOSITORY.ADDASYNC()                            │
├──────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  File: CoreBanking.Infrastructure/Repositories/AccountRepository.cs         │
│                                                                              │
│  public async Task AddAsync(Account account)                                 │
│  {                                                                           │
│      await _context.Accounts.AddAsync(account);                             │
│  }                                                                           │
│                                                                              │
│  ⚡ What happens:                                                            │
│     • Account entity added to EF Core DbSet<Account>                       │
│     • EF Core change tracker marks it as "Added"                            │
│     • Account is now tracked by EF Core                                    │
│     • ⚠️ NO DATABASE INSERT YET! Just tracking                            │
│                                                                              │
│  EF Core Change Tracker State:                                              │
│    ┌─────────────────────────────────────┐                                 │
│    │ Account (New)                        │                                 │
│    │ State: Added                         │                                 │
│    │ AccountId: abc123...                 │                                 │
│    │ AccountNumber: "1430259876"          │                                 │
│    │ Balance: 5000 NGN                    │                                 │
│    └─────────────────────────────────────┘                                 │
│                                                                              │
└───────────────────────────────┬──────────────────────────────────────────────┘
                                │
                                ↓ UnitOfWork.SaveChangesAsync() called
┌──────────────────────────────────────────────────────────────────────────────┐
│                    STEP 7: UNITOFWORK.SAVECHANGESASYNC()                    │
├──────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  File: CoreBanking.Infrastructure/Data/UnitOfWork.cs                         │
│                                                                              │
│  public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)│
│  {                                                                           │
│      return await _context.SaveChangesAsync(cancellationToken);             │
│  }                                                                           │
│                                                                              │
│  ⚡ What happens:                                                            │
│     1. EF Core checks change tracker for changes                            │
│     2. Generates SQL from entities                                           │
│     3. Opens database transaction (BEGIN TRANSACTION)                        │
│     4. Executes SQL INSERT statement:                                       │
│                                                                              │
│        INSERT INTO Accounts (                                                │
│            AccountId, AccountNumber, AccountType,                            │
│            BalanceAmount, Currency, CustomerId,                              │
│            DateOpened, IsActive, IsDeleted                                   │
│        )                                                                     │
│        VALUES (                                                              │
│            'abc123...', '1430259876', 'Savings',                            │
│            5000.00, 'NGN', 'a1b2c3d4-1234...',                              │
│            '2024-01-15 10:30:00', 1, 0                                      │
│        )                                                                     │
│                                                                              │
│     5. Commits transaction (COMMIT)                                          │
│     6. Returns number of affected rows (1)                                  │
│                                                                              │
│  ⚡ Transaction Guarantee:                                                   │
│     • If INSERT succeeds → COMMIT                                           │
│     • If INSERT fails → ROLLBACK                                            │
│     • All or nothing (atomicity)                                            │
│                                                                              │
└───────────────────────────────┬──────────────────────────────────────────────┘
                                │
                                ↓ Returns to Handler
┌──────────────────────────────────────────────────────────────────────────────┐
│                         STEP 8: RESULT RETURNS                               │
├──────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  Handler returns:                                                           │
│                                                                              │
│  Result<Guid> {                                                             │
│      IsSuccess = true,                                                      │
│      Data = Guid("abc123..."),  // AccountId                                │
│      Errors = []                                                             │
│  }                                                                           │
│                                                                              │
│  This flows back up:                                                        │
│                                                                              │
│    Handler → LoggingBehavior (logs completion time)                          │
│            → MediatR                                                        │
│            → Controller                                                     │
│            → HTTP Response                                                  │
│                                                                              │
│  HTTP Response:                                                             │
│    Status: 200 OK                                                           │
│    Body: "abc123-4567-8901-def2-345678901234"                              │
│                                                                              │
└──────────────────────────────────────────────────────────────────────────────┘
```

---

## 🎯 KEY TAKEAWAYS

### **1. Why Controllers?**
- **First point of contact** for HTTP requests
- **Thin layer** - delegates to application layer
- **HTTP-specific** - understands HTTP status codes, headers

### **2. Why MediatR?**
- **Decouples** controller from handlers
- **Pipeline** allows cross-cutting concerns (validation, logging)
- **Single responsibility** - controller doesn't know about handlers

### **3. Why Handlers?**
- **Use cases** - one handler = one use case
- **Orchestration** - coordinates multiple steps
- **Application logic** - workflow, not business rules

### **4. Why Domain Layer?**
- **Business rules** live here
- **Encapsulation** - entities protect their invariants
- **Reusability** - business logic can be reused across handlers

### **5. Why Repository?**
- **Abstraction** - hides database details
- **Testability** - can mock for unit tests
- **Flexibility** - can swap database implementations

### **6. Why UnitOfWork?**
- **Transaction management** - ensures atomicity
- **Consistency** - all changes save together
- **Boundary** - defines transaction scope

---

## 🔄 COMPARISON: WITH vs WITHOUT CQRS/MEDIATR

### **Without CQRS/MediatR (Current State):**
```
HTTP Request
    ↓
Controller
    ↓ (direct call)
Repository
    ↓
Database
```
**Problems:**
- Controller contains business logic
- Hard to add cross-cutting concerns
- Difficult to test
- Tight coupling

### **With CQRS/MediatR (Ideal State):**
```
HTTP Request
    ↓
Controller
    ↓ (sends command)
MediatR
    ↓ (behaviors)
Handler
    ↓ (domain logic)
Domain
    ↓ (data access)
Repository
    ↓ (transaction)
UnitOfWork
    ↓
Database
```
**Benefits:**
- Clear separation of concerns
- Easy to add behaviors
- Highly testable
- Loose coupling

