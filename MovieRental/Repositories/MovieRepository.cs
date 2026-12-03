using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    Task<List<Movie>> GetByGenreAsync(Guid genreId);
    Task<List<Movie>> GetAvailableAsync();
}

public class MovieRepository : GenericRepository<Movie>, IMovieRepository
{
    public MovieRepository(CatalogDbContext catalog, RentalDbContext rentals) : base(catalog, rentals) { }

    public Task<List<Movie>> GetByGenreAsync(Guid genreId) =>
        Set.AsNoTracking().Include(m => m.Genre).Where(m => m.GenreId == genreId).OrderBy(m => m.Name).ToListAsync();

    public Task<List<Movie>> GetAvailableAsync() =>
        Set.AsNoTracking().Include(m => m.Genre).Where(m => m.IsAvailable).OrderBy(m => m.Name).ToListAsync();
}
