using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MovieRental.Data;
using MovieRental.Services;
using Xunit.Abstractions;

namespace MovieRental.Tests;

// Partie III du TP4 : chaque ligne du scénario produit une trace
public class ScenarioTests
{
    private readonly ITestOutputHelper _out;
    public ScenarioTests(ITestOutputHelper output) => _out = output;

    private void Trace(string step, HttpResponseMessage r) =>
        _out.WriteLine($"TRACE {step} | {r.RequestMessage!.Method} {r.RequestMessage.RequestUri!.PathAndQuery} | " +
                       $"{(int)r.StatusCode} {r.StatusCode} {r.Headers.Location?.PathAndQuery()}");

    private static Task<HttpResponseMessage> Register(HttpClient c, string email, string city) =>
        c.PostFormAsync("/Identity/Account/Register", "/Identity/Account/Register", new()
        {
            ["Input.Email"] = email, ["Input.City"] = city,
            ["Input.Password"] = AppFactory.UserPassword, ["Input.ConfirmPassword"] = AppFactory.UserPassword
        });

    private static async Task<HttpClient> Admin(AppFactory app)
    {
        var admin = app.CreateBrowser();
        var login = await admin.PostFormAsync("/Identity/Account/Login", "/Identity/Account/Login",
            new() { ["Input.Email"] = AppFactory.AdminEmail, ["Input.Password"] = AppFactory.AdminPassword });
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return admin;
    }

    [Fact]
    public async Task Part_III_scenario()
    {
        using var app = new AppFactory();
        var anonymous = app.CreateBrowser();

        var r = await anonymous.GetAsync("/Movie");
        Trace("1", r);
        var html = WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
        Assert.Contains("Inception", html);
        Assert.DoesNotContain("Mes locations", html);

        r = await anonymous.GetAsync("/Rental/MesLocations");
        Trace("2", r);
        Assert.Contains("/Identity/Account/Login", r.Headers.Location!.ToString());

        var client = app.CreateBrowser();
        r = await Register(client, "client1@test.local", "Sousse");
        Trace("3", r);
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        using (var scope = app.Services.CreateScope())
        {
            var user = await scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>().Users.SingleAsync(u => u.Email == "client1@test.local");
            var customer = await scope.ServiceProvider.GetRequiredService<RentalDbContext>().Customers.SingleAsync(c => c.Id == user.CustomerId);
            _out.WriteLine($"TRACE 3 | utilisateur ville={user.City} CustomerId={user.CustomerId} | client {customer.Id} '{customer.Name}'");
        }

        r = await client.PostFormAsync("/Movie/Details/1", "/Rental/Louer/1", new());
        Trace("4", r);
        Assert.Contains("MesLocations", r.Headers.Location!.ToString());
        Assert.Contains("Inception", await client.TextAsync("/Rental/MesLocations"));
        Assert.Contains("Disponible</dt><dd class=\"col-sm-9\">Non", await client.TextAsync("/Movie/Details/1"));

        // le film 1 n'est plus disponible : on prend le jeton sur une autre fiche
        r = await client.PostFormAsync("/Movie/Details/2", "/Rental/Louer/1", new());
        Trace("5", r);
        var after = await client.TextAsync(r.Headers.Location!.ToString());
        Assert.Contains("Ce film est déjà loué.", after);
        _out.WriteLine("TRACE 5 | message affiché : Ce film est déjà loué.");

        r = await client.GetAsync("/Genre/Create");
        Trace("6", r);
        Assert.Contains("AccessDenied", r.Headers.Location!.ToString());

        var admin = await Admin(app);
        r = await admin.PostFormAsync("/Genre/Create", "/Genre/Create", new() { ["Name"] = "Horreur" });
        Trace("7", r);
        Assert.Contains("Horreur", await admin.TextAsync("/Genre"));

        r = await admin.GetAsync("/UserManagement");
        Trace("8", r);
        var users = WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
        Assert.Contains("client1@test.local", users);
        Assert.Contains("Sousse", users);

        // Q9 : anonyme puis connecté sans le rôle sur la même action
        Trace("Q9 anonyme", await anonymous.GetAsync("/Genre/Create"));
        Trace("Q9 client", await client.GetAsync("/Genre/Create"));

        // pages d'administration, recherche et statistiques
        var stats = await admin.TextAsync("/Stats");
        Assert.Contains("Horreur : 0", stats);
        Assert.Contains("Inception : 1", stats);
        Assert.Contains("Moyenne de locations par client", stats);
        Assert.Contains("Interstellar", await admin.TextAsync("/Movie/Search?keyword=INTER"));
        Assert.Contains("Amal", await admin.TextAsync("/Customer?method=include"));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Customer?method=select")).StatusCode);
        await admin.PostFormAsync("/Genre", "/Genre/Delete/3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c", new());
        Assert.Contains("Suppression refusée", await admin.TextAsync("/Genre"));

        var review = await client.PostFormAsync("/Movie/Details/2", "/Movie/AddReview/2",
            new() { ["NewReview.Rating"] = "4", ["NewReview.Comment"] = "Très bon" });
        Assert.Equal(HttpStatusCode.Redirect, review.StatusCode);
        Assert.Contains("Très bon", await client.TextAsync("/Movie/Details/2"));
    }

