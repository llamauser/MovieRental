using Microsoft.AspNetCore.Identity;
using MovieRental.Models;

namespace MovieRental.Data;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}

// Crée au démarrage les rôles et le compte administrateur s'ils manquent
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { Roles.Admin, Roles.Customer })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        // Jamais dans le code ni dans appsettings.json : User Secrets ou variable d'environnement Admin__Password
        var email = config["Admin:Email"];
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Admin:Password absent : compte administrateur non créé.");
            return;
        }

        var admin = await users.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, City = "Tunis", EmailConfirmed = true };
            var result = await users.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("Compte administrateur refusé : {Errors}", string.Join(" ", result.Errors.Select(e => e.Description)));
                return;
            }
        }
        if (!await users.IsInRoleAsync(admin, Roles.Admin))
            await users.AddToRoleAsync(admin, Roles.Admin);
    }
}
