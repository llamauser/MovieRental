using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task<Genre?> GetAsync(Guid id);
    Task CreateAsync(Genre genre);
    Task<bool> RenameAsync(Guid id, string name);
    Task<bool> CanDeleteGenreAsync(Guid genreId);
    Task<bool> DeleteAsync(Guid id);
}

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;

    public GenreService(IGenericRepository<Genre> genres) => _genres = genres;

    public Task<List<Genre>> GetAllAsync() => _genres.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    public Task<Genre?> GetAsync(Guid id) => _genres.GetByIdAsync(id);

    public async Task CreateAsync(Genre genre)
    {
        await _genres.AddAsync(genre);
        await _genres.SaveChangesAsync();
    }

    public async Task<bool> RenameAsync(Guid id, string name)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return false;
        genre.Name = name;
        await _genres.SaveChangesAsync();
        return true;
    }

    // 8. Vrai uniquement si le genre ne contient aucun film
    public async Task<bool> CanDeleteGenreAsync(Guid genreId) =>
        !await _genres.Query().Where(g => g.Id == genreId).AnyAsync(g => g.Movies.Any());

    public async Task<bool> DeleteAsync(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null || !await CanDeleteGenreAsync(id)) return false;
        _genres.Remove(genre);
        await _genres.SaveChangesAsync();
        return true;
    }
}
