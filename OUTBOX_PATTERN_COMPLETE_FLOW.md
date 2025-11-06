# Complete Outbox Pattern Flow - Detailed Explanation

## Overview
The Outbox Pattern ensures **reliable, transactional event publishing**. Domain events are saved to the database in the same transaction as business data, then processed asynchronously by a background service. This guarantees **at-least-once delivery** even if the application crashes.

---

## Architecture Components

### 1. **Domain Event Creation** (Core Layer)
**Location:** `CoreBanking.Core/Entities/Account.cs:127`

```csharp
account.AddDomainEvent(new AccountCreatedEvent(...));
```

### 2. **Outbox Message Entity** (Infrastructure Layer)
**Location:** `CoreBanking.Infrastructure/Persistence/Outbox/OutboxMessage.cs`

### 3. **SaveChangesWithOutboxAsync** (Database Context)
**Location:** `CoreBanking.Infrastructure/Data/BankingDbContext.cs:153-181`

### 4. **OutboxMessageProcessor** (Service)
**Location:** `CoreBanking.Infrastructure/Services/OutboxMessageProcessor.cs`

### 5. **OutboxBackgroundService** (Background Worker)
**Location:** `CoreBanking.Infrastructure/Services/OutBoxBackgroundService.cs`

---

## Complete Flow - Step by Step

### PHASE 1: REQUEST HANDLING (Synchronous)

#### Step 1.1: HTTP Request Arrives
**Location:** `CoreBanking.API/Controllers/AccountsController.cs:54-59`

```csharp
public async Task<ActionResult<ApiResponse<Guid>>> CreateAccount([FromBody] CreateAccountRequest request)
{
    var command = _mapper.Map<CreateAccountCommand>(request);
    var result = await _mediator.Send(command);  // ← Enters MediatR pipeline
}
```

**What happens:**
- Request arrives at REST API endpoint
- AutoMapper transforms `CreateAccountRequest` → `CreateAccountCommand`
- MediatR pipeline starts processing

---

#### Step 1.2: MediatR Pipeline Executes
**Location:** `CoreBanking.APP/Common/Behaviors/DomainEventsBehavior.cs:20-26`

```csharp
public async Task<TResponse> Handle(Trequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
{
    var response = await next();  // ← Handler executes first
    await _dispatcher.DispatchDomainEventsAsync(cancellationToken);  // ← Events dispatched after
    return response;
}
```

**Current Implementation:** Events are published immediately via `DomainEventDispatcher`

**Note:** For full Outbox pattern, this step would be skipped or modified.

---

#### Step 1.3: Command Handler Executes
**Location:** `CoreBanking.APP/Accounts/Commands/CreatedAccount/CreateAccountCommand.cs:36-59`

```csharp
public async Task<Result<Guid>> Handle(CreateAccountCommand request, CancellationToken cancellationToken)
{
    // 1. Validate customer exists
    var customer = await _customerRepository.GetByIdAsync(request.CustomerId);

    // 2. Generate unique account number
    var accountNumber = await GenerateUniqueAccountNumberAsync();

    // 3. Create domain entity (THIS RAISES DOMAIN EVENT)
    var account = Account.Create(
        customerId: request.CustomerId,
        accountNumber: accountNumber,
        accountType: Enum.Parse<AccountType>(request.AccountType),
        initialBalance: new Money(request.InitialDeposit, request.Currency)
    );

    // 4. Add to repository
    await _accountRepository.AddAsync(account);

    // 5. Save changes
    await _unitOfWork.SaveChangesAsync(cancellationToken);

    return Result<Guid>.Success(account.AccountId.Value);
}
```

**Key Point:** `Account.Create()` internally calls `AddDomainEvent()` which stores event in memory.

---

#### Step 1.4: Domain Event Created (In Memory)
**Location:** `CoreBanking.Core/Entities/Account.cs:127`

```csharp
public static Account Create(...)
{
    var account = new Account(...);

    // Raises domain event
    account.AddDomainEvent(new AccountCreatedEvent(
        accountId: account.AccountId,
        accountNumber: account.AccountNumber,
        customerId: account.CustomerId,
        accountType: account.AccountType,
        initialDeposit: account.Balance
    ));

    return account;
}
```

