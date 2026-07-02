using Microsoft.EntityFrameworkCore;
using ShopLite.Application.Common;
using ShopLite.Application.DTOs.Products;
using ShopLite.Application.Interfaces;
using ShopLite.Domain.Entities;
using ShopLite.Infrastructure.Data;

namespace ShopLite.Infrastructure.Services;

/// <summary>
/// Реализация сервиса товаров.
/// Работает с товарами через EF Core и PostgreSQL.
/// </summary>
public class ProductService : IProductService
{
    private readonly ShopLiteDbContext _dbContext;

    public ProductService(ShopLiteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<ProductResponseDto>> GetProductsAsync(
        ProductListQuery query,
        CancellationToken cancellationToken)
    {
        var page = query.Page <= 0 ? 1 : query.Page;
        var pageSize = query.PageSize <= 0 ? 20 : query.PageSize;

        if (pageSize > 100)
        {
            pageSize = 100;
        }

        var productsQuery = _dbContext.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .AsQueryable();

        if (query.CategoryId.HasValue)
        {
            productsQuery = productsQuery
                .Where(x => x.CategoryId == query.CategoryId.Value);
        }

        if (query.MinPrice.HasValue)
        {
            productsQuery = productsQuery
                .Where(x => x.Price >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            productsQuery = productsQuery
                .Where(x => x.Price <= query.MaxPrice.Value);
        }

        if (query.OnlyInStock == true)
        {
            productsQuery = productsQuery
                .Where(x => x.StockQuantity > 0);
        }

        if (query.IsActive.HasValue)
        {
            productsQuery = productsQuery
                .Where(x => x.IsActive == query.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();

            productsQuery = productsQuery
                .Where(x =>
                    x.Name.ToLower().Contains(search) ||
                    x.Article.ToLower().Contains(search));
        }

        productsQuery = ApplySorting(
            productsQuery,
            query.SortBy,
            query.SortDirection);

        var totalCount = await productsQuery.CountAsync(cancellationToken);

        var items = await productsQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ProductResponseDto
            {
                Id = x.Id,
                Name = x.Name,
                Article = x.Article,
                Description = x.Description,
                Price = x.Price,
                StockQuantity = x.StockQuantity,
                IsActive = x.IsActive,
                CreatedAtUtc = x.CreatedAtUtc,
                CategoryId = x.CategoryId,
                CategoryName = x.Category.Name
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductResponseDto>(
            items,
            page,
            pageSize,
            totalCount);
    }

    public async Task<ProductResponseDto?> GetProductByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => x.Id == id)
            .Select(x => new ProductResponseDto
            {
                Id = x.Id,
                Name = x.Name,
                Article = x.Article,
                Description = x.Description,
                Price = x.Price,
                StockQuantity = x.StockQuantity,
                IsActive = x.IsActive,
                CreatedAtUtc = x.CreatedAtUtc,
                CategoryId = x.CategoryId,
                CategoryName = x.Category.Name
            })
            .FirstOrDefaultAsync(cancellationToken);

        return product;
    }

    public async Task<OperationResult<ProductResponseDto>> CreateProductAsync(
        CreateProductRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateProduct(request.Name, request.Article, request.Price, request.StockQuantity);

        if (validationError is not null)
        {
            return OperationResult<ProductResponseDto>.Fail(validationError, 400);
        }

        var normalizedName = request.Name.Trim();
        var normalizedArticle = request.Article.Trim();

        var categoryExists = await _dbContext.Categories
            .AnyAsync(x => x.Id == request.CategoryId, cancellationToken);

        if (!categoryExists)
        {
            return OperationResult<ProductResponseDto>.Fail(
                "Категория товара не найдена.",
                400);
        }

        var articleExists = await _dbContext.Products
            .AnyAsync(x => x.Article == normalizedArticle, cancellationToken);

        if (articleExists)
        {
            return OperationResult<ProductResponseDto>.Fail(
                "Товар с таким артикулом уже существует.",
                409);
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = normalizedName,
            Article = normalizedArticle,
            Description = NormalizeOptionalText(request.Description),
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            CategoryId = request.CategoryId
        };

        _dbContext.Products.Add(product);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var response = await GetProductByIdAsync(product.Id, cancellationToken);

        return OperationResult<ProductResponseDto>.Ok(response!);
    }

    public async Task<OperationResult<ProductResponseDto>> UpdateProductAsync(
        Guid id,
        UpdateProductRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateProduct(request.Name, request.Article, request.Price, request.StockQuantity);

        if (validationError is not null)
        {
            return OperationResult<ProductResponseDto>.Fail(validationError, 400);
        }

        var product = await _dbContext.Products
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (product is null)
        {
            return OperationResult<ProductResponseDto>.Fail(
                "Товар не найден.",
                404);
        }

        var normalizedName = request.Name.Trim();
        var normalizedArticle = request.Article.Trim();

        var categoryExists = await _dbContext.Categories
            .AnyAsync(x => x.Id == request.CategoryId, cancellationToken);

        if (!categoryExists)
        {
            return OperationResult<ProductResponseDto>.Fail(
                "Категория товара не найдена.",
                400);
        }

        var articleExists = await _dbContext.Products
            .AnyAsync(
                x => x.Id != id && x.Article == normalizedArticle,
                cancellationToken);

        if (articleExists)
        {
            return OperationResult<ProductResponseDto>.Fail(
                "Товар с таким артикулом уже существует.",
                409);
        }

        product.Name = normalizedName;
        product.Article = normalizedArticle;
        product.Description = NormalizeOptionalText(request.Description);
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.CategoryId = request.CategoryId;
        product.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var response = await GetProductByIdAsync(product.Id, cancellationToken);

        return OperationResult<ProductResponseDto>.Ok(response!);
    }

    public async Task<OperationResult<bool>> DeleteProductAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var product = await _dbContext.Products
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (product is null)
        {
            return OperationResult<bool>.Fail(
                "Товар не найден.",
                404);
        }

        var hasOrderItems = await _dbContext.OrderItems
            .AnyAsync(x => x.ProductId == id, cancellationToken);

        if (hasOrderItems)
        {
            return OperationResult<bool>.Fail(
                "Нельзя удалить товар, который уже используется в заказах.",
                409);
        }

        _dbContext.Products.Remove(product);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Ok(true);
    }

    private static IQueryable<Product> ApplySorting(
        IQueryable<Product> query,
        string? sortBy,
        string? sortDirection)
    {
        var isDescending = string.Equals(
            sortDirection,
            "desc",
            StringComparison.OrdinalIgnoreCase);

        return sortBy?.ToLower() switch
        {
            "price" => isDescending
                ? query.OrderByDescending(x => x.Price)
                : query.OrderBy(x => x.Price),

            "stock" => isDescending
                ? query.OrderByDescending(x => x.StockQuantity)
                : query.OrderBy(x => x.StockQuantity),

            "created" => isDescending
                ? query.OrderByDescending(x => x.CreatedAtUtc)
                : query.OrderBy(x => x.CreatedAtUtc),

            "article" => isDescending
                ? query.OrderByDescending(x => x.Article)
                : query.OrderBy(x => x.Article),

            _ => isDescending
                ? query.OrderByDescending(x => x.Name)
                : query.OrderBy(x => x.Name)
        };
    }

    private static string? ValidateProduct(
        string? name,
        string? article,
        decimal price,
        int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Название товара обязательно.";
        }

        if (name.Trim().Length > 200)
        {
            return "Название товара не может быть длиннее 200 символов.";
        }

        if (string.IsNullOrWhiteSpace(article))
        {
            return "Артикул товара обязателен.";
        }

        if (article.Trim().Length > 100)
        {
            return "Артикул товара не может быть длиннее 100 символов.";
        }

        if (price <= 0)
        {
            return "Цена товара должна быть больше нуля.";
        }

        if (stockQuantity < 0)
        {
            return "Остаток товара не может быть отрицательным.";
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