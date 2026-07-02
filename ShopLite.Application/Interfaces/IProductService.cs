using ShopLite.Application.Common;
using ShopLite.Application.DTOs.Products;

namespace ShopLite.Application.Interfaces;

/// <summary>
/// Сервис для работы с товарами.
/// Контроллер будет зависеть от этого интерфейса, а не от DbContext напрямую.
/// </summary>
public interface IProductService
{
    Task<PagedResult<ProductResponseDto>> GetProductsAsync(
        ProductListQuery query,
        CancellationToken cancellationToken);

    Task<ProductResponseDto?> GetProductByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<OperationResult<ProductResponseDto>> CreateProductAsync(
        CreateProductRequestDto request,
        CancellationToken cancellationToken);

    Task<OperationResult<ProductResponseDto>> UpdateProductAsync(
        Guid id,
        UpdateProductRequestDto request,
        CancellationToken cancellationToken);

    Task<OperationResult<bool>> DeleteProductAsync(
        Guid id,
        CancellationToken cancellationToken);
}