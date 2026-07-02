using Microsoft.AspNetCore.Mvc;
using ShopLite.Application.Common;
using ShopLite.Application.DTOs.Products;
using ShopLite.Application.Interfaces;

namespace ShopLite.Controllers;

/// <summary>
/// REST API для работы с товарами.
/// </summary>
[ApiController]
[Route("api/products")]
public class ProductsController : ApiControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductResponseDto>>> GetProducts(
        [FromQuery] ProductListQuery query,
        CancellationToken cancellationToken)
    {
        var products = await _productService.GetProductsAsync(
            query,
            cancellationToken);

        return Ok(products);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponseDto>> GetProductById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var product = await _productService.GetProductByIdAsync(
            id,
            cancellationToken);

        if (product is null)
        {
            return NotFound(new
            {
                message = "Товар не найден."
            });
        }

        return Ok(product);
    }

    [HttpPost]
    public async Task<ActionResult<ProductResponseDto>> CreateProduct(
        [FromBody] CreateProductRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.CreateProductAsync(
            request,
            cancellationToken);

        if (!result.Success)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        return CreatedAtAction(
            nameof(GetProductById),
            new { id = result.Value!.Id },
            result.Value);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProductResponseDto>> UpdateProduct(
        Guid id,
        [FromBody] UpdateProductRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.UpdateProductAsync(
            id,
            request,
            cancellationToken);

        if (!result.Success)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProduct(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _productService.DeleteProductAsync(
            id,
            cancellationToken);

        if (!result.Success)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        return NoContent();
    }
}