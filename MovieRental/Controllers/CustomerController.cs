using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;

    public CustomerController(RentalDbContext db) => _db = db;

    // /Customer?method=include  ou  /Customer?method=select
    public async Task<IActionResult> Index(string method = "select")
    {
        if (method == "include")
        {
            var query = _db.Customers.AsNoTracking().Include(c => c.MembershipType).OrderBy(c => c.Name);
            ViewBag.Sql = query.ToQueryString();
            var customers = await query.ToListAsync();
            return View(customers.Select(c => new CustomerListItemVm(
                c.Name, c.Email, c.MembershipType!.Name, c.MembershipType.DiscountPercent)).ToList());
        }

        var projection = _db.Customers.OrderBy(c => c.Name).Select(c => new CustomerListItemVm(
            c.Name, c.Email, c.MembershipType!.Name, c.MembershipType.DiscountPercent));
        ViewBag.Sql = projection.ToQueryString();
        return View(await projection.ToListAsync());
    }

    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            LoadMemberships();
            return View(c);
        }
        _db.Customers.Add(c);
        _db.SaveChanges();
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships() =>
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
}
