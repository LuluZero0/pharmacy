namespace Pharmacy.Web.Services;

using Pharmacy.Domain;

/// <summary>Разрешённые локальные фотографии каталога.</summary>
public static class ProductPhotos
{
    public const string Uploaded = "uploaded";

    public static IReadOnlyDictionary<string, string> Options { get; } = new Dictionary<string, string>
    {
        ["paracetamol"] = "Таблетки парацетамола",
        ["thermometer"] = "Электронный термометр",
        ["vitamin-c"] = "Витамин C",
        ["bandage"] = "Медицинские бинты",
        ["plaster"] = "Лейкопластыри",
        ["blood-pressure"] = "Тонометр",
        ["hand-cream"] = "Крем для рук",
        ["vitamin-d"] = "Витамин D",
        ["ibuprofen"] = "Таблетки ибупрофена",
        ["wipes"] = "Медицинские салфетки",
        ["hand-gel"] = "Средство для обработки рук",
        ["oximeter"] = "Пульсоксиметр",
        ["nurofen"] = "Капсулы на светлом фоне"
    };

    private static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>(
        StringComparer.OrdinalIgnoreCase)
    {
        ["Парацетамол"] = "paracetamol",
        ["Термометр электронный"] = "thermometer",
        ["Витамин C"] = "vitamin-c",
        ["Бинт стерильный"] = "bandage",
        ["Пластырь набор"] = "plaster",
        ["Тонометр автоматический"] = "blood-pressure",
        ["Крем для рук"] = "hand-cream",
        ["Витамин D"] = "vitamin-d",
        ["Ибупрофен"] = "ibuprofen",
        ["Салфетки стерильные"] = "wipes",
        ["Гель для рук"] = "hand-gel",
        ["Пульсоксиметр"] = "oximeter",
        ["Нурофен"] = "nurofen"
    };

    /// <summary>Возвращает только ключ из списка локальных фотографий.</summary>
    public static string? Resolve(Product product)
    {
        if (product.PhotoKey is { } key && Options.ContainsKey(key))
        {
            return key;
        }

        return Names.GetValueOrDefault(product.Name);
    }
}