    [Fact]
    public async Task Q11_a_client_cannot_read_another_clients_rental()
    {
        using var app = new AppFactory();
        var first = app.CreateBrowser();
        var second = app.CreateBrowser();
        await Register(first, "a@test.local", "Tunis");
        await Register(second, "b@test.local", "Sfax");
        await first.PostFormAsync("/Movie/Details/1", "/Rental/Louer/1", new());
        var id = Regex.Match(await first.TextAsync("/Rental/MesLocations"), @"/Rental/Details/(\d+)").Groups[1].Value;

        var own = await first.GetAsync("/Rental/Details/" + id);
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        var other = await second.GetAsync("/Rental/Details/" + id);
        Trace("Q11 autre client", other);
        Assert.Equal(HttpStatusCode.NotFound, other.StatusCode);
    }

    [Fact]
    public async Task Q10_only_one_of_two_simultaneous_rentals_is_accepted()
    {
        using var app = new AppFactory();
        _ = app.CreateBrowser();
        using var one = app.Services.CreateScope();
        using var two = app.Services.CreateScope();
        var db1 = one.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var db2 = two.ServiceProvider.GetRequiredService<CatalogDbContext>();

        // les deux requêtes lisent le film avant que l'une des deux n'écrive
        var first = await db1.Movies.FindAsync(1);
        var second = await db2.Movies.FindAsync(1);
        Assert.True(first!.IsAvailable && second!.IsAvailable);

        var won = await one.ServiceProvider.GetRequiredService<IRentalService>().RentAsync(1, 1);
        var lost = await two.ServiceProvider.GetRequiredService<IRentalService>().RentAsync(1, 2);
        _out.WriteLine($"TRACE Q10 | client 1 : {won.Success} | client 2 : {lost.Success} '{lost.Error}'");
        Assert.True(won.Success);
        Assert.False(lost.Success);
        Assert.Equal("Ce film vient d'être loué par un autre client.", lost.Error);
    }

    [Fact]
    public async Task Compensation_frees_the_movie_when_the_rental_cannot_be_saved()
    {
        using var app = new AppFactory();
        _ = app.CreateBrowser();
        using (var scope = app.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<RentalDbContext>().Database.ExecuteSqlRawAsync("DROP TABLE Rentals");

        using (var scope = app.Services.CreateScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<IRentalService>().RentAsync(1, 1);
            Assert.False(result.Success);
        }
        using (var scope = app.Services.CreateScope())
            Assert.True((await scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Movies.FindAsync(1))!.IsAvailable);
    }

    [Fact]
    public async Task Q8_registration_survives_and_customer_is_created_at_first_rental()
    {
        using var app = new AppFactory();
        var client = app.CreateBrowser();
        async Task Sql(string sql)
        {
            using var scope = app.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<RentalDbContext>().Database.ExecuteSqlRawAsync(sql);
        }
        async Task<int?> CustomerId()
        {
            using var scope = app.Services.CreateScope();
            return (await scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>().Users
                .SingleAsync(u => u.Email == "c@test.local")).CustomerId;
        }

        await Sql("ALTER TABLE Customers RENAME TO CustomersOff");   // panne de la seconde base
        var r = await Register(client, "c@test.local", "Bizerte");
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Null(await CustomerId());

        await Sql("ALTER TABLE CustomersOff RENAME TO Customers");
        await client.PostFormAsync("/Movie/Details/2", "/Rental/Louer/2", new());
        Assert.NotNull(await CustomerId());
        Assert.Contains("Gladiator", await client.TextAsync("/Rental/MesLocations"));
        _out.WriteLine("TRACE Q8 | inscription réussie sans client, client créé à la première location");
    }
}

internal static class UriExtensions
{
    public static string PathAndQuery(this Uri uri) => uri.IsAbsoluteUri ? uri.PathAndQuery : uri.ToString();
}
