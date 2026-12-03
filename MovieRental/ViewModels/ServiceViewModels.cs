namespace MovieRental.ViewModels;

public record CustomerListItemVm(string Name, string? Email, string Membership, int Discount);
public record MovieListItemVm(string Name, string GenreName, bool IsAvailable);
public record GenreCountVm(string GenreName, int MovieCount);
public record RentalHistoryVm(int RentalId, int MovieId, string Title, DateTime RentedAt);
public record MostRentedVm(int MovieId, string Title, int Count);

public class StatsViewModel
{
    public List<GenreCountVm> ByGenre { get; set; } = new();
    public List<MostRentedVm> MostRented { get; set; } = new();
    public List<string> NeverRented { get; set; } = new();
    public double AverageRentalsPerCustomer { get; set; }
}

public record UserListItemVm(string Email, string City);
