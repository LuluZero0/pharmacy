namespace Pharmacy.Web.Tests;

using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;

/// <summary>Проверяет HTTP-сценарий от брони до выдачи.</summary>
[TestFixture]
public sealed class AcceptanceTests
{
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
