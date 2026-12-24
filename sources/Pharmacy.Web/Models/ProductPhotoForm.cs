namespace Pharmacy.Web.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Фотография для существующего товара.</summary>
public sealed class ProductPhotoForm
{
    [Required, Display(Name = "Фотография")]
    public IFormFile? Photo { get; set; }
}
