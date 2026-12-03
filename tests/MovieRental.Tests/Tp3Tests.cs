using System.Net;
using Xunit.Abstractions;

namespace MovieRental.Tests;

public class Tp3Tests
{
    private readonly ITestOutputHelper _out;
    public Tp3Tests(ITestOutputHelper output) => _out = output;

    [Fact]
    public async Task Customers_rent_and_reviews()
    {
        using var app = new AppFactory();
        app.CreateDatabases();
        var client = app.CreateBrowser();

        foreach (var method in new[] { "include", "select" })
        {
            var page = await client.TextAsync("/Customer?method=" + method);
            Assert.Contains("Amal Ben Salah", page);
            _out.WriteLine(method + ": " + page[page.IndexOf("<pre")..page.IndexOf("</pre>")]);
        }

        var bad = await client.PostFormAsync("/Customer/Create", "/Customer/Create",
            new() { ["Name"] = "", ["Email"] = "abc", ["MembershipTypeId"] = "1" });
        Assert.Contains("Adresse e-mail invalide", WebUtility.HtmlDecode(await bad.Content.ReadAsStringAsync()));

        var rent = await client.PostFormAsync("/Movie/Details/1", "/Movie/Rent/1", new() { ["customerId"] = "1" });
        Assert.Equal(HttpStatusCode.Redirect, rent.StatusCode);
        Assert.Contains("Disponible</dt><dd class=\"col-sm-9\">Non", await client.TextAsync("/Movie/Details/1"));

        var review = await client.PostFormAsync("/Movie/Details/2", "/Movie/AddReview/2",
            new() { ["NewReview.Rating"] = "4", ["NewReview.Comment"] = "Très bon", ["NewReview.Tags"] = "épique, rome" });
        Assert.Equal(HttpStatusCode.Redirect, review.StatusCode);
        var details = await client.TextAsync("/Movie/Details/2");
        Assert.Contains("Très bon", details);
        Assert.Matches("Note moyenne : 4[.,]0", details);

        var create = await client.PostFormAsync("/Movie/Create", "/Movie/Create",
            new() { ["Name"] = "Dune", ["GenreId"] = "3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c" });
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
        var index = await client.TextAsync("/Movie?sortOrder=genre&pageSize=50");
        Assert.Contains("Dune", index);
        Assert.Contains("Science-fiction", index);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Genre")).StatusCode);
    }
}
