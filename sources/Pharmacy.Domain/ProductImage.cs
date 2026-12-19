namespace Pharmacy.Domain;

/// <summary>Загруженное изображение товара в формате WebP.</summary>
public sealed class ProductImage
{
    private ProductImage() { }

    /// <summary>Связывает подготовленное изображение с товаром.</summary>
    public ProductImage(Product product, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentOutOfRangeException.ThrowIfZero(data.Length);
        this.Product = product;
        this.Data = data;
    }

    public int ProductId { get; private set; }
    public Product Product { get; private set; } = null!;
    public byte[] Data { get; private set; } = [];

    /// <summary>Заменяет изображение подготовленными данными.</summary>
    public void Replace(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentOutOfRangeException.ThrowIfZero(data.Length);
        this.Data = data;
    }
}
