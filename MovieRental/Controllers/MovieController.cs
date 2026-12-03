using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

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

    // GET /Movie
    public IActionResult Index() => View(Movies);

    // GET /Movie/Edit/1
    public IActionResult Edit(int id) => Content("Test Id " + id);

    // GET /Movie/released/2020/03   (route conventionnelle, voir Program.cs)
    public IActionResult ByRelease(int year, int? month) =>
        Content(month is null ? $"Films sortis en {year}" : $"Films sortis en {month:00}/{year}");

    public IActionResult Details(int id)
    {
        var movie = Movies.FirstOrDefault(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    // Un film et la liste des clients qui l'ont réservé
    public IActionResult Reservations(int id = 1)
    {
        var movie = Movies.FirstOrDefault(m => m.Id == id);
        if (movie is null) return NotFound();
        return View(new MovieCustomerViewModel { Movie = movie, Customers = Customers });
    }

    public IActionResult CustomerDetails(int id)
    {
        var customer = Customers.FirstOrDefault(c => c.Id == id);
        return Content(customer?.Name ?? "Client introuvable");
    }
}
