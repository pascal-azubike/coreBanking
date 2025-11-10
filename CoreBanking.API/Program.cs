

using CoreBanking.API.Extensions;
using CoreBanking.Infrastructure.External.Resilience;
using CoreBanking.API.gRPC.Services;
using CoreBanking.API.Hubs;
using CoreBanking.API.Hubs.EventHandlers;
using CoreBanking.API.Hubs.Management;
using CoreBanking.API.Mappings;
using CoreBanking.API.Middleware;
using CoreBanking.API.Services;
using CoreBanking.APP.Accounts.Commands.CreateAccount;
using CoreBanking.APP.Accounts.Commands.CreatedAccount;
using CoreBanking.APP.Accounts.EventHandlers;
using CoreBanking.APP.Common.Behaviors;
using CoreBanking.APP.Common.Interfaces;
using CoreBanking.APP.Common.Mappings;
using CoreBanking.Application.Common.Interfaces;
using CoreBanking.Core.Events;
using CoreBanking.Core.Interfaces;
using CoreBanking.Infrastructure.Data;

using CoreBanking.Infrastructure.Repositories;
using CoreBanking.Infrastructure.Services;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Polly;
using Polly.Extensions.Http;
using CoreBanking.APP.External.Interfaces;
using CoreBanking.APP.External.HttpClients;
using CoreBanking.API.gRPC.Interceptors;
using CoreBanking.APP.Common.Models;
using Azure.Messaging.ServiceBus;
using CoreBanking.Infrastructure.ServiceBus;
// using Polly.Extensions.Http;

