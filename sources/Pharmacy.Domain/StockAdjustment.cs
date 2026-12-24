namespace Pharmacy.Domain;

/// <summary>Запись об изменении фактического остатка партии.</summary>
public sealed class StockAdjustment
{
    private StockAdjustment() { }

    /// <summary>Записывает прежний и новый остаток, причину и сотрудника.</summary>
    public StockAdjustment(int batchId, int previousQuantity, int newQuantity, string reason,
        string employeeId, DateTimeOffset changedAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchId);
        ArgumentOutOfRangeException.ThrowIfNegative(previousQuantity);
        ArgumentOutOfRangeException.ThrowIfNegative(newQuantity);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeId);
        var trimmedReason = reason.Trim();
        if (trimmedReason.Length is < 5 or > 300 || previousQuantity == newQuantity)
        {
            throw new ArgumentException("Укажите причину от 5 до 300 символов и измените остаток.", nameof(reason));
        }

        this.BatchId = batchId;
        this.PreviousQuantity = previousQuantity;
        this.NewQuantity = newQuantity;
        this.Reason = trimmedReason;
        this.EmployeeId = employeeId;
        this.ChangedAtUtc = changedAtUtc.ToUniversalTime();
    }

    public int Id { get; private set; }
    public int BatchId { get; private set; }
    public int PreviousQuantity { get; private set; }
    public int NewQuantity { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string EmployeeId { get; private set; } = string.Empty;
    public DateTimeOffset ChangedAtUtc { get; private set; }
}
