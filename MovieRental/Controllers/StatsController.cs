using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Data;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Authorize(Roles = Roles.Admin)]
public class StatsController : Controller
{
    private readonly IMovieService _movies;
    private readonly IRentalService _rentals;

    public StatsController(IMovieService movies, IRentalService rentals)
    {
        _movies = movies;
        _rentals = rentals;
    }

    public async Task<IActionResult> Index() => View(new StatsViewModel
    {
        ByGenre = await _movies.GetMovieCountByGenreAsync(),
        MostRented = await _rentals.GetMostRentedMoviesAsync(5),
        NeverRented = (await _rentals.GetNeverRentedMoviesAsync()).Select(m => m.Name).ToList(),
        AverageRentalsPerCustomer = await _rentals.GetAverageRentalsPerCustomerAsync()
    });
}
