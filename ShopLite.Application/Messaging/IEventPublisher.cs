namespace ShopLite.Application.Messaging;

/// <summary>
/// Абстракция публикации событий.
/// Application-слой не знает, какая конкретно технология используется: Kafka, RabbitMQ или что-то другое.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync<TEvent>(
        string topic,
        string key,
        TEvent @event,
        CancellationToken cancellationToken);
}