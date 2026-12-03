using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public record RentalResult(bool Success, string? Error = null);

public interface IRentalService
{
    Task<RentalResult> RentAsync(int movieId, int customerId);
    Task<List<RentalHistoryVm>> GetRentalHistoryAsync(int customerId);
    Task<List<RentalHistoryVm>> GetLastRentalsAsync(int customerId, int n);
    Task<RentalHistoryVm?> GetRentalForCustomerAsync(int rentalId, int customerId);
    Task<List<MostRentedVm>> GetMostRentedMoviesAsync(int top);
    Task<List<Movie>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
}

public class RentalService : IRentalService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IGenericRepository<Customer> _customers;
    private readonly ILogger<RentalService> _logger;

    public RentalService(IMovieRepository movies, IGenericRepository<Rental> rentals,
                         IGenericRepository<Customer> customers, ILogger<RentalService> logger)
    {
        _movies = movies;
        _rentals = rentals;
        _customers = customers;
        _logger = logger;
    }

    // Opération sur deux bases : pas de transaction commune, donc compensation
    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        if (!await _customers.Query().AnyAsync(c => c.Id == customerId))
            return new RentalResult(false, "Client introuvable.");

        var movie = await _movies.GetByIdAsync(movieId);
        if (movie is null) return new RentalResult(false, "Film introuvable.");
        if (!movie.IsAvailable) return new RentalResult(false, "Ce film est déjà loué.");

        // 1. Réserver le film : le jeton de concurrence ne laisse passer qu'un seul client
        movie.IsAvailable = false;
        try
        {
            await _movies.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Ce film vient d'être loué par un autre client.");
        }

        // 2. Enregistrer la location ; en cas d'échec on libère le film
        try
        {
            await _rentals.AddAsync(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
            await _rentals.SaveChangesAsync();
            return new RentalResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Location non enregistrée, compensation sur le film {MovieId}", movieId);
            movie.IsAvailable = true;
            await _movies.SaveChangesAsync();
            return new RentalResult(false, "La location n'a pas pu être enregistrée.");
        }
    }

    // I.6 : deux contextes, donc deux requêtes puis assemblage en mémoire (pas de N+1)
    private async Task<List<RentalHistoryVm>> WithTitlesAsync(IQueryable<Rental> query)
    {
        var rentals = await query.AsNoTracking().ToListAsync();
        var ids = rentals.Select(r => r.MovieId).Distinct().ToList();
        var titles = await _movies.Query().Where(m => ids.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);
        return rentals.Select(r => new RentalHistoryVm(
            r.Id, r.MovieId, titles.GetValueOrDefault(r.MovieId, "(film supprimé)"), r.RentedAt)).ToList();
    }

    public Task<List<RentalHistoryVm>> GetRentalHistoryAsync(int customerId) =>
        WithTitlesAsync(_rentals.Query().Where(r => r.CustomerId == customerId).OrderBy(r => r.RentedAt));

    // 9. Les n dernières locations d'un client
    public Task<List<RentalHistoryVm>> GetLastRentalsAsync(int customerId, int n) =>
        WithTitlesAsync(_rentals.Query().Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt).Take(n));

    // Q11 : la propriété est vérifiée dans la requête elle-même (faille IDOR sinon)
    public async Task<RentalHistoryVm?> GetRentalForCustomerAsync(int rentalId, int customerId) =>
        (await WithTitlesAsync(_rentals.Query().Where(r => r.Id == rentalId && r.CustomerId == customerId)))
            .FirstOrDefault();

    // 10. Films les plus loués : agrégation côté location, titres côté catalogue
    public async Task<List<MostRentedVm>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await _rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();
        var ids = counts.Select(c => c.MovieId).ToList();
        var titles = await _movies.Query().Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Name);
        return counts.Select(c => new MostRentedVm(
            c.MovieId, titles.GetValueOrDefault(c.MovieId, "(film supprimé)"), c.Count)).ToList();
    }

    // 11. Films jamais loués : liste d'identifiants puis Contains
    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await _rentals.Query().Select(r => r.MovieId).Distinct().ToListAsync();
        return await _movies.Query().AsNoTracking()
            .Where(m => !rentedIds.Contains(m.Id)).OrderBy(m => m.Name).ToListAsync();
    }

    // 12. Moyenne du nombre de locations par client (les clients sans location comptent pour 0)
    public async Task<double> GetAverageRentalsPerCustomerAsync() =>
        await _customers.Query().Select(c => (double?)c.Rentals.Count()).AverageAsync() ?? 0;
}
