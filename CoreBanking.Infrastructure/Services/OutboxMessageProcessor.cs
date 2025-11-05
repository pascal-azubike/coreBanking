using System.Text.Json;
using CoreBanking.APP.Common.Interfaces;
using CoreBanking.Core.Interfaces;
using CoreBanking.Infrastructure.Data;
using CoreBanking.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MediatR;
using CoreBanking.APP.Common.Events;


namespace CoreBanking.Core.Persistence.Services;

public class OutboxMessageProcessor : IOutboxMessageProcessor
{
    private readonly BankingDbContext _context;
    // private readonly IEventBus _eventBus;
    private readonly ILogger<OutboxMessageProcessor> _logger;
    private readonly IMediator _mediator;

    public OutboxMessageProcessor(BankingDbContext context,
        ILogger<OutboxMessageProcessor> logger,
        IMediator mediator)
    {
        _context = context;
        // _eventBus = eventBus;
        _logger = logger;
        _mediator = mediator;
    }

    public async Task ProcessOutboxMessagesAsync(CancellationToken cancellationToken = default)
    {
        var messages = await _context.OutboxMessages
            .Where(x => x.ProcessedOn == null && x.RetryCount < 3)
            .OrderBy(x => x.OccurredOn)
            .Take(20)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                var domainEvent = DeserializeMessage(message);
                if (domainEvent != null)
                {
                    var notificationType = typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType());
                    var notification = Activator.CreateInstance(notificationType, domainEvent);
                    if (notification is not null)
                    {
                        await _mediator.Publish((INotification)notification, cancellationToken);
                    }
                }

                message.ProcessedOn = DateTime.UtcNow;
                message.Error = null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process outbox message {MessageId}", message.Id);
                message.RetryCount++;
                message.Error = ex.Message;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static IDomainEvent? DeserializeMessage(OutboxMessage message)
    {
        var eventType = Type.GetType($"CoreBanking.Core.Events.{message.Type}, CoreBanking.Core");
        if (eventType == null)
            return null;

        return JsonSerializer.Deserialize(message.Content, eventType) as IDomainEvent;
    }
}
