namespace ShopLite.Infrastructure.Messaging;

/// <summary>
/// Настройки Kafka из appsettings.
/// </summary>
public class KafkaOptions
{
    public const string SectionName = "Kafka";

    public string BootstrapServers { get; set; } = string.Empty;

    public string ConsumerGroupId { get; set; } = string.Empty;

    public string OrderCreatedTopic { get; set; } = string.Empty;
}