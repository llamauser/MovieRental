using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;

namespace MovieRental.ViewModels;

public class ReviewInput
{
    [Range(1, 5, ErrorMessage = "La note va de 1 à 5.")]
    [Display(Name = "Note (1 à 5)")]
    public int Rating { get; set; } = 5;

    [Required(ErrorMessage = "Écrivez un commentaire."), StringLength(500)]
    [Display(Name = "Commentaire")]
    public string Comment { get; set; } = string.Empty;

    [Display(Name = "Étiquettes (séparées par des virgules)")]
    public string? Tags { get; set; }

    [Display(Name = "Contient un spoiler")]
    public bool Spoiler { get; set; }
}

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double? AverageRating { get; set; }
    public bool ReviewsUnavailable { get; set; }
    public ReviewInput NewReview { get; set; } = new();
    public List<SelectListItem> Customers { get; set; } = new();
}
