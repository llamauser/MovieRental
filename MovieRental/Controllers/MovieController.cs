using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Route("Movie")]
public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;

    public MovieController(ApplicationDbContext db) => _db = db;

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string sortOrder = "name", int page = 1, int pageSize = 5)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Movie> query = _db.Movies.AsNoTracking().Include(m => m.Genre);
        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name).ThenBy(m => m.Id)
        };

        var total = await query.CountAsync();
        var movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.SortOrder = sortOrder;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.PageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View(movies);
    }

    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int year, int? month) =>
        Content(month is null ? $"Films sortis en {year}" : $"Films sortis en {month:00}/{year}");

    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _db.Movies.AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpGet("Reservations/{id:int}")]
    public async Task<IActionResult> Reservations(int id)
    {
        var movie = await _db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();
        var customers = await _db.Customers.AsNoTracking().ToListAsync();
        return View(new MovieCustomerViewModel { Movie = movie, Customers = customers });
    }

    [HttpGet("CustomerDetails/{id:int}")]
    public async Task<IActionResult> CustomerDetails(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        return Content(customer?.Name ?? "Client introuvable");
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync();
            return View(movie);
        }
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();
        await LoadGenresAsync();
        return View(movie);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie input)
    {
        if (id != input.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync();
            return View(input);
        }
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();
        movie.Name = input.Name;
        movie.GenreId = input.GenreId;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _db.Movies.AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is not null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadGenresAsync() =>
        ViewBag.Genres = new SelectList(await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync(), "Id", "Name");
}
