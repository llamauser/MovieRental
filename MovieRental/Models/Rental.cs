namespace MovieRental.Models;

public class Rental
{
    public int Id { get; set; }

    // Référence logique vers Movie (autre base) : pas de propriété de navigation
    public int MovieId { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime RentedAt { get; set; }
}
