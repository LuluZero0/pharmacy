namespace Pharmacy.Domain;

/// <summary>Товар аптечного ассортимента с ценой за упаковку.</summary>
public sealed class Product
{
    private Product() { }

    /// <summary>Создаёт товар с положительной ценой в копейках.</summary>
    public Product(string name, string category, string form, long priceKopecks, string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(form);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(priceKopecks);
        this.Name = name.Trim();
        this.Category = category.Trim();
        this.Form = form.Trim();
        this.PriceKopecks = priceKopecks;
        this.Description = description.Trim();
        this.IsActive = true;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public string Form { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public long PriceKopecks { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Изменяет цену упаковки в копейках.</summary>
    public void ChangePrice(long priceKopecks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(priceKopecks);
        this.PriceKopecks = priceKopecks;
    }
}
