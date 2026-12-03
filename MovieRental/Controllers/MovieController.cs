using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

// Aucun DbContext ici : Controller -> Service -> Repository -> DbContext
[Route("Movie")]
public class MovieController : Controller
{
    private readonly IMovieService _movies;
    private readonly IGenreService _genres;
    private readonly IReviewService _reviews;

    public MovieController(IMovieService movies, IGenreService genres, IReviewService reviews)
    {
        _movies = movies;
        _genres = genres;
        _reviews = reviews;
    }

    [AllowAnonymous]
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string sortOrder = "name", int page = 1, int pageSize = 5)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var (items, total) = await _movies.GetPageAsync(sortOrder, page, pageSize);

        ViewBag.SortOrder = sortOrder;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.PageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View(items);
    }

    [AllowAnonymous]
    [HttpGet("Search")]
    public async Task<IActionResult> Search(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        await LoadGenresAsync();
        return View(await _movies.SearchAsync(keyword, genreId, onlyAvailable));
    }

    [AllowAnonymous]
    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int year, int? month) =>
        Content(month is null ? $"Films sortis en {year}" : $"Films sortis en {month:00}/{year}");

    [AllowAnonymous]
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var vm = await BuildDetailsAsync(id);
        return vm is null ? NotFound() : View(vm);
    }

    [Authorize]
    [HttpPost("AddReview/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, [Bind(Prefix = "NewReview")] ReviewInput input)
    {
        if (await _movies.GetAsync(id) is null) return NotFound();
        if (!ModelState.IsValid)
        {
            var vm = await BuildDetailsAsync(id);
            vm!.NewReview = input;
            return View("Details", vm);
        }
        var saved = await _reviews.TryAddAsync(new Review
        {
            MovieId = id,
            Rating = input.Rating,
            Comment = input.Comment,
            Tags = input.Tags?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            Spoiler = input.Spoiler ? true : null
        });
        if (!saved) TempData["Error"] = "MongoDB injoignable : l'avis n'a pas été enregistré.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync();
            return View(movie);
        }
        await _movies.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _movies.GetAsync(id);
        if (movie is null) return NotFound();
        await LoadGenresAsync();
        return View(movie);
    }

    [Authorize(Roles = Roles.Admin)]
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
        return await _movies.UpdateAsync(id, input.Name, input.GenreId)
            ? RedirectToAction(nameof(Index))
            : NotFound();
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _movies.GetWithGenreAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _movies.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task<MovieDetailsViewModel?> BuildDetailsAsync(int id)
    {
        var movie = await _movies.GetWithGenreAsync(id);
        if (movie is null) return null;
        var summary = await _reviews.GetSummaryAsync(id);
        return new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = summary.Reviews,
            AverageRating = summary.Average,
            ReviewsUnavailable = summary.Unavailable
        };
    }

    private async Task LoadGenresAsync() =>
        ViewBag.Genres = new SelectList(await _genres.GetAllAsync(), "Id", "Name");
}
