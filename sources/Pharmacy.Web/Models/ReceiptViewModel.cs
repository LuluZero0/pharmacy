namespace Pharmacy.Web.Models;

/// <summary>Номер брони и код, показанный после её создания.</summary>
public sealed record ReceiptViewModel(int Number, string? TrackingCode);
