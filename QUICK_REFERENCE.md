# 🚀 Quick Reference Guide

## 📁 File Structure & Purpose

```
CoreBanking/
├── API/                          # ENTRY POINT (like Express server)
│   ├── Program.cs               # Startup & Dependency Injection (like app.js)
│   └── Controllers/             # HTTP Endpoints (like Express routes)
│       └── AccountController.cs
│
├── APP/                          # APPLICATION LAYER (Use Cases)
│   └── Accounts/
│       ├── Commands/            # WRITE Operations (Create, Update, Delete)
│       │   └── CreateAccount/
│       │       └── CreateAccountCommand.cs  ← Command + Handler
│       └── Queries/            # READ Operations (Get, List)
│           └── GetTransactionHistory/
│               └── GetTransactionHistoryQuery.cs  ← Query + Handler
│
├── Core/                         # DOMAIN LAYER (Business Logic)
│   ├── Entities/                # Domain Models with Business Rules
│   │   └── Account.cs          ← Contains Deposit(), Withdraw(), Transfer()
│   ├── ValueObjects/           # Immutable Values (Money, AccountId)
│   ├── Events/                  # Domain Events (AccountCreated)
│   └── Interfaces/             # Contracts (IAccountRepository)
│
└── Infrastructure/              # DATA ACCESS LAYER
    ├── Data/
    │   ├── BankingDbContext.cs # EF Core Context (like Prisma Client)
    │   └── UnitOfWork.cs       # Transaction Management
    └── Repositories/           # Database Access (like Prisma/Mongoose)
        └── AccountRepository.cs
```

---

## 🔄 Request Flow (Step by Step)

### Example: Create Account

```
1. HTTP POST /api/accounts/create
   ↓
2. AccountController.CreateAccount()
   ↓ (injects IMediator)
3. await _mediator.Send(CreateAccountCommand)
   ↓
4. MediatR Pipeline:
   a. ValidationBehavior     ← Validates input
   b. LoggingBehavior        ← Logs request
   c. Finds Handler           ← CreateAccountCommandHandler
   ↓
5. CreateAccountCommandHandler.Handle()
   a. Validate customer exists
   b. Generate account number
   c. Account.Create()        ← Domain factory (business rules)
   d. _accountRepository.AddAsync()
   e. _unitOfWork.SaveChangesAsync()  ← Database INSERT
   ↓
6. Returns Result<Guid>
   ↓
7. Controller returns HTTP 200 OK
```

---

## 🎯 Key Concepts

### **Commands vs Queries (CQRS)**

| Aspect | Commands | Queries |
|--------|----------|---------|
| **Purpose** | Change state | Read data |
| **Example** | CreateAccount, TransferMoney | GetAccount, GetTransactions |
| **Returns** | Result\<T> (success/failure) | Result\<TData> |
| **Side Effects** | Yes (modifies database) | No (read-only) |

### **Dependency Injection**

```csharp
// In Program.cs - REGISTER services
builder.Services.AddScoped<IAccountRepository, AccountRepository>();

// In Handler - REQUEST dependencies
public CreateAccountCommandHandler(
    IAccountRepository accountRepository  // ← Automatically provided
)
```

**Lifetimes:**
- **Scoped** = One instance per HTTP request (most common)
- **Transient** = New instance every time
- **Singleton** = One instance for entire app lifetime

### **MediatR Pipeline**

```
Request enters
    ↓
[Behavior 1: ValidationBehavior]
    ↓ (if valid)
[Behavior 2: LoggingBehavior]
    ↓
[Handler: CreateAccountCommandHandler]
    ↓
Result returns
```

**Order matters!** Behaviors execute in registration order.

---

## 📝 Common Patterns

### **Creating a New Command**

1. **Create Command file**: `APP/Accounts/Commands/NewCommand/NewCommand.cs`
2. **Define Command**:
   ```csharp
   public record NewCommand : Icommand<ReturnType>
   {
       public string Property { get; init; }
   }
   ```
3. **Create Handler**:
   ```csharp
   public class NewCommandHandler : IRequestHandler<NewCommand, Result<ReturnType>>
   {
       public async Task<Result<ReturnType>> Handle(NewCommand request, ...)
       {
           // Use case logic
           return Result<ReturnType>.Success(data);
       }
   }
   ```
4. **Use in Controller**:
   ```csharp
   await _mediator.Send(newCommand);
   ```

### **Creating a New Query**

Same pattern, but:
- Put in `Queries/` folder
- Use `IQuery<ReturnType>` interface
- Read-only operations

---

## 🐛 Common Issues & Solutions

### Issue: Handler not found
**Cause**: MediatR not registered or assembly not scanned
**Fix**: Check `Program.cs` has:
```csharp
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(CreateAccountCommand).Assembly));
```

### Issue: Dependency injection fails
**Cause**: Service not registered in `Program.cs`
**Fix**: Add `builder.Services.AddScoped<Interface, Implementation>();`

### Issue: UnitOfWork not saving
**Cause**: Only called `AddAsync()` but not `SaveChangesAsync()`
**Fix**: Always call `UnitOfWork.SaveChangesAsync()` after repository operations

---

## 📚 Learning Path

1. ✅ **Understand the layers** (API → APP → Core → Infrastructure)
2. ✅ **Understand the flow** (HTTP → Controller → MediatR → Handler → Domain → Repository)
3. ✅ **Practice creating commands/queries**
4. ✅ **Learn domain-driven design** (entities, value objects, domain events)
5. ✅ **Master dependency injection**
6. ✅ **Understand unit of work pattern**

---

## 🔗 Node.js Analogies

| C# / .NET | Node.js Equivalent |
|-----------|-------------------|
| `Program.cs` | `app.js` / `server.js` |
| `Controller` | Express route handlers |
| `MediatR` | Message bus (like EventEmitter) |
| `Handler` | Service layer functions |
| `Repository` | Database client (Prisma/Mongoose) |
| `UnitOfWork` | Database transaction |
| `Result<T>` | `{ success: boolean, data?, error? }` |
| `Entity` | Domain model class |
| `Value Object` | Immutable data class |
| `Dependency Injection` | Service container (InversifyJS) |

---

## 🎓 Next Steps

1. **Test the flow**: Make HTTP request to create account
2. **Add validation**: Create FluentValidation validators
3. **Handle domain events**: Publish events (email, notifications)
4. **Add more commands**: Transfer money, close account
5. **Add more queries**: Get account balance, list accounts
6. **Refactor controller**: Make all endpoints use MediatR
7. **Add error handling**: Global exception handler
8. **Add authentication**: JWT, authorization policies

---

## 💡 Pro Tips

1. **Always use Result pattern** for error handling (not exceptions)
2. **Keep controllers thin** - just receive HTTP, send to MediatR
3. **Business rules in Domain layer** - not in handlers
4. **Use value objects** for type safety (AccountId, Money)
5. **Raise domain events** for side effects (email, notifications)
6. **One handler = one use case** - keep them focused
7. **Test domain logic separately** from infrastructure
8. **Use private constructors** in entities - enforce creation through factories

