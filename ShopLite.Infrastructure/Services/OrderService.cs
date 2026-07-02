using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopLite.Application.Common;
using ShopLite.Application.DTOs.Orders;
using ShopLite.Application.Interfaces;
using ShopLite.Application.Messaging;
using ShopLite.Application.Messaging.Events;
using ShopLite.Domain.Entities;
using ShopLite.Domain.Enums;
using ShopLite.Infrastructure.Data;
using ShopLite.Infrastructure.Messaging;

namespace ShopLite.Infrastructure.Services;

/// <summary>
/// Реализация сервиса заказов.
/// 
/// Этот класс отвечает за основную бизнес-логику заказов:
/// 1. Получение списка заказов.
/// 2. Получение одного заказа по Id.
/// 3. Создание заказа.
/// 4. Изменение статуса заказа.
/// 5. Удаление отмененного заказа.
/// 
/// Также именно здесь после создания заказа формируется событие OrderCreatedEvent
/// и отправляется в Kafka.
/// </summary>
public class OrderService : IOrderService
{
    /// <summary>
    /// EF Core DbContext.
    /// Через него сервис работает с базой данных:
    /// Orders, Products, OrderItems.
    /// </summary>
    private readonly ShopLiteDbContext _dbContext;

    /// <summary>
    /// Абстракция для публикации событий.
    /// 
    /// OrderService не знает напрямую, как именно сообщение отправляется в Kafka.
    /// Он просто вызывает PublishAsync().
    /// 
    /// Это правильнее, чем создавать Kafka producer прямо внутри OrderService.
    /// </summary>
    private readonly IEventPublisher _eventPublisher;

    /// <summary>
    /// Настройки Kafka из appsettings.json.
    /// 
    /// Здесь используется OrderCreatedTopic,
    /// то есть название Kafka-топика, куда надо отправить событие создания заказа.
    /// </summary>
    private readonly KafkaOptions _kafkaOptions;

    /// <summary>
    /// Логгер для записи ошибок и диагностической информации.
    /// Например, если заказ создался, но событие в Kafka не отправилось.
    /// </summary>
    private readonly ILogger<OrderService> _logger;

    /// <summary>
    /// Конструктор сервиса.
    /// 
    /// Все зависимости приходят через DI-контейнер:
    /// - DbContext для работы с БД;
    /// - IEventPublisher для отправки событий;
    /// - KafkaOptions для настроек Kafka;
    /// - ILogger для логирования.
    /// </summary>
    public OrderService(
        ShopLiteDbContext dbContext,
        IEventPublisher eventPublisher,
        IOptions<KafkaOptions> kafkaOptions,
        ILogger<OrderService> logger)
    {
        _dbContext = dbContext;
        _eventPublisher = eventPublisher;

        // IOptions<KafkaOptions> — это оболочка над настройками.
        // .Value достает сам объект KafkaOptions.
        _kafkaOptions = kafkaOptions.Value;

        _logger = logger;
    }

    /// <summary>
    /// Получить список всех заказов.
    /// 
    /// Метод читает заказы из БД,
    /// подтягивает позиции заказа и товары,
    /// затем преобразует сущности Domain в DTO для ответа API.
    /// </summary>
    public async Task<IReadOnlyList<OrderResponseDto>> GetOrdersAsync(
        CancellationToken cancellationToken)
    {
        var orders = await _dbContext.Orders

            // AsNoTracking используется для read-only запросов.
            // EF Core не будет отслеживать изменения этих сущностей,
            // поэтому запрос будет легче и быстрее.
            .AsNoTracking()

            // Подгружаем коллекцию Items у заказа.
            .Include(x => x.Items)

            // Для каждого OrderItem подгружаем связанный Product.
            // Это нужно, чтобы в DTO вернуть ProductName и ProductArticle.
            .ThenInclude(x => x.Product)

            // Сортируем заказы от новых к старым.
            .OrderByDescending(x => x.CreatedAtUtc)

            // Проецируем сущности Order в OrderResponseDto.
            // Это хорошо: наружу не отдаем Entity напрямую.
            .Select(x => new OrderResponseDto
            {
                Id = x.Id,
                CustomerEmail = x.CustomerEmail,
                Status = x.Status,
                CreatedAtUtc = x.CreatedAtUtc,

                // Считаем общую сумму заказа:
                // количество * цена за единицу по каждой позиции.
                TotalAmount = x.Items.Sum(i => i.Quantity * i.UnitPrice),

                // Преобразуем позиции заказа в DTO.
                Items = x.Items.Select(i => new OrderItemResponseDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.Product.Name,
                    ProductArticle = i.Product.Article,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TotalPrice = i.Quantity * i.UnitPrice
                }).ToList()
            })

