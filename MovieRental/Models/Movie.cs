using System.ComponentModel.DataAnnotations;

namespace MovieRental.Models;

public class Movie
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Genre")]
    public int GenreId { get; set; }

    public Genre? Genre { get; set; }

    [Display(Name = "Disponible")]
    public bool IsAvailable { get; set; } = true;
}
