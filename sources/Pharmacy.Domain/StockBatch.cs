namespace Pharmacy.Domain;

/// <summary>Партия товара с учётом удержанных упаковок.</summary>
public sealed class StockBatch
{
    public const int ExpiryWarningDays = 30;

    private StockBatch() { }

    /// <summary>Создаёт партию с начальным остатком в упаковках.</summary>
    public StockBatch(int productId, string series, DateOnly expiresOn, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(productId);
        ArgumentException.ThrowIfNullOrWhiteSpace(series);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        this.ProductId = productId;
        this.Series = series.Trim();
        this.ExpiresOn = expiresOn;
        this.Quantity = quantity;
    }

    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public string Series { get; private set; } = string.Empty;
    public DateOnly ExpiresOn { get; private set; }
    public int Quantity { get; private set; }
    public int Reserved { get; private set; }
    public long Version { get; private set; }
    public int Available => this.Quantity - this.Reserved;

    /// <summary>Определяет состояние партии на указанную дату.</summary>
    public BatchExpiryStatus GetExpiryStatus(DateOnly today)
    {
        if (this.Quantity == 0)
        {
            return BatchExpiryStatus.Empty;
        }

        if (this.ExpiresOn < today)
        {
            return BatchExpiryStatus.Expired;
        }

        return this.ExpiresOn.DayNumber - today.DayNumber <= ExpiryWarningDays
            ? BatchExpiryStatus.ExpiringSoon : BatchExpiryStatus.Current;
    }

    /// <summary>Устанавливает фактический остаток, сохраняя удержанные упаковки.</summary>
    public void AdjustQuantity(int quantity)
    {
        if (quantity < this.Reserved)
        {
            throw new InvalidOperationException("Остаток не может быть меньше количества упаковок в бронях.");
        }

        if (quantity == this.Quantity)
        {
            throw new InvalidOperationException("Укажите остаток, который отличается от текущего.");
        }

        this.Quantity = quantity;
        this.Version++;
    }

    /// <summary>Удерживает упаковки до отмены или выдачи брони.</summary>
    public void Reserve(int quantity, DateOnly today)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (this.ExpiresOn < today || quantity > this.Available)
        {
            throw new InvalidOperationException("Недостаточно годных упаковок.");
        }

        this.Reserved += quantity;
        this.Version++;
    }

    /// <summary>Освобождает ранее удержанные упаковки.</summary>
    public void Release(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (quantity > this.Reserved)
        {
            throw new InvalidOperationException("Количество превышает удержанный остаток.");
        }

        this.Reserved -= quantity;
        this.Version++;
    }

    /// <summary>Списывает удержанные упаковки с действующим сроком годности.</summary>
    public void Dispense(int quantity, DateOnly today)
    {
        if (this.ExpiresOn < today)
        {
            throw new InvalidOperationException("Срок годности партии истёк.");
        }

        this.Release(quantity);
        this.Quantity -= quantity;
    }
}
