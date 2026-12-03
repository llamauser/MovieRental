using MongoDB.Driver;
using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public record ReviewSummary(List<Review> Reviews, double? Average, bool Unavailable);

public interface IReviewService
{
    Task<ReviewSummary> GetSummaryAsync(int movieId);
    Task<bool> TryAddAsync(Review review);
}

// Isole les pannes MongoDB : la fiche d'un film reste consultable sans les avis
public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;

    public ReviewService(IReviewRepository reviews) => _reviews = reviews;

    public async Task<ReviewSummary> GetSummaryAsync(int movieId)
    {
        try
        {
            return new ReviewSummary(await _reviews.GetByMovieAsync(movieId),
                                     await _reviews.GetAverageRatingAsync(movieId), false);
        }
        catch (Exception ex) when (ex is TimeoutException or MongoException)
        {
            return new ReviewSummary(new List<Review>(), null, true);
        }
    }

    public async Task<bool> TryAddAsync(Review review)
    {
        try
        {
            await _reviews.AddAsync(review);
            return true;
        }
        catch (Exception ex) when (ex is TimeoutException or MongoException)
        {
            return false;
        }
    }
}
