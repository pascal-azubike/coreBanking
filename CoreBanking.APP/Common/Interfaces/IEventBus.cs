using CoreBanking.Core.Interfaces;

namespace CoreBanking.APP.Common.Interfaces;

public interface IEventBus
{
    Task PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}


