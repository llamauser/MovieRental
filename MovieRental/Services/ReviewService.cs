using MongoDB.Driver;
using MovieRental.Models;

namespace MovieRental.Services;

public interface IReviewService
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task AddAsync(Review review);
    Task<double?> GetAverageRatingAsync(int movieId);
}

public class ReviewService : IReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewService(IMongoDatabase database) => _reviews = database.GetCollection<Review>("reviews");

    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        _reviews.Find(r => r.MovieId == movieId).SortByDescending(r => r.CreatedAt).ToListAsync();

    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);

    // La moyenne est calculée par le serveur (pipeline d'agrégation)
    public async Task<double?> GetAverageRatingAsync(int movieId)
    {
        var result = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Average = g.Average(r => r.Rating) })
            .FirstOrDefaultAsync();
        return result?.Average;
    }
}
