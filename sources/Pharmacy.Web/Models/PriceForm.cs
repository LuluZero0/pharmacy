namespace Pharmacy.Web.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Новая цена упаковки в рублях.</summary>
public sealed class PriceForm
{
    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Цена в рублях")]
    public decimal Price { get; set; }
}
