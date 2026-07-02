using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopLite.Application.Messaging.Events;

namespace ShopLite.Infrastructure.Messaging;

/// <summary>
/// Фоновый consumer, который читает события создания заказа из Kafka.
/// В учебном варианте просто пишет событие в лог.
/// 
/// Этот класс запускается вместе с приложением как hosted service.
/// Он не вызывается через контроллер и не ждет HTTP-запрос.
/// Его задача — постоянно слушать Kafka topic и реагировать на новые сообщения.
/// </summary>
public class OrderCreatedConsumerBackgroundService : BackgroundService
{
    /// <summary>
    /// Настройки Kafka из appsettings.json.
    /// Например:
    /// BootstrapServers,
    /// ConsumerGroupId,
    /// OrderCreatedTopic.
    /// </summary>
    private readonly KafkaOptions _options;

    /// <summary>
    /// Логгер для записи информации, предупреждений и ошибок.
    /// Через него мы видим, стартовал ли consumer,
    /// получил ли сообщение,
    /// была ли ошибка Kafka или JSON.
    /// </summary>
    private readonly ILogger<OrderCreatedConsumerBackgroundService> _logger;

    /// <summary>
    /// Конструктор.
    /// 
    /// IOptions<KafkaOptions> приходит из DI-контейнера.
    /// Это способ получить настройки Kafka, привязанные из appsettings.json.
    /// 
    /// ILogger тоже приходит из DI.
    /// </summary>
    public OrderCreatedConsumerBackgroundService(
        IOptions<KafkaOptions> options,
        ILogger<OrderCreatedConsumerBackgroundService> logger)
    {
        // Достаем реальный объект KafkaOptions из оболочки IOptions.
        _options = options.Value;

        // Сохраняем логгер в поле класса.
        _logger = logger;
    }

