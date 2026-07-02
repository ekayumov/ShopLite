using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShopLite.Application.Interfaces;
using ShopLite.Application.Messaging;
using ShopLite.Infrastructure.Data;
using ShopLite.Infrastructure.Messaging;
using ShopLite.Infrastructure.Services;

namespace ShopLite.Infrastructure.Extensions;

/// <summary>
/// Регистрация сервисов Infrastructure-слоя.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured.");
        }

        services.AddDbContext<ShopLiteDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
        });

        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IOrderService, OrderService>();

        services.Configure<KafkaOptions>(
        configuration.GetSection(KafkaOptions.SectionName));

        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

        services.AddHostedService<OrderCreatedConsumerBackgroundService>();
        return services;
    }
}