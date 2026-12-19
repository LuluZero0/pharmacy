namespace Pharmacy.Web.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Поля нового товара и цены.</summary>
public sealed class ProductForm
{
    [Required, StringLength(160), Display(Name = "Название")]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(80), Display(Name = "Категория")]
    public string Category { get; set; } = string.Empty;

    [Required, StringLength(120), Display(Name = "Форма выпуска")]
    public string Form { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Цена в рублях")]
    public decimal Price { get; set; }

    [StringLength(1200), Display(Name = "Описание")]
    public string Description { get; set; } = string.Empty;

    [StringLength(40), Display(Name = "Фотография")]
    public string? PhotoKey { get; set; }

    [Display(Name = "Загрузить фотографию")]
    public IFormFile? Photo { get; set; }
}
