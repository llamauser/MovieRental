using System.Data.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public interface ICustomerAccountService
{
    Task<int?> EnsureCustomerAsync(ApplicationUser user, string? name = null);
}

// Q8 : création « paresseuse » et idempotente du Customer lié à un utilisateur
public class CustomerAccountService : ICustomerAccountService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<CustomerAccountService> _logger;

    public CustomerAccountService(IGenericRepository<Customer> customers, UserManager<ApplicationUser> users,
                                  ILogger<CustomerAccountService> logger)
    {
        _customers = customers;
        _users = users;
        _logger = logger;
    }

    public async Task<int?> EnsureCustomerAsync(ApplicationUser user, string? name = null)
    {
        if (user.CustomerId is not null) return user.CustomerId;
        try
        {
            // Recherche par identifiant d'utilisateur, pas par e-mail (l'e-mail n'est pas confirmé)
            var customer = await _customers.Query().FirstOrDefaultAsync(c => c.IdentityUserId == user.Id);
            if (customer is null)
            {
                customer = new Customer
                {
                    Name = string.IsNullOrWhiteSpace(name) ? user.Email! : name,
                    Email = user.Email,
                    MembershipTypeId = 1,
                    IdentityUserId = user.Id
                };
                await _customers.AddAsync(customer);
                await _customers.SaveChangesAsync();
            }
            user.CustomerId = customer.Id;
            await _users.UpdateAsync(user);
            return customer.Id;
        }
        // DbException couvre aussi une base de location injoignable
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            _logger.LogError(ex, "Client non créé pour {UserId} : nouvel essai à la première location", user.Id);
            return null;
        }
    }
}
