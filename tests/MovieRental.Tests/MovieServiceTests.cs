using Microsoft.Extensions.DependencyInjection;
using MovieRental.Services;

namespace MovieRental.Tests;

// Les requêtes qui n'ont pas de page dédiée : on vérifie qu'EF Core les traduit et qu'elles filtrent
public class MovieServiceTests
{
    [Fact]
    public async Task Linq_queries_1_to_5()
    {
        using var app = new AppFactory();
        _ = app.CreateBrowser();
        using var scope = app.Services.CreateScope();
        var movies = scope.ServiceProvider.GetRequiredService<IMovieService>();
        var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

        Assert.Equal(2, (await movies.ListByGenreAsync(scienceFiction)).Count);
        Assert.Equal(new[] { "Gladiator", "Inception", "Interstellar" }, (await movies.ListOrderedAsync()).Select(m => m.Name));
        Assert.Equal(2, (await movies.GetByGenreIdAsync(scienceFiction)).Count);
        Assert.Equal("Interstellar", Assert.Single(await movies.GetAvailableByGenreAsync(scienceFiction, false, 2, 1)).Name);
        var list = await movies.GetMovieListAsync();
        Assert.Equal("Action", list.Single(m => m.Name == "Gladiator").GenreName);
    }
}
