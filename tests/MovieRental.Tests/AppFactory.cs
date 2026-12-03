using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MovieRental.Data;

namespace MovieRental.Tests;

// L'application réelle, avec SQLite à la place de SQL Server (MongoDB doit tourner sur localhost)
public class AppFactory : WebApplicationFactory<Program>
{
    private readonly string _dir = Directory.CreateTempSubdirectory("movierental").FullName;

    // Comptes de test uniquement, sur des bases jetables
    public const string AdminEmail = "admin@test.local";
    public static readonly string AdminPassword = "Aa1" + Guid.NewGuid().ToString("N");
    public static readonly string UserPassword = "Aa1" + Guid.NewGuid().ToString("N");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("MongoDb:Database", "test_" + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Admin:Email", AdminEmail);
        builder.UseSetting("Admin:Password", AdminPassword);

        // Les bases sont créées avant le démarrage, pour que l'initialisation d'Identity les trouve
        Create<CatalogDbContext>(o => new CatalogDbContext(o), "catalog.db");
        Create<RentalDbContext>(o => new RentalDbContext(o), "rental.db");
        Create<AppIdentityDbContext>(o => new AppIdentityDbContext(o), "identity.db");

        builder.ConfigureTestServices(services =>
        {
            UseSqlite<CatalogDbContext>(services, "catalog.db");
            UseSqlite<RentalDbContext>(services, "rental.db");
            UseSqlite<AppIdentityDbContext>(services, "identity.db");
        });
    }

    private string Source(string file) => $"Data Source={Path.Combine(_dir, file)}";

    private void Create<TContext>(Func<DbContextOptions<TContext>, TContext> make, string file) where TContext : DbContext
    {
        using var db = make(new DbContextOptionsBuilder<TContext>().UseSqlite(Source(file)).Options);
        db.Database.EnsureCreated();
    }

    private void UseSqlite<TContext>(IServiceCollection services, string file) where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        services.AddDbContext<TContext>(o => o.UseSqlite(Source(file)));
    }

    public HttpClient CreateBrowser() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
}

public static class Http
{
    // Lit le jeton anti-falsification d'une page puis poste le formulaire
    public static async Task<HttpResponseMessage> PostFormAsync(this HttpClient client, string formPage, string action,
        Dictionary<string, string> fields)
    {
        var html = await client.GetStringAsync(formPage);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        fields["__RequestVerificationToken"] = token;
        return await client.PostAsync(action, new FormUrlEncodedContent(fields));
    }

    public static async Task<string> TextAsync(this HttpClient client, string url) =>
        WebUtility.HtmlDecode(await client.GetStringAsync(url));
}
