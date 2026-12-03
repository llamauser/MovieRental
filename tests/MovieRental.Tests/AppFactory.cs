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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("MongoDb:Database", "test_" + Guid.NewGuid().ToString("N"));
        builder.ConfigureTestServices(services =>
        {
            UseSqlite<ApplicationDbContext>(services, "catalog.db");
            UseSqlite<RentalDbContext>(services, "rental.db");
        });
    }

    private void UseSqlite<TContext>(IServiceCollection services, string file) where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        services.AddDbContext<TContext>(o => o.UseSqlite($"Data Source={Path.Combine(_dir, file)}"));
    }

    public void CreateDatabases()
    {
        using var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();
        scope.ServiceProvider.GetRequiredService<RentalDbContext>().Database.EnsureCreated();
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
