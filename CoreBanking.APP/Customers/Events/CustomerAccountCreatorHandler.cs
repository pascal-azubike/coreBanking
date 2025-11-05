using CoreBanking.APP.Accounts.Commands.CreateAccount;
using CoreBanking.APP.Common.Events;
using CoreBanking.Core.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CoreBanking.APP.Customers.Events;

public class CustomerAccountCreatorHandler : INotificationHandler<DomainEventNotification<CustomerCreatedEvent>>
{
    private readonly IMediator _mediator;
    private readonly ILogger<CustomerAccountCreatorHandler> _logger;

    public CustomerAccountCreatorHandler(IMediator mediator, ILogger<CustomerAccountCreatorHandler> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Handle(DomainEventNotification<CustomerCreatedEvent> notification, CancellationToken cancellationToken)
    {
        var @event = notification.DomainEvent;
        _logger.LogInformation("Auto-creating default account for customer {CustomerId}", @event.CustomerId);

        var command = new CreateAccountCommand
        {
            CustomerId = CustomerId.Create(@event.CustomerId),
            AccountType = "Checking",
            InitialDeposit = 0m,
            Currency = "NGN"
        };

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            _logger.LogWarning("Failed to auto-create account for customer {CustomerId}: {Errors}", @event.CustomerId, string.Join("; ", result.Errors));
        }
        else
        {
            _logger.LogInformation("Auto-created account for customer {CustomerId}", @event.CustomerId);
        }
    }
}


