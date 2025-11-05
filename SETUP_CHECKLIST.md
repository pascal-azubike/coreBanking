# ✅ Setup Checklist - Making Everything Work

## Issues Found & Fixes Needed

### ❌ Issue 1: UnitOfWork Wrong Namespace
**File**: `CoreBanking.Infrastructure/Data/UnitOfWork.cs`
- **Current**: `namespace CoreBanking.DAL.Data;`
- **Should be**: `namespace CoreBanking.Infrastructure.Data;`

### ❌ Issue 2: MediatR Not Registered
**File**: `CoreBanking.API/Program.cs`
- **Missing**: MediatR service registration
- **Missing**: Behavior pipeline registrations

### ❌ Issue 3: UnitOfWork Not Registered
**File**: `CoreBanking.API/Program.cs`
- **Missing**: UnitOfWork service registration

### ❌ Issue 4: Missing Project Reference
**File**: `CoreBanking.API/CoreBanking.API.csproj`
- **Missing**: Reference to `CoreBanking.APP` project
- **Why**: API needs access to commands/queries/handlers

### ❌ Issue 5: Controller Not Using CQRS
**File**: `CoreBanking.API/Controllers/AccountController.cs`
- **Current**: Directly uses repository
- **Should**: Use MediatR to send commands/queries

---

## 🛠️ Fixes to Apply

### Fix 1: UnitOfWork Namespace
```csharp
// Change from:
namespace CoreBanking.DAL.Data;

// To:
namespace CoreBanking.Infrastructure.Data;
```

### Fix 2: Program.cs - Register Services
```csharp
// Add these after line 29:

// Register MediatR
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(CoreBanking.APP.Accounts.Commands.CreateAccount.CreateAccountCommand).Assembly));

// Register Pipeline Behaviors
builder.Services.AddScoped(typeof(IPipelineBehavior<,>), typeof(CoreBanking.APP.Common.Behaviors.ValidationBehavior<,>));
builder.Services.AddScoped(typeof(IPipelineBehavior<,>), typeof(CoreBanking.APP.Common.Behaviors.LoggingBehaviour<,>));

// Register UnitOfWork
builder.Services.AddScoped<CoreBanking.Core.Interfaces.IUnitOfWork, CoreBanking.Infrastructure.Data.UnitOfWork>();
```

### Fix 3: Add Project Reference
```xml
<!-- Add to CoreBanking.API/CoreBanking.API.csproj -->
<ItemGroup>
  <ProjectReference Include="..\CoreBanking.APP\CoreBanking.APP.csproj" />
</ItemGroup>
```

### Fix 4: Update Controller (Optional - for full CQRS)
Refactor to use MediatR instead of direct repository access.

---

## 📋 Verification Steps

After applying fixes:

1. ✅ Build should succeed: `dotnet build`
2. ✅ No compilation errors
3. ✅ MediatR handlers should be discoverable
4. ✅ UnitOfWork should be injectable in handlers

---

## 🎯 Next Steps After Fixes

1. Test the complete flow with a real HTTP request
2. Verify MediatR pipeline works (validation, logging)
3. Test account creation end-to-end
4. Refactor controller to fully use CQRS