namespace CoreBanking.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);


            // ------------------- SERVICES -------------------

            builder.Services.AddDbContext<BankingDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            // Core dependencies
            builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
            builder.Services.AddScoped<IAccountRepository, AccountRepository>();
            builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
            builder.Services.AddHttpClient<ICreditScoringServiceClient, CreditScoringServiceClient>(client =>
 {
     client.BaseAddress = new Uri(builder.Configuration["CreditScoringApi:BaseUrl"] ?? "https://api.example.com");
     client.DefaultRequestHeaders.Add("Accept", "application/json");
 });

            // Event handlers
            builder.Services.AddTransient<INotificationHandler<AccountCreatedEvent>, AccountCreatedEventHandler>();
            builder.Services.AddTransient<INotificationHandler<MoneyTransferedEVent>, MoneyTransferedEventHandler>();
            builder.Services.AddTransient<INotificationHandler<InsufficientFundsEvent>, InsufficientFundsEventHandler>();
            builder.Services.AddTransient<INotificationHandler<MoneyTransferedEVent>, RealTimeNotificationEventHandler>();

            // Pipeline behaviors
            builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(DomainEventsBehavior<,>));
            builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
            builder.Services.AddSignalR(options =>
              {
                  options.EnableDetailedErrors = builder.Environment.IsDevelopment();
                  options.KeepAliveInterval = TimeSpan.FromSeconds(15);
                  options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
                  options.MaximumReceiveMessageSize = 64 * 1024; // 64KB
              })
              .AddMessagePackProtocol();

            // Add connection state management
            builder.Services.AddSingleton<ConnectionStateService>();

            // Add hosted services
            builder.Services.AddHostedService<TransactionBroadcastService>();

            // Add external HTTP clients with resilience
            builder.Services.AddExternalHttpClients(builder.Configuration);

            // Add resilience services
            builder.Services.AddSingleton<IResilientHttpClientService, ResilientHttpClientService>();

            builder.Services.AddSingleton(HttpPolicyExtensions
     .HandleTransientHttpError()
     .OrResult(msg => !msg.IsSuccessStatusCode)
     .WaitAndRetryAsync(
         retryCount: 3,
         sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
         onRetry: (outcome, timespan, retryCount, context) =>
         {
             var logger = ContextExtensions.GetLogger(context);

             logger?.LogWarning("Retry {RetryCount} after {Delay}ms",
                 retryCount, timespan.TotalMilliseconds);
         }));

            // gRPC + Reflection
            builder.Services.AddGrpc(options =>
            {
                options.EnableDetailedErrors = true;
                options.Interceptors.Add<ExceptionInterceptor>(); // I added this for the gRPC service to handle exceptions and not the global exception handler middleware
            });
            builder.Services.AddGrpcReflection();

            // SignalR
            builder.Services.AddSignalR();

            // CORS for development (allows browser clients to connect)
            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyMethod()
                          .AllowAnyHeader();
                });
            });

            // MediatR setup
            builder.Services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(typeof(CreateAccountCommand).Assembly);
                cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
                cfg.AddOpenBehavior(typeof(LoggingBehaviour<,>));
                cfg.AddOpenBehavior(typeof(DomainEventsBehavior<,>));
            });

            // Validation and mapping
            builder.Services.AddValidatorsFromAssembly(typeof(CreateAccountCommandValidator).Assembly);
            builder.Services.AddAutoMapper(cfg => { }, typeof(AccountProfile).Assembly);
            builder.Services.AddAutoMapper(cfg => { }, typeof(AccountGrpcProfile).Assembly);

            // Outbox
            builder.Services.AddScoped<IOutboxMessageProcessor, OutboxMessageProcessor>();
            builder.Services.AddHostedService<OutboxBackgroundService>();

            builder.Services.AddScoped<INotificationHandler<MoneyTransferedEVent>, RealTimeNotificationEventHandler>();

            // Controllers + Swagger
            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "CoreBanking API",
                    Version = "v1",
                    Description = "A modern banking API built with Clean Architecture, DDD, and CQRS"
                });
            });

            // Kestrel multi-protocol setup
            builder.WebHost.ConfigureKestrel(options =>
            {
                // HTTP/1.1 for REST, Swagger, etc.
                options.ListenLocalhost(5037, o => o.Protocols = HttpProtocols.Http1);

                // HTTP/1.1 and HTTP/2 for gRPC, SignalR, and static files
                // This allows the same port to serve both gRPC (HTTP/2) and SignalR/HTML (HTTP/1.1)
                options.ListenLocalhost(7288, o =>
                {
                    o.UseHttps();

                });
            });

            builder.Services.Configure<ResilienceOptions>(builder.Configuration.GetSection("Resilience"));

            // Add advanced Polly policies
            builder.Services.AddSingleton<AdvancedPollyPolicies>();

            // Add simulated external services
            builder.Services.AddSingleton<ISimulatedCreditScoringService, SimulatedCreditScoringService>();

            // Add Azure Service Bus (simulated for now - will configure properly in subscequent class)
            // builder.Services.AddSingleton<IServiceBusSender>(provider =>
            // {
            //     var logger = provider.GetRequiredService<ILogger<ServiceBusSender>>();
            //     // For today, we'll use a mock. Tomorrow we'll add real Azure Service Bus connection
            //     return new MockServiceBusSender(logger);
            // });

            builder.Services.AddSingleton<IEventPublisher, ServiceBusEventPublisher>();
            builder.Services.AddScoped<IDomainEventDispatcher, ServiceBusEventDispatcher>();
            // builder.Services.AddTransient<IResilienceService, ResilienceService>();

            var app = builder.Build();

            // ------------------- PIPELINE -------------------

            app.UseHttpsRedirection();

            app.UseStaticFiles(); // Enables wwwroot

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger(options => options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi2_0);
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "CoreBanking API v1");
                    c.RoutePrefix = "swagger";
                });

                app.MapGrpcReflectionService();
            }

            app.UseAuthorization();

            app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

            // ------------------- ROUTING -------------------

            // REST API
            app.MapControllers();


            // gRPC endpoints
            app.MapGrpcService<AccountGrpcService>();
            app.MapGrpcService<EnhancedAccountGrpcService>();

            // SignalR hub
            app.MapHub<EnhancedNotificationHub>("/hubs/enhanced-notifications");
            app.MapHub<NotificationHub>("/hubs/notifications");
            app.MapHub<EnhancedTransactionHub>("/hubs/transactions"); // Use EnhancedTransactionHub for advanced features (SubscribeToTransactions, GetConnectionStats)
            app.MapHub<TransactionHub>("/hubs/transactions-basic"); // Keep basic TransactionHub on different path

            // Static file fallback (optional)
            app.MapFallbackToFile("index.html");
            app.UseWebSockets();


            // Root landing page
            app.MapGet("/", () => "CoreBanking API is running. Visit /swagger for REST or use gRPC client.");

            app.Run();
        }
    }
}
