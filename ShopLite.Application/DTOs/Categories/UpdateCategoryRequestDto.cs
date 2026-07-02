namespace ShopLite.Application.DTOs.Categories;

/// <summary>
/// DTO для обновления категории.
/// </summary>
public class UpdateCategoryRequestDto
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; }
}