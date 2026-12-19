namespace Pharmacy.Domain;

/// <summary>Товар аптечного ассортимента с ценой за упаковку.</summary>
public sealed class Product
{
    private Product() { }

    /// <summary>Создаёт товар с положительной ценой в копейках.</summary>
    public Product(string name, string category, string form, long priceKopecks, string description,
        string? photoKey = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(form);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(priceKopecks);
        if (photoKey?.Length > 40)
        {
            throw new ArgumentException("Ключ фотографии слишком длинный.", nameof(photoKey));
        }

        this.Name = name.Trim();
        this.Category = category.Trim();
        this.Form = form.Trim();
        this.PriceKopecks = priceKopecks;
        this.Description = description.Trim();
        this.PhotoKey = photoKey;
        this.IsActive = true;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public string Form { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string? PhotoKey { get; private set; }
    public long PriceKopecks { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Изменяет цену упаковки в копейках.</summary>
    public void ChangePrice(long priceKopecks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(priceKopecks);
        this.PriceKopecks = priceKopecks;
    }

    /// <summary>Изменяет ссылку на фотографию товара.</summary>
    public void ChangePhoto(string? photoKey)
    {
        if (photoKey?.Length > 40)
        {
            throw new ArgumentException("Ключ фотографии слишком длинный.", nameof(photoKey));
        }

        this.PhotoKey = photoKey;
    }
}
