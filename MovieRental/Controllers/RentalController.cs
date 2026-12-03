using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Authorize]
[Route("Rental")]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly ICustomerAccountService _accounts;
    private readonly UserManager<ApplicationUser> _users;

    public RentalController(IRentalService rentals, ICustomerAccountService accounts, UserManager<ApplicationUser> users)
    {
        _rentals = rentals;
        _accounts = accounts;
        _users = users;
    }

    [HttpPost("Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var customerId = await CurrentCustomerIdAsync();
        if (customerId is null)
        {
            TempData["Error"] = "Votre fiche client n'a pas pu être créée, réessayez.";
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        var result = await _rentals.RentAsync(movieId, customerId.Value);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }
        return RedirectToAction(nameof(MesLocations));
    }

    [HttpGet("MesLocations")]
    public async Task<IActionResult> MesLocations()
    {
        var customerId = await CurrentCustomerIdAsync();
        var rentals = customerId is null
            ? new List<RentalHistoryVm>()
            : await _rentals.GetLastRentalsAsync(customerId.Value, 50);
        return View(rentals);
    }

    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var customerId = await CurrentCustomerIdAsync();
        if (customerId is null) return NotFound();
        // 404 et non 403 : on ne révèle pas que la location d'un autre client existe
        var rental = await _rentals.GetRentalForCustomerAsync(id, customerId.Value);
        return rental is null ? NotFound() : View(rental);
    }

    // L'identifiant du client vient de l'utilisateur connecté, jamais de la requête
    private async Task<int?> CurrentCustomerIdAsync()
    {
        var userId = _users.GetUserId(User);
        var user = userId is null ? null : await _users.FindByIdAsync(userId);
        return user is null ? null : await _accounts.EnsureCustomerAsync(user);
    }
}