    /// <summary>
    /// ExecuteAsync вызывается автоматически, когда приложение стартует.
    /// 
    /// BackgroundService сам вызывает этот метод.
    /// Нам не нужно вызывать его вручную.
    /// 
    /// stoppingToken — это токен отмены.
    /// Он сообщает сервису, что приложение останавливается
    /// и нужно корректно завершить работу.
    /// </summary>
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Запускаем синхронный метод Consume в отдельной задаче.
        // Это нужно потому, что Consume внутри содержит бесконечный цикл чтения Kafka.
        //
        // Важно: Confluent.Kafka Consume() — блокирующий метод.
        // Он ждет сообщение и не является async.
        return Task.Run(() => Consume(stoppingToken), stoppingToken);
    }

    /// <summary>
    /// Основной метод чтения сообщений из Kafka.
    /// 
    /// Он:
    /// 1. Проверяет настройки.
    /// 2. Создает Kafka consumer.
    /// 3. Подписывается на topic.
    /// 4. В цикле читает сообщения.
    /// 5. Десериализует JSON в OrderCreatedEvent.
    /// 6. Логирует событие.
    /// 7. Подтверждает offset через Commit.
    /// </summary>
    private void Consume(CancellationToken stoppingToken)
    {
        // Проверяем, указан ли адрес Kafka.
        // Без BootstrapServers consumer не знает, куда подключаться.
        if (string.IsNullOrWhiteSpace(_options.BootstrapServers))
        {
            _logger.LogWarning("Kafka consumer was not started because BootstrapServers is empty.");
            return;
        }

        // Проверяем, указана ли consumer group.
        // ConsumerGroupId нужен Kafka, чтобы понимать,
        // какая группа потребителей читает сообщения
        // и какие offset'ы уже были обработаны.
        if (string.IsNullOrWhiteSpace(_options.ConsumerGroupId))
        {
            _logger.LogWarning("Kafka consumer was not started because ConsumerGroupId is empty.");
            return;
        }

        // Проверяем, указан ли topic, из которого надо читать сообщения.
        // В нашем случае это topic событий создания заказа.
        if (string.IsNullOrWhiteSpace(_options.OrderCreatedTopic))
        {
            _logger.LogWarning("Kafka consumer was not started because OrderCreatedTopic is empty.");
            return;
        }

        // Создаем конфигурацию Kafka consumer.
        var consumerConfig = new ConsumerConfig
        {
            // Адрес Kafka broker'а.
            // Например: localhost:9092 или kafka:9092 в Docker-сети.
            BootstrapServers = _options.BootstrapServers,

            // Идентификатор группы consumer'ов.
            // Kafka хранит offset'ы именно для consumer group.
            GroupId = _options.ConsumerGroupId,

            // Если у этой consumer group еще нет сохраненного offset'а,
            // то читать сообщения с самого начала topic'а.
            //
            // Для учебного проекта это удобно,
            // потому что можно увидеть уже отправленные сообщения.
            AutoOffsetReset = AutoOffsetReset.Earliest,

            // Отключаем автоматический commit offset'ов.
            //
            // Это значит:
            // Kafka не будет автоматически считать сообщение обработанным.
            // Мы сами вручную вызовем consumer.Commit(result)
            // только после успешной обработки сообщения.
            EnableAutoCommit = false
        };

        // Создаем Kafka consumer.
        //
        // string, string означает:
        // Key сообщения — string,
        // Value сообщения — string.
        //
        // То есть мы ожидаем, что producer отправляет JSON как строку.
        using var consumer = new ConsumerBuilder<string, string>(consumerConfig)
            .Build();

        // Подписываемся на topic.
        // С этого момента consumer готов читать сообщения из указанного topic'а.
        consumer.Subscribe(_options.OrderCreatedTopic);

        // Пишем в лог, что consumer успешно стартовал.
        _logger.LogInformation(
            "Kafka consumer started. Topic: {Topic}. GroupId: {GroupId}",
            _options.OrderCreatedTopic,
            _options.ConsumerGroupId);

        try
        {
            // Основной бесконечный цикл чтения сообщений.
            //
            // Пока приложение не остановлено,
            // consumer будет ждать и читать новые сообщения из Kafka.
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Блокирующий вызов.
                    //
                    // Если сообщений нет, consumer будет ждать.
                    // Если сообщение появилось, Kafka вернет ConsumeResult.
                    //
                    // В result будет:
                    // - Topic
                    // - Partition
                    // - Offset
                    // - Message.Key
                    // - Message.Value
                    var result = consumer.Consume(stoppingToken);

                    // Десериализуем JSON из Kafka-сообщения
                    // в объект OrderCreatedEvent.
                    //
                    // result.Message.Value — это строка JSON,
                    // которую ранее отправил producer.
                    var orderCreatedEvent = JsonSerializer.Deserialize<OrderCreatedEvent>(
                        result.Message.Value,
                        new JsonSerializerOptions
                        {
                            // Разрешаем не учитывать регистр имен свойств.
                            //
                            // Например, JSON может содержать:
                            // orderId
                            //
                            // А C# класс:
                            // OrderId
                            //
                            // При PropertyNameCaseInsensitive = true
                            // это нормально сопоставится.
                            PropertyNameCaseInsensitive = true
                        });

                    // Если десериализация вернула null,
                    // значит сообщение не удалось превратить в OrderCreatedEvent.
                    if (orderCreatedEvent is null)
                    {
                        // Пишем предупреждение в лог.
                        _logger.LogWarning(
                            "Kafka message could not be deserialized. Topic: {Topic}. Key: {Key}",
                            result.Topic,
                            result.Message.Key);

                        // Подтверждаем offset вручную.
                        //
                        // То есть говорим Kafka:
                        // это сообщение мы больше не хотим читать повторно.
                        //
                        // В учебном варианте это нормально,
                        // иначе битое сообщение могло бы читаться бесконечно.
                        consumer.Commit(result);

                        // Переходим к следующей итерации цикла.
                        continue;
                    }

                    // Если сообщение успешно десериализовалось,
                    // пишем основную информацию о событии в лог.
                    //
                    // На этом этапе мы уже доказали,
                    // что событие из Kafka прочитано и распознано.
                    _logger.LogInformation(
                        "OrderCreatedEvent consumed. OrderId: {OrderId}. Email: {Email}. Total: {TotalAmount}. Items: {ItemsCount}",
                        orderCreatedEvent.OrderId,
                        orderCreatedEvent.CustomerEmail,
                        orderCreatedEvent.TotalAmount,
                        orderCreatedEvent.Items.Count);

                    // Вручную подтверждаем offset.
                    //
                    // Это означает:
                    // сообщение успешно обработано,
                    // consumer group может считать его прочитанным.
                    //
                    // При следующем запуске этот consumer начнет читать
                    // уже со следующего offset'а.
                    consumer.Commit(result);
                }
                catch (ConsumeException exception)
                {
                    // Ошибка чтения из Kafka.
                    //
                    // Например:
                    // - Kafka broker недоступен;
                    // - проблема с partition;
                    // - проблема с group coordinator;
                    // - внутренняя ошибка Kafka-клиента.
                    _logger.LogError(
                        exception,
                        "Kafka consume error. Reason: {Reason}",
                        exception.Error.Reason);
                }
                catch (JsonException exception)
                {
                    // Ошибка парсинга JSON.
                    //
                    // Например:
                    // Kafka-сообщение пришло,
                    // но result.Message.Value не является корректным JSON
                    // или структура JSON несовместима с OrderCreatedEvent.
                    _logger.LogError(
                        exception,
                        "Kafka message JSON parse error.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Это нормальная ситуация при остановке приложения.
            //
            // Например:
            // приложение завершает работу,
            // stoppingToken отменяется,
            // consumer.Consume(stoppingToken) выбрасывает OperationCanceledException.
            _logger.LogInformation("Kafka consumer stopping.");
        }
        finally
        {
            // Корректно закрываем consumer.
            //
            // Close сообщает Kafka,
            // что consumer выходит из consumer group.
            //
            // Это помогает Kafka быстрее перераспределить partition'ы
            // между другими consumer'ами этой группы.
            consumer.Close();
        }
    }
}