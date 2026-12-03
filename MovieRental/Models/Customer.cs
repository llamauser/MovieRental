using System.ComponentModel.DataAnnotations;

namespace MovieRental.Models;

public class Customer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(100)]
    [Display(Name = "Nom")]
    public string Name { get; set; } = "";

    [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
    public string? Email { get; set; }

    [Display(Name = "Type d'abonnement")]
    // Utilisateur Identity propriétaire (autre base) ; nul pour les clients saisis par l'administrateur
    public string? IdentityUserId { get; set; }

    public int MembershipTypeId { get; set; }

    public MembershipType? MembershipType { get; set; }

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}