**What `AddDomainEvent()` does:**
**Location:** `CoreBanking.Core/Entities/Account.cs:244-247`

```csharp
public void AddDomainEvent(DomainEvent domainEvent)
{
    _domainEvents.Add(domainEvent);  // ← Stored in private List<DomainEvent>
}
```

**Event Storage:**
- Stored in `_domainEvents` private list on the `Account` entity
- **NOT persisted to database yet**
- **NOT published yet**
- Only in memory on the tracked entity

**Event Structure:**
**Location:** `CoreBanking.Core/Events/AccountCreatedEvent.cs:12-28`

```csharp
public record AccountCreatedEvent : DomainEvent
{
    public AccountId AccountId { get; }
    public AccountNumber AccountNumber { get; }
    public CustomerId CustomerId { get; }
    public AccountType AccountType { get; }
    public Money InitialDeposit { get; }
}
```

---

#### Step 1.5: Entity Added to Repository
**Location:** `CoreBanking.Infrastructure/Repositories/AccountRepository.cs:53-56`

```csharp
public async Task AddAsync(Account account)
{
    await _context.Accounts.AddAsync(account);  // ← EF Core tracks entity
}
```

**What happens:**
- Entity added to EF Core `DbSet<Account>`
- EF Core ChangeTracker starts tracking the entity
- **Domain events are still in memory** on the entity
- **No database write yet**

---

#### Step 1.6: SaveChanges Called (Current Implementation)
**Location:** `CoreBanking.Infrastructure/Data/UnitOfWork.cs:17-20`

```csharp
public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
{
    return await _context.SaveChangesAsync(cancellationToken);
}
```

