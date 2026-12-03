using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize(Roles = Roles.Admin)]
public class GenreController : Controller
{
    private readonly IGenreService _genres;

    public GenreController(IGenreService genres) => _genres = genres;

    [AllowAnonymous]
    public async Task<IActionResult> Index() => View(await _genres.GetAllAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);
        await _genres.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var genre = await _genres.GetAsync(id);
        return genre is null ? NotFound() : View(genre);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Name")] Genre input)
    {
        if (!ModelState.IsValid) return View(input);
        return await _genres.RenameAsync(id, input.Name) ? RedirectToAction(nameof(Index)) : NotFound();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!await _genres.DeleteAsync(id))
            TempData["Error"] = "Suppression refusée : ce genre contient encore des films.";
        return RedirectToAction(nameof(Index));
    }
}
