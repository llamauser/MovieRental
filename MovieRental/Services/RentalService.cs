using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Services;

public record RentalResult(bool Success, string? Error = null);

public interface IRentalService
{
    Task<RentalResult> RentAsync(int movieId, int customerId);
}

// Opération sur deux bases : pas de transaction commune, donc compensation
public class RentalService : IRentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rentals;
    private readonly ILogger<RentalService> _logger;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rentals, ILogger<RentalService> logger)
    {
        _catalog = catalog;
        _rentals = rentals;
        _logger = logger;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        if (!await _rentals.Customers.AnyAsync(c => c.Id == customerId))
            return new RentalResult(false, "Client introuvable.");

        var movie = await _catalog.Movies.FindAsync(movieId);
        if (movie is null) return new RentalResult(false, "Film introuvable.");
        if (!movie.IsAvailable) return new RentalResult(false, "Ce film est déjà loué.");

        // 1. Réserver le film : le jeton de concurrence ne laisse passer qu'un seul client
        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Ce film vient d'être loué par un autre client.");
        }

        // 2. Enregistrer la location ; en cas d'échec on libère le film
        try
        {
            _rentals.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
            await _rentals.SaveChangesAsync();
            return new RentalResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Location non enregistrée, compensation sur le film {MovieId}", movieId);
            movie.IsAvailable = true;
            await _catalog.SaveChangesAsync();
            return new RentalResult(false, "La location n'a pas pu être enregistrée.");
        }
    }
}
