namespace Pharmacy.Web.Services;

using Microsoft.AspNetCore.Identity;

/// <summary>Создаёт локальную учётную запись сотрудника при заданных параметрах.</summary>
public static class StaffAccountSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var username = configuration["Staff:Username"];
        var password = configuration["Staff:Password"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Для создания сотрудника задайте Staff:Username и Staff:Password.");
        }

        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync("Staff"))
        {
            EnsureSuccess(await roles.CreateAsync(new IdentityRole("Staff")));
        }

        var user = await users.FindByNameAsync(username);
        if (user is null)
        {
            user = new IdentityUser { UserName = username };
            EnsureSuccess(await users.CreateAsync(user, password));
        }

        if (!await users.IsInRoleAsync(user, "Staff"))
        {
            EnsureSuccess(await users.AddToRoleAsync(user, "Staff"));
        }
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Description)));
        }
    }
}
