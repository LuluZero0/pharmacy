using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Pharmacy.Infrastructure;
using Pharmacy.Web.Services;
using System.Globalization;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddAuthorization();
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
    .AddEntityFrameworkStores<PharmacyDbContext>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/staff/login";
    options.Cookie.Name = "Pharmacy.Staff";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(4);
});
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
    await StaffAccountSeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
}
else
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program { }
