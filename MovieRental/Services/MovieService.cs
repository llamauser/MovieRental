using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IMovieService
{
    Task<List<Movie>> ListByGenreAsync(Guid genreId);
    Task<List<Movie>> ListOrderedAsync();
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId);
    Task<List<Movie>> GetAvailableByGenreAsync(Guid genreId, bool descending, int page, int pageSize);
    IQueryable<Movie> AvailableByGenreQuery(Guid genreId, bool descending, int page, int pageSize);
    Task<(List<Movie> Items, int Total)> GetPageAsync(string sortOrder, int page, int pageSize);
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync();
    Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);
    Task<Movie?> GetWithGenreAsync(int id);
    Task<Movie?> GetAsync(int id);
    Task CreateAsync(Movie movie);
    Task<bool> UpdateAsync(int id, string name, Guid genreId);
    Task DeleteAsync(int id);
}

// Toute la logique LINQ métier est ici ; le repository ne fait que donner accès aux données
public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Genre> _genres;

    public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres)
    {
        _movies = movies;
        _genres = genres;
    }

    private IQueryable<Movie> WithGenre() => _movies.Query().AsNoTracking().Include(m => m.Genre);

    // 1. Films d'un genre choisi par l'utilisateur
    public Task<List<Movie>> ListByGenreAsync(Guid genreId) =>
        WithGenre().Where(m => m.GenreId == genreId).ToListAsync();

    // 2. Tous les films par nom puis par genre
    public Task<List<Movie>> ListOrderedAsync() =>
        WithGenre().OrderBy(m => m.Name).ThenBy(m => m.Genre!.Name).ToListAsync();

    // 3. Films par GenreId
    public Task<List<Movie>> GetByGenreIdAsync(Guid genreId) => _movies.GetByGenreAsync(genreId);

    // 4. Films disponibles d'un genre, triés et paginés
    public IQueryable<Movie> AvailableByGenreQuery(Guid genreId, bool descending, int page, int pageSize)
    {
        var query = WithGenre().Where(m => m.GenreId == genreId && m.IsAvailable);
        query = descending ? query.OrderByDescending(m => m.Name) : query.OrderBy(m => m.Name);
        return query.Skip((page - 1) * pageSize).Take(pageSize);
    }

    public Task<List<Movie>> GetAvailableByGenreAsync(Guid genreId, bool descending, int page, int pageSize) =>
        AvailableByGenreQuery(genreId, descending, page, pageSize).ToListAsync();

    public async Task<(List<Movie> Items, int Total)> GetPageAsync(string sortOrder, int page, int pageSize)
    {
        var query = WithGenre();
        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name).ThenBy(m => m.Id)
        };
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    // 5. Projection : l'entité Movie n'est pas exposée
    public Task<List<MovieListItemVm>> GetMovieListAsync() =>
        _movies.Query().OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm(m.Name, m.Genre!.Name, m.IsAvailable))
            .ToListAsync();

    // 6. Nombre de films par genre, y compris les genres sans film
    public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
    {
        var rows = await _genres.Query()
            .SelectMany(g => g.Movies.DefaultIfEmpty(), (g, m) => new { g.Name, MovieId = (int?)m!.Id })
            .GroupBy(x => x.Name)
            .Select(g => new { Name = g.Key, Count = g.Count(x => x.MovieId != null) })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Name)
            .ToListAsync();
        return rows.Select(x => new GenreCountVm(x.Name, x.Count)).ToList();
    }

    // 7. Filtres facultatifs composés dynamiquement, insensibles à la casse
    public Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        var query = WithGenre();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(k));
        }
        if (genreId is not null) query = query.Where(m => m.GenreId == genreId);
        if (onlyAvailable) query = query.Where(m => m.IsAvailable);
        return query.OrderBy(m => m.Name).ToListAsync();
    }

    public Task<Movie?> GetWithGenreAsync(int id) => WithGenre().FirstOrDefaultAsync(m => m.Id == id);

    public Task<Movie?> GetAsync(int id) => _movies.GetByIdAsync(id);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;
        await _movies.AddAsync(movie);
        await _movies.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(int id, string name, Guid genreId)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return false;
        movie.Name = name;
        movie.GenreId = genreId;
        await _movies.SaveChangesAsync();
        return true;
    }

    public async Task DeleteAsync(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return;
        _movies.Remove(movie);
        await _movies.SaveChangesAsync();
    }
}
