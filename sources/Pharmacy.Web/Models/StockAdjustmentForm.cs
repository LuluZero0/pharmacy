namespace Pharmacy.Web.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Данные для корректировки остатка партии.</summary>
public sealed class StockAdjustmentForm
{
    [Required, Range(0, 100000), Display(Name = "Фактический остаток")]
    public int? Quantity { get; set; }

    [Required, StringLength(300, MinimumLength = 5), Display(Name = "Причина")]
    public string Reason { get; set; } = string.Empty;

    [Required]
    public long? Version { get; set; }
}
