using Microsoft.EntityFrameworkCore;
using Pharmacy.Infrastructure;
using Pharmacy.Web.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ReservationService>();
var connection = builder.Configuration.GetConnectionString("Pharmacy");
builder.Services.AddDbContext<PharmacyDbContext>(options =>
{
    if (string.IsNullOrWhiteSpace(connection))
    {
        options.UseSqlite(builder.Configuration.GetConnectionString("Local") ?? "Data Source=pharmacy.db");
    }
    else
    {
        options.UseNpgsql(connection);
    }
});

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DemoData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());
}
else
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program { }
