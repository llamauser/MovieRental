using Microsoft.EntityFrameworkCore;
using MovieRental.Models;

namespace MovieRental.Data;

// Location : clients, abonnements, locations
public class RentalDbContext : DbContext
{
    public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.HasDefaultSchema("rental");

        mb.Entity<Customer>().HasIndex(c => c.IdentityUserId).IsUnique();

        mb.Entity<MembershipType>()
          .HasMany(t => t.Customers)
          .WithOne(c => c.MembershipType!)
          .HasForeignKey(c => c.MembershipTypeId)
          .OnDelete(DeleteBehavior.Restrict);

        mb.Entity<Customer>()
          .HasMany(c => c.Rentals)
          .WithOne(r => r.Customer!)
          .HasForeignKey(r => r.CustomerId)
          .OnDelete(DeleteBehavior.Cascade);

        mb.Entity<MembershipType>().HasData(
            new MembershipType { Id = 1, Name = "Standard", DiscountPercent = 0 },
            new MembershipType { Id = 2, Name = "Premium", DiscountPercent = 10 },
            new MembershipType { Id = 3, Name = "Gold", DiscountPercent = 20 });

        mb.Entity<Customer>().HasData(
            new Customer { Id = 1, Name = "Amal Ben Salah", Email = "amal@example.com", MembershipTypeId = 2 },
            new Customer { Id = 2, Name = "Youssef Trabelsi", Email = "youssef@example.com", MembershipTypeId = 1 });
    }
}
