using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Route("Movie")]
public class MovieController : Controller
{
    private static readonly List<Movie> Movies = new()
    {
        new Movie { Id = 1, Name = "Movie 1" },
        new Movie { Id = 2, Name = "Movie 2" },
        new Movie { Id = 3, Name = "Movie 3" },
        new Movie { Id = 4, Name = "Movie 4" }
    };

    private static readonly List<Customer> Customers = new()
    {
        new Customer { Id = 1, Name = "Amal Ben Salah" },
        new Customer { Id = 2, Name = "Youssef Trabelsi" },
        new Customer { Id = 3, Name = "Sarra Mansour" }
    };

    [HttpGet("")]
    [HttpGet("Index")]
    public IActionResult Index() => View(Movies);

    [HttpGet("Edit/{id:int}")]
    public IActionResult Edit(int id) => Content("Test Id " + id);

    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int year, int? month) =>
        Content(month is null ? $"Films sortis en {year}" : $"Films sortis en {month:00}/{year}");

    [HttpGet("Details/{id:int}")]
    public IActionResult Details(int id)
    {
        var movie = Movies.FirstOrDefault(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    // Un film et la liste des clients qui l'ont réservé
    [HttpGet("Reservations/{id:int?}")]
    public IActionResult Reservations(int id = 1)
    {
        var movie = Movies.FirstOrDefault(m => m.Id == id);
        if (movie is null) return NotFound();
        return View(new MovieCustomerViewModel { Movie = movie, Customers = Customers });
    }

    [HttpGet("CustomerDetails/{id:int}")]
    public IActionResult CustomerDetails(int id)
    {
        var customer = Customers.FirstOrDefault(c => c.Id == id);
        return Content(customer?.Name ?? "Client introuvable");
    }
}