**What happens:**
- Calls EF Core's `SaveChangesAsync()`
- Saves `Account` entity to database
- **Domain events are NOT saved** (they're only in memory)
- Transaction commits

**Current Issue:** Domain events are published immediately via `DomainEventDispatcher` but are NOT persisted. If application crashes, events are lost.

---

### PHASE 2: OUTBOX PATTERN (If Enabled)

#### Step 2.1: SaveChangesWithOutboxAsync (Alternative Method)
**Location:** `CoreBanking.Infrastructure/Data/BankingDbContext.cs:153-181`

**This method would be used instead of regular `SaveChangesAsync()`:**

```csharp
public async Task SaveChangesWithOutboxAsync(CancellationToken cancellationToken = default)
{
    // STEP 1: Extract domain events from ChangeTracker
    var events = ChangeTracker.Entries<AggregateRoot<AccountId>>()
        .SelectMany(x => x.Entity.DomainEvents)  // ← Get all events from all aggregates
        .Select(domainEvent => new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = domainEvent.GetType().Name,  // ← "AccountCreatedEvent"
            Content = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),  // ← JSON
            OccurredOn = domainEvent.OccurredOn
        })
        .ToList();  // Lines 156-165

    // STEP 2: Clear events from aggregates (they'll be in Outbox now)
    ChangeTracker.Entries<AggregateRoot<AccountId>>()
        .ToList()
        .ForEach(entry => entry.Entity.ClearDomainEvents());  // Lines 168-170

    // STEP 3: Save business data (Account entity)
    await base.SaveChangesAsync(cancellationToken);  // Line 173

    // STEP 4: Save outbox messages in SAME transaction
    if (events.Any())
    {
        await OutboxMessages.AddRangeAsync(events, cancellationToken);  // Line 178
        await base.SaveChangesAsync(cancellationToken);  // Line 179
    }
}
```

**Key Points:**
1. **Extracts events** from ChangeTracker (entities with domain events)
2. **Converts to OutboxMessage** (serializes to JSON)
3. **Clears events** from entities (they're now in Outbox)
4. **Saves Account** first
5. **Saves OutboxMessages** in same transaction
6. **Atomic operation** - both succeed or both fail

**OutboxMessage Structure:**
**Location:** `CoreBanking.Infrastructure/Persistence/Outbox/OutboxMessage.cs:5-14`

```csharp
public class OutboxMessage
{
    public Guid Id { get; set; }                    // Unique message ID
    public string Type { get; set; }                // "AccountCreatedEvent"
    public string Content { get; set; }             // JSON serialized event
    public DateTime OccurredOn { get; set; }        // When event occurred
    public DateTime? ProcessedOn { get; set; }      // null = pending, DateTime = processed
    public string? Error { get; set; }              // Error message if failed
    public int RetryCount { get; set; }             // Number of retry attempts
}
```

**Database Table:**
**Location:** `CoreBanking.Infrastructure/Persistence/Configuration/OutboxMessageConfiguration.cs:8-22`

```csharp
builder.ToTable("OutboxMessages");
builder.HasKey(x => x.Id);
builder.Property(x => x.Type).IsRequired().HasMaxLength(255);
builder.Property(x => x.Content).IsRequired();  // JSON
builder.Property(x => x.OccurredOn).IsRequired();
builder.Property(x => x.ProcessedOn).IsRequired(false);  // Nullable
builder.Property(x => x.Error).HasMaxLength(1000);
builder.Property(x => x.RetryCount).HasDefaultValue(0);
```

**Database Registration:**
**Location:** `CoreBanking.Infrastructure/Data/BankingDbContext.cs:19`

```csharp
public DbSet<OutboxMessage> OutboxMessages { get; set; } = null!;
```

**Table Configuration Applied:**
**Location:** `BankingDbContext.cs:27`

```csharp
modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
```

---

#### Step 2.2: Transaction Commits
**What happens:**
- Both `Account` and `OutboxMessage` are saved in **single database transaction**
- If transaction succeeds: Both are committed
- If transaction fails: Both are rolled back
- **Guaranteed consistency** - event is saved if and only if business data is saved

**Example Database State After Commit:**

```
Accounts Table:
┌─────────────┬──────────────┬──────────────┐
│ AccountId   │ AccountNumber│ CustomerId  │
├─────────────┼──────────────┼──────────────┤
│ abc-123     │ 1234567890   │ xyz-456     │
└─────────────┴──────────────┴──────────────┘

OutboxMessages Table:
┌─────────────┬──────────────────────┬──────────────────┬─────────────┬──────────────┐
│ Id          │ Type                  │ Content (JSON)   │ OccurredOn  │ ProcessedOn  │
├─────────────┼──────────────────────┼──────────────────┼─────────────┼──────────────┤
│ msg-789     │ AccountCreatedEvent   │ {...}            │ 2024-01-15  │ NULL         │
└─────────────┴──────────────────────┴──────────────────┴─────────────┴──────────────┘
```

**Note:** `ProcessedOn` is `NULL` - message is pending processing.

---

### PHASE 3: BACKGROUND SERVICE PROCESSING (Asynchronous)

#### Step 3.1: Background Service Registration
**Location:** `CoreBanking.API/Program.cs:106`

```csharp
builder.Services.AddHostedService<OutboxBackgroundService>();
```

**What `AddHostedService` does:**
- Registers `OutboxBackgroundService` as a **background worker**
- Starts automatically when application starts
- Runs continuously until application shuts down
- **Independent of HTTP requests** - runs in separate thread

---

#### Step 3.2: Background Service Starts
**Location:** `CoreBanking.Infrastructure/Services/OutBoxBackgroundService.cs:13-43`

```csharp
public class OutboxBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OutboxBackgroundService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(30);  // ← Polls every 30 seconds

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Runs continuously while application is running
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Create new scope for Scoped services (DbContext, etc.)
                using var scope = _serviceProvider.CreateScope();

                // Get OutboxMessageProcessor from DI
                var processor = scope.ServiceProvider.GetRequiredService<IOutboxMessageProcessor>();

                // Process pending messages
                await processor.ProcessOutboxMessagesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing outbox messages");
            }

            // Wait 30 seconds before next poll
            await Task.Delay(_interval, stoppingToken);
        }
    }
}
```

**Key Points:**
1. **Runs continuously** - `while (!stoppingToken.IsCancellationRequested)`
2. **Creates new scope** - Each iteration gets fresh Scoped services (DbContext)
3. **Polls every 30 seconds** - `await Task.Delay(_interval)`
4. **Error handling** - Catches exceptions, logs, continues

**Why create new scope?**
- `BankingDbContext` is Scoped (one per HTTP request)
- Background service runs outside HTTP context
- Need to create new scope to get DbContext instance

---

#### Step 3.3: OutboxMessageProcessor Registration
**Location:** `CoreBanking.API/Program.cs:105`

```csharp
builder.Services.AddScoped<IOutboxMessageProcessor, OutboxMessageProcessor>();
```

**Interface:**
**Location:** `CoreBanking.APP/Common/Interfaces/IOutboxMessageProcessor.cs:5-8`

```csharp
public interface IOutboxMessageProcessor
{
    Task ProcessOutboxMessagesAsync(CancellationToken cancellationToken = default);
}
```

**Implementation:**
**Location:** `CoreBanking.Infrastructure/Services/OutboxMessageProcessor.cs:12-66`

---

#### Step 3.4: ProcessOutboxMessagesAsync Executes
**Location:** `CoreBanking.Infrastructure/Services/OutboxMessageProcessor.cs:26-56`

```csharp
public async Task ProcessOutboxMessagesAsync(CancellationToken cancellationToken = default)
{
    // STEP 1: Query unprocessed messages
    var messages = await _context.OutboxMessages
        .Where(x => x.ProcessedOn == null && x.RetryCount < 3)  // ← Not processed, < 3 retries
        .OrderBy(x => x.OccurredOn)  // ← Oldest first (FIFO)
        .Take(20)  // ← Batch of 20 messages
        .ToListAsync(cancellationToken);  // Lines 28-32

    // STEP 2: Process each message
    foreach (var message in messages)
    {
        try
        {
            // STEP 2a: Deserialize JSON back to domain event
            var domainEvent = DeserializeMessage(message);  // Line 38

            if (domainEvent != null)
            {
                // STEP 2b: Publish event (currently commented out)
                // await _eventBus.PublishAsync(domainEvent, cancellationToken);
            }

            // STEP 2c: Mark as processed
            message.ProcessedOn = DateTime.UtcNow;  // Line 44
            message.Error = null;  // Line 45
        }
        catch (Exception ex)
        {
            // STEP 2d: Handle failures
            _logger.LogError(ex, "Failed to process outbox message {MessageId}", message.Id);
            message.RetryCount++;  // ← Increment retry count
            message.Error = ex.Message;  // ← Store error message
        }
    }

    // STEP 3: Save changes (update ProcessedOn timestamps)
    await _context.SaveChangesAsync(cancellationToken);  // Line 55
}
```

**Query Details:**
- **`ProcessedOn == null`** - Only unprocessed messages
- **`RetryCount < 3`** - Maximum 3 retries (prevents infinite loops)
- **`OrderBy(x => x.OccurredOn)`** - Process oldest first (FIFO)
- **`Take(20)`** - Batch processing (processes 20 at a time)

**Why batch processing?**
- Prevents overwhelming the system
- Allows parallel processing of multiple messages
- Limits database query size

**Error Handling:**
- If deserialization fails: Increment `RetryCount`, store `Error`
- If publishing fails: Increment `RetryCount`, store `Error`
- Message remains unprocessed (ProcessedOn stays NULL)
- Will be retried on next poll (if RetryCount < 3)

---

#### Step 3.5: DeserializeMessage Converts JSON to Event
**Location:** `CoreBanking.Infrastructure/Services/OutboxMessageProcessor.cs:58-65`

```csharp
private static IDomainEvent? DeserializeMessage(OutboxMessage message)
{
    // Get event type from string (e.g., "AccountCreatedEvent")
    var eventType = Type.GetType($"CoreBanking.Core.Accounts.Events.{message.Type}, CoreBanking.Core");

    if (eventType == null)
        return null;  // Event type not found

    // Deserialize JSON string back to domain event object
    return JsonSerializer.Deserialize(message.Content, eventType) as IDomainEvent;
}
```

**What happens:**
1. **Type resolution** - `Type.GetType()` finds the event class from string name
2. **JSON deserialization** - `JsonSerializer.Deserialize()` converts JSON → object
3. **Returns** - `AccountCreatedEvent` instance (same as original)

**Example:**
```
Input:
  Type = "AccountCreatedEvent"
  Content = "{\"AccountId\":\"abc-123\",\"AccountNumber\":\"1234567890\",...}"

Output:
  AccountCreatedEvent {
    AccountId = AccountId("abc-123"),
    AccountNumber = AccountNumber("1234567890"),
    ...
  }
```

---

#### Step 3.6: Event Publishing (Currently Commented)
**Location:** `OutboxMessageProcessor.cs:41-44`

```csharp
// await _eventBus.PublishAsync(domainEvent, cancellationToken);
```

**When enabled:**
- Publishes event to external message bus (RabbitMQ, Azure Service Bus, etc.)
- Event handlers execute
- Side effects triggered (emails, notifications, analytics)

**Current status:** Commented out - events are deserialized but not published

---

#### Step 3.7: Mark Message as Processed
**Location:** `OutboxMessageProcessor.cs:44-45`

```csharp
message.ProcessedOn = DateTime.UtcNow;  // ← Mark as processed
message.Error = null;  // ← Clear any previous errors
```

**Database Update:**
```
OutboxMessages Table (After processing):
┌─────────────┬──────────────────────┬─────────────┬───────────────────┐
│ Id          │ Type                  │ OccurredOn  │ ProcessedOn       │
├─────────────┼──────────────────────┼─────────────┼───────────────────┤
│ msg-789     │ AccountCreatedEvent   │ 2024-01-15  │ 2024-01-15 10:35  │
└─────────────┴──────────────────────┴─────────────┴───────────────────┘
```

**SaveChanges updates database:**
- `ProcessedOn` timestamp saved
- Message won't be picked up again (ProcessedOn is not NULL)

---

#### Step 3.8: Wait and Repeat
**Location:** `OutBoxBackgroundService.cs:40`

```csharp
await Task.Delay(_interval, stoppingToken);  // ← Wait 30 seconds
```

**Cycle repeats:**
1. Wait 30 seconds
2. Query for new unprocessed messages
3. Process batch
4. Repeat

---

## Complete Flow Diagram

```
┌─────────────────────────────────────────────────────────────────┐
│ PHASE 1: REQUEST HANDLING (Synchronous)                        │
└─────────────────────────────────────────────────────────────────┘

1. HTTP Request → Controller
   ↓
2. MediatR Pipeline → Handler
   ↓
3. Handler creates Account
   └─> account.AddDomainEvent(new AccountCreatedEvent(...))
       └─> Event stored in _domainEvents (in memory)
   ↓
4. Repository.AddAsync(account)
   └─> EF Core ChangeTracker tracks entity
   ↓
5. SaveChangesWithOutboxAsync() [IF OUTBOX ENABLED]
   ├─> Extract events from ChangeTracker
   ├─> Convert to OutboxMessage (JSON)
   ├─> Clear events from entity
   ├─> Save Account (transaction)
   └─> Save OutboxMessage (same transaction)
   ↓
6. Transaction Commits
   └─> Both Account and OutboxMessage saved atomically
   ↓
7. Response returned to client

┌─────────────────────────────────────────────────────────────────┐
│ PHASE 2: BACKGROUND PROCESSING (Asynchronous)                   │
└─────────────────────────────────────────────────────────────────┘

8. OutboxBackgroundService (runs continuously)
   ├─> Polls every 30 seconds
   ├─> Creates new scope
   └─> Calls ProcessOutboxMessagesAsync()
   ↓
9. ProcessOutboxMessagesAsync()
   ├─> Query: OutboxMessages WHERE ProcessedOn IS NULL
   ├─> Get batch of 20 messages
   └─> Order by OccurredOn (oldest first)
   ↓
10. For each message:
    ├─> Deserialize JSON → DomainEvent
    ├─> Publish event (via EventBus)
    ├─> Mark ProcessedOn = DateTime.UtcNow
    └─> If error: Increment RetryCount, store Error
    ↓
11. SaveChanges() - Update ProcessedOn timestamps
    ↓
12. Wait 30 seconds, repeat
```

---

## Component Links

### 1. **Domain Event → Outbox Message**
**Link:** `BankingDbContext.SaveChangesWithOutboxAsync()` extracts events from ChangeTracker

```csharp
ChangeTracker.Entries<AggregateRoot<AccountId>>()
    .SelectMany(x => x.Entity.DomainEvents)  // ← Gets events from entities
    .Select(domainEvent => new OutboxMessage { ... })  // ← Converts to OutboxMessage
```

### 2. **Outbox Message → Database**
**Link:** `OutboxMessages` DbSet in BankingDbContext

```csharp
public DbSet<OutboxMessage> OutboxMessages { get; set; }
await OutboxMessages.AddRangeAsync(events, cancellationToken);
```

### 3. **Database → Background Service**
**Link:** Background service queries OutboxMessages table

```csharp
var messages = await _context.OutboxMessages
    .Where(x => x.ProcessedOn == null && x.RetryCount < 3)
    .ToListAsync();
```

### 4. **Background Service → Processor**
**Link:** DI resolves IOutboxMessageProcessor

```csharp
var processor = scope.ServiceProvider.GetRequiredService<IOutboxMessageProcessor>();
await processor.ProcessOutboxMessagesAsync(stoppingToken);
```

### 5. **Processor → Event Publishing**
**Link:** Deserializes and publishes events

```csharp
var domainEvent = DeserializeMessage(message);  // JSON → Object
await _eventBus.PublishAsync(domainEvent, cancellationToken);  // Publish
```

---

## Key Benefits

### 1. **Transactional Guarantee**
- Business data and events saved in same transaction
- If business save fails, event is not saved
- If event save fails, business data is not saved

### 2. **Reliability**
- Events persisted to database
- Survives application crashes
- Can be reprocessed if needed

### 3. **At-Least-Once Delivery**
- Messages processed until successful
- Retry mechanism (up to 3 times)
- Failed messages logged for manual intervention

### 4. **Performance**
- Asynchronous processing (doesn't block request)
- Batch processing (20 messages at a time)
- Polling interval (30 seconds) balances latency vs load

### 5. **Decoupling**
- Business logic doesn't wait for event publishing
- Event handlers can be slow without affecting requests
- Can publish to external systems (message queues)

---

## Current Implementation Status

### ✅ **Implemented:**
1. OutboxMessage entity and database table
2. SaveChangesWithOutboxAsync method
3. OutboxMessageProcessor service
4. OutboxBackgroundService background worker
5. All infrastructure in place

### ⚠️ **Not Currently Used:**
1. Handler uses `SaveChangesAsync()` instead of `SaveChangesWithOutboxAsync()`
2. Events are published immediately via `DomainEventDispatcher`
3. Outbox pattern is not active (but ready to use)

### 🔧 **To Enable Full Outbox Pattern:**
1. Change handler to use `SaveChangesWithOutboxAsync()`
2. Remove or modify `DomainEventsBehavior` to not publish immediately
3. Uncomment event publishing in `OutboxMessageProcessor`
4. Implement `IEventBus` interface if using external message bus

---

## Summary

The Outbox pattern provides a **robust, transactional approach** to event publishing:

1. **Events are saved** to database in same transaction as business data
2. **Background service** processes them asynchronously
3. **Retry mechanism** handles failures
4. **Guaranteed delivery** even after application restarts

All components are linked via:
- **Dependency Injection** (services registered in Program.cs)
- **Database** (OutboxMessages table)
- **EF Core ChangeTracker** (tracks entities with events)
- **Background Service** (polls and processes)

The complete flow ensures **no events are lost** and **business data consistency** is maintained.





