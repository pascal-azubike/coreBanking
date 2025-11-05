using System;

namespace CoreBanking.APP.Common.Interfaces;

public interface IDomainEventDispatcher
{
    Task DispatcherDomainEventsAsync(CancellationToken cancellationToken);
}
