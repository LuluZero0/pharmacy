namespace Pharmacy.Web.Tests;

using System.Net;
using System.Text.RegularExpressions;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Pharmacy.Infrastructure;
using SkiaSharp;

/// <summary>Проверяет HTTP-сценарий от брони до выдачи.</summary>
[TestFixture]
public sealed class AcceptanceTests
{
    [Test]
    public async Task ProductPhotos_StaffUploadsReplacesAndRemoves_PublishesWebp()
    {
        using var factory = new TestFactory();
        factory.UseKestrel(0);
        factory.StartServer();
        var address = factory.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = new CookieContainer() })
        {
            BaseAddress = new Uri(address)
        };
        var anonymous = await client.GetAsync("/staff/products/1/photo");
        Assert.That(anonymous.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        var loginToken = await GetTokenAsync(client, "/staff/login");
        var login = await client.PostAsync("/staff/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = loginToken,
            ["Username"] = "test-staff",
            ["Password"] = "TestStaff!2026"
        }));
        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));

        var token = await GetTokenAsync(client, "/staff/products/1/photo");
        var png = CreatePng();
        Assert.That(png.Length, Is.GreaterThan(65536));
        using (var upload = PhotoContent(token, png, "photo.png"))
        {
            var response = await client.PostAsync("/staff/products/1/photo", upload);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        }

        var photo = await client.GetAsync("/products/1/photo");
        Assert.That(photo.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(photo.Content.Headers.ContentType?.MediaType, Is.EqualTo("image/webp"));
        var bytes = await photo.Content.ReadAsByteArrayAsync();
        Assert.That(System.Text.Encoding.ASCII.GetString(bytes, 8, 4), Is.EqualTo("WEBP"));

        using (var missingToken = new MultipartFormDataContent())
        {
            missingToken.Add(new ByteArrayContent(png), "Photo", "photo.png");
            var response = await client.PostAsync("/staff/products/1/photo", missingToken);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        using (var invalid = PhotoContent(token, "not an image"u8.ToArray(), "fake.jpg"))
        {
            var response = await client.PostAsync("/staff/products/1/photo", invalid);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        Assert.That(await (await client.GetAsync("/products/1/photo")).Content.ReadAsByteArrayAsync(), Is.EqualTo(bytes));

        using (var replacement = PhotoContent(token, png, "replacement.png"))
        {
            var response = await client.PostAsync("/staff/products/1/photo", replacement);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        }

        var remove = await client.PostAsync("/staff/products/1/photo/remove", TokenContent(token));
        Assert.That(remove.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That((await client.GetAsync("/products/1/photo")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        var newToken = await GetTokenAsync(client, "/staff/products/new");
        using var create = PhotoContent(newToken, png, "new.png");
        create.Add(new StringContent("Тестовый товар с фото"), "Name");
        create.Add(new StringContent("Лекарства"), "Category");
        create.Add(new StringContent("Таблетки"), "Form");
        create.Add(new StringContent("123"), "Price");
        create.Add(new StringContent("Описание"), "Description");
        Assert.That((await client.PostAsync("/staff/products/new", create)).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
        var id = await db.Products.Where(product => product.Name == "Тестовый товар с фото").Select(product => product.Id).SingleAsync();
        Assert.That((await client.GetAsync($"/products/{id}/photo")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task BrowserFlow_ReservationConfirmedAndDispensed_WritesJournal()
    {
        using var factory = new TestFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var catalog = await client.GetAsync("/");
        Assert.That(catalog.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(WebUtility.HtmlDecode(await catalog.Content.ReadAsStringAsync()), Does.Contain("Каталог товаров"));
        var protectedPage = await client.GetAsync("/staff");
        Assert.That(protectedPage.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(protectedPage.Headers.Location?.ToString(), Does.Contain("/staff/login"));

        var reserveToken = await GetTokenAsync(client, "/products/1");
        var reserve = await client.PostAsync("/products/1/reserve", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = reserveToken,
            ["Name"] = "Тестовый посетитель",
            ["Phone"] = "+79990000000",
            ["Quantity"] = "2",
            ["Consent"] = "true"
        }));
        Assert.That(reserve.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(reserve.Headers.Location?.ToString(), Does.Contain("/receipt/"));

        var loginToken = await GetTokenAsync(client, "/staff/login");
        var login = await client.PostAsync("/staff/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = loginToken,
            ["Username"] = "test-staff",
            ["Password"] = "TestStaff!2026"
        }));
        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        var staff = await client.GetAsync("/staff");
        Assert.That(staff.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var staffHtml = await staff.Content.ReadAsStringAsync();
        var actionToken = ExtractToken(staffHtml);
        var confirm = await client.PostAsync("/staff/reservations/1/confirm", TokenContent(actionToken));
        Assert.That(confirm.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        var complete = await client.PostAsync("/staff/reservations/1/complete", TokenContent(actionToken));
        Assert.That(complete.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        var journal = await client.GetAsync("/staff/dispenses");
        Assert.That(journal.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await journal.Content.ReadAsStringAsync(), Does.Contain("178,00"));
        var noToken = await client.PostAsync("/staff/reservations/1/complete", new FormUrlEncodedContent([]));
        Assert.That(noToken.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private static async Task<string> GetTokenAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        return ExtractToken(await response.Content.ReadAsStringAsync());
    }

    private static string ExtractToken(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.That(match.Success, Is.True, "Antiforgery token is required");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static FormUrlEncodedContent TokenContent(string token) =>
        new(new Dictionary<string, string> { ["__RequestVerificationToken"] = token });

    private static MultipartFormDataContent PhotoContent(string token, byte[] bytes, string filename)
    {
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(token), "__RequestVerificationToken");
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(file, "Photo", filename);
        return content;
    }

    private static byte[] CreatePng()
    {
        using var bitmap = new SKBitmap(180, 180);
        var random = new Random(42);
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                bitmap.SetPixel(x, y, new SKColor((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256)));
            }
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private sealed class TestFactory : WebApplicationFactory<Program>
    {
        private readonly string database = Path.Combine(Path.GetTempPath(), $"pharmacy-test-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Local"] = $"Data Source={this.database};Pooling=False",
                    ["ConnectionStrings:Pharmacy"] = "",
                    ["Staff:Username"] = "test-staff",
                    ["Staff:Password"] = "TestStaff!2026"
                }));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && File.Exists(this.database))
            {
                File.Delete(this.database);
            }
        }
    }
}
