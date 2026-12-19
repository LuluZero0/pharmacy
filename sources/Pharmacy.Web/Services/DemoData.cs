namespace Pharmacy.Web.Services;

using Microsoft.EntityFrameworkCore;
using Pharmacy.Domain;
using Pharmacy.Infrastructure;

/// <summary>Добавляет вымышленные товары и партии для локального показа.</summary>
public static class DemoData
{
    public static async Task SeedAsync(PharmacyDbContext db, TimeProvider clock)
    {
        if (await db.Products.AnyAsync())
        {
            return;
        }

        var rows = new (string Name, string Category, string Form, long Price, string Description)[]
        {
            ("Парацетамол", "Лекарства", "Таблетки, 500 мг, 20 шт.", 8900, "Демонстрационная карточка препарата. Перед применением ознакомьтесь с инструкцией."),
            ("Термометр электронный", "Медтехника", "Цифровой, 1 шт.", 34900, "Электронный термометр с дисплеем и футляром."),
            ("Витамин C", "Витамины", "Таблетки, 30 шт.", 21900, "Демонстрационная упаковка витаминов. Сведения о применении указаны в инструкции."),
            ("Бинт стерильный", "Перевязочные", "7 м × 14 см, 1 шт.", 7900, "Стерильный медицинский бинт в индивидуальной упаковке."),
            ("Пластырь набор", "Перевязочные", "Набор, 10 шт.", 12900, "Набор самоклеящихся медицинских пластырей разных размеров."),
            ("Тонометр автоматический", "Медтехника", "Плечевой, 1 шт.", 249900, "Автоматический прибор с манжетой и дисплеем."),
            ("Крем для рук", "Уход", "Туба, 75 мл", 18900, "Крем для повседневного ухода за кожей рук."),
            ("Витамин D", "Витамины", "Капли, 10 мл", 32900, "Демонстрационная упаковка витаминов. Сведения о применении указаны в инструкции."),
            ("Ибупрофен", "Лекарства", "Таблетки, 200 мг, 20 шт.", 16900, "Демонстрационная карточка препарата. Перед применением ознакомьтесь с инструкцией."),
            ("Салфетки стерильные", "Перевязочные", "10 × 10 см, 10 шт.", 14900, "Медицинские салфетки в индивидуальной упаковке."),
            ("Гель для рук", "Уход", "Флакон, 250 мл", 15900, "Гель для повседневного ухода за руками."),
            ("Пульсоксиметр", "Медтехника", "Пальцевой, 1 шт.", 119900, "Портативный прибор с цифровым дисплеем.")
        };

        var products = rows.Select(row => new Product(row.Name, row.Category, row.Form, row.Price, row.Description)).ToArray();
        db.Products.AddRange(products);
        await db.SaveChangesAsync();
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        foreach (var product in products)
        {
            db.Batches.Add(new StockBatch(product.Id, "DEMO-A", today.AddMonths(8), 18));
            db.Batches.Add(new StockBatch(product.Id, "DEMO-B", today.AddMonths(16), 24));
        }

        await db.SaveChangesAsync();
    }
}
