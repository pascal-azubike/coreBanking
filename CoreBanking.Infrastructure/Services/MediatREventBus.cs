using CoreBanking.APP.Common.Events;
using CoreBanking.APP.Common.Interfaces;
using CoreBanking.Core.Interfaces;
using MediatR;

namespace CoreBanking.Infrastructure.Services;

public class MediatREventBus : IEventBus
{
    private readonly IMediator _mediator;

    public MediatREventBus(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var notificationType = typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType());
        var notification = Activator.CreateInstance(notificationType, domainEvent);
        if (notification is INotification typed)
        {
            await _mediator.Publish(typed, cancellationToken);
        }
    }
}


