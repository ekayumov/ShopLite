using ShopLite.Application.Common;
using ShopLite.Application.DTOs.Categories;

namespace ShopLite.Application.Interfaces;

/// <summary>
/// Сервис для работы с категориями.
/// </summary>
public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponseDto>> GetCategoriesAsync(
        CancellationToken cancellationToken);

    Task<CategoryResponseDto?> GetCategoryByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<OperationResult<CategoryResponseDto>> CreateCategoryAsync(
        CreateCategoryRequestDto request,
        CancellationToken cancellationToken);

    Task<OperationResult<CategoryResponseDto>> UpdateCategoryAsync(
        Guid id,
        UpdateCategoryRequestDto request,
        CancellationToken cancellationToken);

    Task<OperationResult<bool>> DeleteCategoryAsync(
        Guid id,
        CancellationToken cancellationToken);
}