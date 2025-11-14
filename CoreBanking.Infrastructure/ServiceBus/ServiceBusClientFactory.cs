using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace CoreBanking.Infrastructure.ServiceBus
{
    public class ServiceBusClientFactory : IServiceBusClientFactory, IAsyncDisposable
    {
        private readonly ServiceBusClient _client;
        private readonly ILogger<ServiceBusClientFactory> _logger;

        // Explicitly use fully qualified Azure types to avoid namespace conflicts
        private readonly ConcurrentDictionary<string, Azure.Messaging.ServiceBus.ServiceBusSender> _senders = new();
        private readonly ConcurrentDictionary<string, Azure.Messaging.ServiceBus.ServiceBusReceiver> _receivers = new();

        public ServiceBusClientFactory(string connectionString, ILogger<ServiceBusClientFactory> logger)
        {
            _client = new ServiceBusClient(connectionString, new ServiceBusClientOptions
            {
                RetryOptions = new ServiceBusRetryOptions
                {
                    Mode = ServiceBusRetryMode.Exponential,
                    MaxRetries = 5,
                    Delay = TimeSpan.FromSeconds(1),
                    MaxDelay = TimeSpan.FromSeconds(30)
                }
            });
            _logger = logger;
        }

        public ServiceBusClient CreateClient() => _client;

        public Azure.Messaging.ServiceBus.ServiceBusSender CreateSender(string queueOrTopicName)
        {
            return _senders.GetOrAdd(queueOrTopicName, name =>
            {
                var sender = _client.CreateSender(name);
                _logger.LogDebug("Created Service Bus sender for {Destination}", name);
                return sender;
            });
        }

        public Azure.Messaging.ServiceBus.ServiceBusReceiver CreateReceiver(
            string queueName,
            ServiceBusReceiverOptions? options = null)
        {
            var key = $"{queueName}-{options?.ReceiveMode}";
            return _receivers.GetOrAdd(key, _ =>
            {
                var receiver = _client.CreateReceiver(queueName, options ?? new ServiceBusReceiverOptions());
                _logger.LogDebug("Created Service Bus receiver for {Queue}", queueName);
                return receiver;
            });
        }

        public ServiceBusProcessor CreateProcessor(
            string queueName,
            ServiceBusProcessorOptions? options = null)
        {
            var processor = _client.CreateProcessor(queueName, options ?? new ServiceBusProcessorOptions());
            _logger.LogDebug("Created Service Bus processor for queue: {Queue}", queueName);
            return processor;
        }

        public ServiceBusProcessor CreateProcessor(
            string topicName,
            string subscriptionName,
            ServiceBusProcessorOptions? options = null)
        {
            var processor = _client.CreateProcessor(topicName, subscriptionName, options ?? new ServiceBusProcessorOptions());
            _logger.LogDebug("Created Service Bus processor for topic: {Topic}, subscription: {Subscription}",
                topicName, subscriptionName);
            return processor;
        }

        public async ValueTask DisposeAsync()
        {
            foreach (var sender in _senders.Values)
            {
                await sender.DisposeAsync();
            }

            foreach (var receiver in _receivers.Values)
            {
                await receiver.DisposeAsync();
            }

            await _client.DisposeAsync();
        }

        ServiceBusSender IServiceBusClientFactory.CreateSender(string queueOrTopicName)
        {
            throw new NotImplementedException();
        }
    }
}
