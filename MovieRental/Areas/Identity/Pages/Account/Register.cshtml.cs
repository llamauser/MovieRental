using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly ICustomerAccountService _customers;

    public RegisterModel(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
                         ICustomerAccountService customers)
    {
        _users = users;
        _signIn = signIn;
        _customers = customers;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required, EmailAddress, Display(Name = "E-mail")]
        public string Email { get; set; } = "";

        [StringLength(100), Display(Name = "Nom complet (facultatif)")]
        public string? FullName { get; set; }

        [Required(ErrorMessage = "La ville est obligatoire."), StringLength(60), Display(Name = "Ville")]
        public string City { get; set; } = "";

        [Required, DataType(DataType.Password), Display(Name = "Mot de passe")]
        public string Password { get; set; } = "";

        [DataType(DataType.Password), Compare("Password", ErrorMessage = "Les mots de passe diffèrent.")]
        [Display(Name = "Confirmation")]
        public string ConfirmPassword { get; set; } = "";
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        if (!ModelState.IsValid) return Page();

        var user = new ApplicationUser { UserName = Input.Email, Email = Input.Email, City = Input.City };
        var result = await _users.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        await _users.AddToRoleAsync(user, Roles.Customer);
        await _customers.EnsureCustomerAsync(user, Input.FullName);
        await _signIn.SignInAsync(user, isPersistent: false);

        // LocalRedirect refuse les adresses externes (redirection ouverte)
        return LocalRedirect(returnUrl ?? "/");
    }
}
