using Microsoft.EntityFrameworkCore;
using ShopLite.Application.Common;
using ShopLite.Application.DTOs.Categories;
using ShopLite.Application.Interfaces;
using ShopLite.Domain.Entities;
using ShopLite.Infrastructure.Data;

namespace ShopLite.Infrastructure.Services;

/// <summary>
/// Реализация сервиса категорий.
/// Работает с базой данных через EF Core.
/// </summary>
public class CategoryService : ICategoryService
{
    private readonly ShopLiteDbContext _dbContext;

    public CategoryService(ShopLiteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CategoryResponseDto>> GetCategoriesAsync(
        CancellationToken cancellationToken)
    {
        var categories = await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new CategoryResponseDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                IsActive = x.IsActive,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return categories;
    }

    public async Task<CategoryResponseDto?> GetCategoryByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var category = await _dbContext.Categories
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new CategoryResponseDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                IsActive = x.IsActive,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);

        return category;
    }

    public async Task<OperationResult<CategoryResponseDto>> CreateCategoryAsync(
        CreateCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateCategoryName(request.Name);

        if (validationError is not null)
        {
            return OperationResult<CategoryResponseDto>.Fail(validationError, 400);
        }

        var normalizedName = request.Name.Trim();

        var nameExists = await _dbContext.Categories
            .AnyAsync(x => x.Name == normalizedName, cancellationToken);

        if (nameExists)
        {
            return OperationResult<CategoryResponseDto>.Fail(
                "Категория с таким названием уже существует.",
                409);
        }

        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = normalizedName,
            Description = NormalizeOptionalText(request.Description),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Categories.Add(category);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var response = new CategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive,
            CreatedAtUtc = category.CreatedAtUtc
        };

        return OperationResult<CategoryResponseDto>.Ok(response);
    }

    public async Task<OperationResult<CategoryResponseDto>> UpdateCategoryAsync(
        Guid id,
        UpdateCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateCategoryName(request.Name);

        if (validationError is not null)
        {
            return OperationResult<CategoryResponseDto>.Fail(validationError, 400);
        }

        var category = await _dbContext.Categories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (category is null)
        {
            return OperationResult<CategoryResponseDto>.Fail(
                "Категория не найдена.",
                404);
        }

        var normalizedName = request.Name.Trim();

        var nameExists = await _dbContext.Categories
            .AnyAsync(
                x => x.Id != id && x.Name == normalizedName,
                cancellationToken);

        if (nameExists)
        {
            return OperationResult<CategoryResponseDto>.Fail(
                "Категория с таким названием уже существует.",
                409);
        }

        category.Name = normalizedName;
        category.Description = NormalizeOptionalText(request.Description);
        category.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var response = new CategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive,
            CreatedAtUtc = category.CreatedAtUtc
        };

        return OperationResult<CategoryResponseDto>.Ok(response);
    }

    public async Task<OperationResult<bool>> DeleteCategoryAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var category = await _dbContext.Categories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (category is null)
        {
            return OperationResult<bool>.Fail(
                "Категория не найдена.",
                404);
        }

        var hasProducts = await _dbContext.Products
            .AnyAsync(x => x.CategoryId == id, cancellationToken);

        if (hasProducts)
        {
            return OperationResult<bool>.Fail(
                "Нельзя удалить категорию, к которой привязаны товары.",
                409);
        }

        _dbContext.Categories.Remove(category);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Ok(true);
    }

    private static string? ValidateCategoryName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Название категории обязательно.";
        }

        if (name.Trim().Length > 150)
        {
            return "Название категории не может быть длиннее 150 символов.";
        }

        return null;
    }

    private static string? NormalizeOptionalText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }
}