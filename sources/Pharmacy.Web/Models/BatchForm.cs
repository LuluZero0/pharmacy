namespace Pharmacy.Web.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Данные новой партии.</summary>
public sealed class BatchForm
{
    [Range(1, int.MaxValue), Display(Name = "Товар")]
    public int ProductId { get; set; }

    [Required, StringLength(80), Display(Name = "Номер серии")]
    public string Series { get; set; } = string.Empty;

    [Required, Display(Name = "Годен до")]
    public DateOnly ExpiresOn { get; set; }

    [Range(1, 100000), Display(Name = "Количество упаковок")]
    public int Quantity { get; set; }
}
