namespace Pharmacy.Web.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Ограничения цены и доступного количества в каталоге.</summary>
public sealed class CatalogFilters : IValidatableObject
{
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Минимальная цена должна быть от 0 до 1 000 000 ₽.")]
    public decimal? MinPrice { get; set; }

    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Максимальная цена должна быть от 0 до 1 000 000 ₽.")]
    public decimal? MaxPrice { get; set; }

    [Range(1, 1000000, ErrorMessage = "Количество должно быть от 1 до 1 000 000.")]
    public int? MinAvailable { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.MinPrice.HasValue && this.MaxPrice.HasValue && this.MinPrice > this.MaxPrice)
        {
            yield return new ValidationResult("Максимальная цена должна быть не меньше минимальной.", [nameof(this.MaxPrice)]);
        }
    }
}
