namespace ShopLite.Application.DTOs.Categories;

/// <summary>
/// DTO для создания категории.
/// </summary>
public class CreateCategoryRequestDto
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}