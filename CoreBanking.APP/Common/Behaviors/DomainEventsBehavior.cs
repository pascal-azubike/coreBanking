using System;
using CoreBanking.APP.Common.Interfaces;
using CoreBanking.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CoreBanking.APP.Common.Behaviors;

public class DomainEventsBehavior<Trequest, TResponse> : IPipelineBehavior<Trequest, TResponse> where Trequest : IRequest<TResponse>
{

    private readonly IDomainEventDispatcher _dispatcher;
    private readonly ILogger<DomainEventsBehavior<Trequest, TResponse>> _logger;
    public DomainEventsBehavior(IDomainEventDispatcher dispatcher, ILogger<DomainEventsBehavior<Trequest, TResponse>> logger)
    {
        _dispatcher = dispatcher;
        _logger = logger;
    }

    public async Task<TResponse> Handle(Trequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing domain events for {RequestType}", typeof(Trequest).Name);
        var response = await next();

        await _dispatcher.DispatchDomainEventsAsync(cancellationToken);
        return response;

    }
}
