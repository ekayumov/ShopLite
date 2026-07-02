using Microsoft.AspNetCore.Mvc;
using ShopLite.Application.DTOs.Categories;
using ShopLite.Application.Interfaces;

namespace ShopLite.Controllers;

/// <summary>
/// REST API для работы с категориями.
/// </summary>
[ApiController]
[Route("api/categories")]
public class CategoriesController : ApiControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryResponseDto>>> GetCategories(
        CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);

        return Ok(categories);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryResponseDto>> GetCategoryById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var category = await _categoryService.GetCategoryByIdAsync(
            id,
            cancellationToken);

        if (category is null)
        {
            return NotFound(new
            {
                message = "Категория не найдена."
            });
        }

        return Ok(category);
    }

    [HttpPost]
    public async Task<ActionResult<CategoryResponseDto>> CreateCategory(
        [FromBody] CreateCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _categoryService.CreateCategoryAsync(
            request,
            cancellationToken);

        if (!result.Success)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        return CreatedAtAction(
            nameof(GetCategoryById),
            new { id = result.Value!.Id },
            result.Value);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CategoryResponseDto>> UpdateCategory(
        Guid id,
        [FromBody] UpdateCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _categoryService.UpdateCategoryAsync(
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
    public async Task<IActionResult> DeleteCategory(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _categoryService.DeleteCategoryAsync(
            id,
            cancellationToken);

        if (!result.Success)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        return NoContent();
    }
}