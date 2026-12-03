using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Authorize(Roles = Roles.Admin)]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _users;

    public UserManagementController(UserManager<ApplicationUser> users) => _users = users;

    public async Task<IActionResult> Index() =>
        View(await _users.Users.OrderBy(u => u.Email)
            .Select(u => new UserListItemVm(u.Email!, u.City))
            .ToListAsync());
}
