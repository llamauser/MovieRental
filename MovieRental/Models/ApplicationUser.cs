using Microsoft.AspNetCore.Identity;

namespace MovieRental.Models;

public class ApplicationUser : IdentityUser
{
    public string City { get; set; } = string.Empty;

    // Référence logique vers Customer (base de location) : aucune clé étrangère possible entre deux bases
    public int? CustomerId { get; set; }
}
