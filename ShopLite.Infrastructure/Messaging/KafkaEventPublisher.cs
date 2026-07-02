using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopLite.Application.Messaging;

namespace ShopLite.Infrastructure.Messaging;

/// <summary>
/// Kafka-реализация публикации событий.
/// Сериализует событие в JSON и отправляет его в указанный topic.
/// </summary>
public class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaEventPublisher> _logger;

    public KafkaEventPublisher(
        IOptions<KafkaOptions> options,
        ILogger<KafkaEventPublisher> logger)
    {
        _logger = logger;

        var kafkaOptions = options.Value;

        if (string.IsNullOrWhiteSpace(kafkaOptions.BootstrapServers))
        {
            throw new InvalidOperationException("Kafka BootstrapServers is not configured.");
        }

        var producerConfig = new ProducerConfig
        {
            BootstrapServers = kafkaOptions.BootstrapServers,
            Acks = Acks.All
        };

        _producer = new ProducerBuilder<string, string>(producerConfig)
            .Build();
    }

    public async Task PublishAsync<TEvent>(
        string topic,
        string key,
        TEvent @event,
        CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(
            @event,
            new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

        var message = new Message<string, string>
        {
            Key = key,
            Value = json
        };

        var result = await _producer.ProduceAsync(
            topic,
            message,
            cancellationToken);

        _logger.LogInformation(
            "Kafka event published. Topic: {Topic}. Partition: {Partition}. Offset: {Offset}. Key: {Key}",
            result.Topic,
            result.Partition.Value,
            result.Offset.Value,
            key);
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}