            // Здесь запрос реально выполняется в БД.
            .ToListAsync(cancellationToken);

        return orders;
    }

    /// <summary>
    /// Получить один заказ по Id.
    /// 
    /// Логика почти такая же, как в GetOrdersAsync,
    /// но добавлен фильтр Where(x => x.Id == id)
    /// и возвращается один объект или null.
    /// </summary>
    public async Task<OrderResponseDto?> GetOrderByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var order = await _dbContext.Orders
            .AsNoTracking()
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)

            // Ищем конкретный заказ по идентификатору.
            .Where(x => x.Id == id)

            // Сразу преобразуем Entity в DTO.
            .Select(x => new OrderResponseDto
            {
                Id = x.Id,
                CustomerEmail = x.CustomerEmail,
                Status = x.Status,
                CreatedAtUtc = x.CreatedAtUtc,
                TotalAmount = x.Items.Sum(i => i.Quantity * i.UnitPrice),
                Items = x.Items.Select(i => new OrderItemResponseDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.Product.Name,
                    ProductArticle = i.Product.Article,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TotalPrice = i.Quantity * i.UnitPrice
                }).ToList()
            })

            // Вернет первый найденный заказ или null.
            .FirstOrDefaultAsync(cancellationToken);

        return order;
    }

    /// <summary>
    /// Создать заказ.
    /// 
    /// Это основной метод.
    /// Здесь происходит:
    /// 1. Валидация входного DTO.
    /// 2. Нормализация email.
    /// 3. Группировка одинаковых товаров.
    /// 4. Проверка существования товаров.
    /// 5. Проверка активности товаров.
    /// 6. Проверка остатков.
    /// 7. Создание заказа в транзакции.
    /// 8. Уменьшение остатков.
    /// 9. Сохранение заказа.
    /// 10. Commit транзакции.
    /// 11. Формирование OrderCreatedEvent.
    /// 12. Отправка события в Kafka.
    /// 13. Возврат DTO созданного заказа.
    /// </summary>
    public async Task<OperationResult<OrderResponseDto>> CreateOrderAsync(
        CreateOrderRequestDto request,
        CancellationToken cancellationToken)
    {
        // Проверяем входные данные:
        // email, наличие товаров, ProductId, Quantity.
        var validationError = ValidateCreateOrderRequest(request);

        // Если есть ошибка валидации, возвращаем 400 Bad Request.
        if (validationError is not null)
        {
            return OperationResult<OrderResponseDto>.Fail(validationError, 400);
        }

        // Нормализуем email.
        // Пока только Trim(), то есть убираем пробелы в начале и конце.
        var normalizedEmail = request.CustomerEmail.Trim();

        // Группируем позиции заказа по ProductId.
        //
        // Это нужно на случай, если клиент отправил один и тот же товар несколько раз:
        //
        // Product A, Quantity 1
        // Product A, Quantity 2
        //
        // После группировки будет:
        //
        // Product A, Quantity 3
        var normalizedItems = request.Items
            .GroupBy(x => x.ProductId)
            .Select(x => new
            {
                ProductId = x.Key,
                Quantity = x.Sum(i => i.Quantity)
            })
            .ToList();

        // Получаем список Id товаров, которые есть в заказе.
        var productIds = normalizedItems
            .Select(x => x.ProductId)
            .ToList();

        // Загружаем из БД все товары, которые указаны в заказе.
        var products = await _dbContext.Products
            .Where(x => productIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        // Проверяем, что все товары реально найдены.
        //
        // Если клиент передал ProductId, которого нет в БД,
        // количество найденных товаров будет меньше количества ProductId.
        if (products.Count != productIds.Count)
        {
            return OperationResult<OrderResponseDto>.Fail(
                "Один или несколько товаров не найдены.",
                400);
        }

        // Проверяем каждый товар из заказа.
        foreach (var orderItem in normalizedItems)
        {
            var product = products.First(x => x.Id == orderItem.ProductId);

            // Если товар неактивен, заказать его нельзя.
            if (!product.IsActive)
            {
                return OperationResult<OrderResponseDto>.Fail(
                    $"Товар '{product.Name}' недоступен для заказа.",
                    409);
            }

            // Проверяем остаток на складе.
            // Если товара меньше, чем хочет клиент, возвращаем 409 Conflict.
            if (product.StockQuantity < orderItem.Quantity)
            {
                return OperationResult<OrderResponseDto>.Fail(
                    $"Недостаточно товара '{product.Name}' на складе. Доступно: {product.StockQuantity}.",
                    409);
            }
        }

        // Начинаем транзакцию.
        //
        // Она нужна, чтобы создание заказа и уменьшение остатков
        // были одной атомарной операцией.
        //
        // Если что-то пойдет не так до Commit,
        // изменения не должны частично сохраниться.
        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        // Создаем сущность заказа.
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerEmail = normalizedEmail,
            Status = OrderStatus.Created,
            CreatedAtUtc = DateTime.UtcNow
        };

        // Формируем позиции заказа.
        foreach (var item in normalizedItems)
        {
            var product = products.First(x => x.Id == item.ProductId);

            // Уменьшаем остаток товара на складе.
            //
            // Это изменение EF Core отследит,
            // потому что product был загружен из DbContext.
            product.StockQuantity -= item.Quantity;

            // Добавляем позицию в заказ.
            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                ProductId = product.Id,
                Quantity = item.Quantity,

                // Фиксируем цену на момент заказа.
                // Это правильно: если цена товара потом изменится,
                // старый заказ должен сохранить старую цену.
                UnitPrice = product.Price
            });
        }

        // Добавляем заказ в DbContext.
        _dbContext.Orders.Add(order);

        // Сохраняем:
        // - новый заказ;
        // - позиции заказа;
        // - измененные остатки товаров.
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Фиксируем транзакцию.
        //
        // После этого заказ уже реально создан в БД,
        // а остатки товаров уменьшены.
        await transaction.CommitAsync(cancellationToken);

        // Загружаем созданный заказ обратно из БД в формате DTO.
        //
        // Это делается, чтобы вернуть клиенту полноценный ответ:
        // с товарами, артикулами, итоговыми суммами.
        var response = await GetOrderByIdAsync(order.Id, cancellationToken);

        // Формируем событие для Kafka.
        //
        // Важно:
        // Это событие описывает факт, который уже произошел:
        // заказ создан.
        var orderCreatedEvent = new OrderCreatedEvent
        {
            OrderId = order.Id,
            CustomerEmail = order.CustomerEmail,
            CreatedAtUtc = order.CreatedAtUtc,

            // Сумма заказа рассчитывается по позициям заказа.
            TotalAmount = order.Items.Sum(x => x.Quantity * x.UnitPrice),

            // Формируем список позиций события.
            Items = order.Items.Select(x =>
            {
                // Ищем товар, чтобы взять название и артикул.
                var product = products.First(p => p.Id == x.ProductId);

                return new OrderCreatedItemEvent
                {
                    ProductId = x.ProductId,
                    ProductName = product.Name,
                    ProductArticle = product.Article,
                    Quantity = x.Quantity,
                    UnitPrice = x.UnitPrice,
                    TotalPrice = x.Quantity * x.UnitPrice
                };
            }).ToList()
        };

        try
        {
            // Публикуем событие в Kafka.
            //
            // Здесь происходит основная отправка сообщения.
            //
            // topic:
            // _kafkaOptions.OrderCreatedTopic
            //
            // key:
            // order.Id.ToString()
            //
            // message:
            // orderCreatedEvent
            //
            // IEventPublisher внутри должен сериализовать событие в JSON
            // и отправить его через Kafka producer.
            await _eventPublisher.PublishAsync(
                _kafkaOptions.OrderCreatedTopic,
                order.Id.ToString(),
                orderCreatedEvent,
                cancellationToken);
        }
        catch (Exception exception)
        {
            // Если отправка события в Kafka упала,
            // мы логируем ошибку, но заказ НЕ откатываем.
            //
            // Почему?
            // Потому что транзакция БД уже закоммичена выше.
            //
            // В результате возможна ситуация:
            // заказ в БД создан,
            // но событие в Kafka не попало.
            //
            // Для учебного проекта это допустимо.
            // Для реального проекта лучше использовать Outbox Pattern.
            _logger.LogError(
                exception,
                "Failed to publish OrderCreatedEvent. OrderId: {OrderId}",
                order.Id);
        }

        // Возвращаем успешный результат.
        //
        // response! означает:
        // "Я, разработчик, уверен, что response не null".
        //
        // Здесь это почти безопасно, потому что заказ только что был создан.
        // Но теоретически лучше обработать null явно.
        return OperationResult<OrderResponseDto>.Ok(response!);
    }

    /// <summary>
    /// Изменить статус заказа.
    /// 
    /// Метод:
    /// 1. Находит заказ.
    /// 2. Проверяет допустимость перехода статуса.
    /// 3. Если заказ отменяется, возвращает товары на склад.
    /// 4. Сохраняет новый статус.
    /// 5. Возвращает обновленный заказ.
    /// </summary>
    public async Task<OperationResult<OrderResponseDto>> UpdateOrderStatusAsync(
        Guid id,
        UpdateOrderStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        // Ищем заказ вместе с позициями.
        // Items нужны, потому что при отмене заказа
        // нужно вернуть товары на склад.
        var order = await _dbContext.Orders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        // Если заказа нет, возвращаем 404.
        if (order is null)
        {
            return OperationResult<OrderResponseDto>.Fail(
                "Заказ не найден.",
                404);
        }

        // Проверяем, можно ли перейти из текущего статуса в новый.
        //
        // Например:
        // Created -> Paid можно.
        // Completed -> Cancelled нельзя.
        if (!IsAllowedStatusTransition(order.Status, request.Status))
        {
            return OperationResult<OrderResponseDto>.Fail(
                $"Нельзя изменить статус заказа с '{order.Status}' на '{request.Status}'.",
                409);
        }

        // Начинаем транзакцию,
        // потому что при отмене заказа нужно одновременно:
        // - изменить статус заказа;
        // - вернуть остатки товаров.
        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        // Если новый статус Cancelled,
        // и заказ раньше не был отменен,
        // нужно вернуть товары на склад.
        if (request.Status == OrderStatus.Cancelled && order.Status != OrderStatus.Cancelled)
        {
            // Берем ProductId из позиций заказа.
            var productIds = order.Items
                .Select(x => x.ProductId)
                .ToList();

            // Загружаем товары из БД.
            var products = await _dbContext.Products
                .Where(x => productIds.Contains(x.Id))
                .ToListAsync(cancellationToken);

            // Возвращаем количество товаров на склад.
            foreach (var item in order.Items)
            {
                var product = products.FirstOrDefault(x => x.Id == item.ProductId);

                if (product is not null)
                {
                    product.StockQuantity += item.Quantity;
                }
            }
        }

        // Меняем статус заказа.
        order.Status = request.Status;

        // Сохраняем изменения статуса и остатков.
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Фиксируем транзакцию.
        await transaction.CommitAsync(cancellationToken);

        // Получаем обновленный заказ в DTO.
        var response = await GetOrderByIdAsync(order.Id, cancellationToken);

        return OperationResult<OrderResponseDto>.Ok(response!);
    }

    /// <summary>
    /// Удалить заказ.
    /// 
    /// По текущим бизнес-правилам удалить можно только отмененный заказ.
    /// </summary>
    public async Task<OperationResult<bool>> DeleteOrderAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        // Ищем заказ вместе с позициями.
        var order = await _dbContext.Orders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        // Если заказа нет, возвращаем 404.
        if (order is null)
        {
            return OperationResult<bool>.Fail(
                "Заказ не найден.",
                404);
        }

        // Заказ можно удалить только если он отменен.
        //
        // Это нормальное бизнес-ограничение:
        // нельзя удалить активный, оплаченный или завершенный заказ.
        if (order.Status != OrderStatus.Cancelled)
        {
            return OperationResult<bool>.Fail(
                "Удалить можно только отменённый заказ.",
                409);
        }

        // Удаляем заказ из DbContext.
        //
        // Если настроен cascade delete,
        // позиции заказа тоже будут удалены.
        _dbContext.Orders.Remove(order);

        // Сохраняем удаление в БД.
        await _dbContext.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Ok(true);
    }

    /// <summary>
    /// Валидация запроса на создание заказа.
    /// 
    /// Метод возвращает:
    /// - null, если ошибок нет;
    /// - текст ошибки, если запрос некорректен.
    /// </summary>
    private static string? ValidateCreateOrderRequest(CreateOrderRequestDto request)
    {
        // Email обязателен.
        if (string.IsNullOrWhiteSpace(request.CustomerEmail))
        {
            return "Email покупателя обязателен.";
        }

        // Очень простая проверка email.
        //
        // Для учебного проекта допустимо.
        // Для реального проекта лучше использовать более строгую валидацию.
        if (!request.CustomerEmail.Contains('@'))
        {
            return "Email покупателя имеет некорректный формат.";
        }

        // Заказ не может быть пустым.
        if (request.Items.Count == 0)
        {
            return "Заказ должен содержать хотя бы один товар.";
        }

        // Проверяем каждую позицию заказа.
        foreach (var item in request.Items)
        {
            // ProductId обязателен.
            if (item.ProductId == Guid.Empty)
            {
                return "Идентификатор товара обязателен.";
            }

            // Количество должно быть положительным.
            if (item.Quantity <= 0)
            {
                return "Количество товара должно быть больше нуля.";
            }
        }

        // Ошибок нет.
        return null;
    }

    /// <summary>
    /// Проверяет, разрешен ли переход из текущего статуса заказа в новый.
    /// 
    /// Это защита бизнес-процесса.
    /// Например, нельзя перевести Completed-заказ обратно в Created.
    /// </summary>
    private static bool IsAllowedStatusTransition(
        OrderStatus currentStatus,
        OrderStatus newStatus)
    {
        // Переход в тот же самый статус разрешаем.
        // Это делает операцию идемпотентной:
        // повторный запрос с тем же статусом не ломает логику.
        if (currentStatus == newStatus)
        {
            return true;
        }

        // Описываем конечный автомат статусов заказа.
        return currentStatus switch
        {
            // Черновик можно создать или отменить.
            OrderStatus.Draft => newStatus is OrderStatus.Created or OrderStatus.Cancelled,

            // Созданный заказ можно оплатить или отменить.
            OrderStatus.Created => newStatus is OrderStatus.Paid or OrderStatus.Cancelled,

            // Оплаченный заказ можно отгрузить или отменить.
            OrderStatus.Paid => newStatus is OrderStatus.Shipped or OrderStatus.Cancelled,

            // Отгруженный заказ можно только завершить.
            OrderStatus.Shipped => newStatus is OrderStatus.Completed,

            // Завершенный заказ больше нельзя менять.
            OrderStatus.Completed => false,

            // Отмененный заказ больше нельзя менять.
            OrderStatus.Cancelled => false,

            // На случай неизвестного статуса запрещаем переход.
            _ => false
        };
    }
}