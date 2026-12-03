using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface ICustomerService
{
    IQueryable<Customer> IncludeQuery();
    IQueryable<CustomerListItemVm> ProjectionQuery();
    Task<List<CustomerListItemVm>> ListWithIncludeAsync();
    Task<List<CustomerListItemVm>> ListWithSelectAsync();
    Task<List<MembershipType>> GetMembershipTypesAsync();
    Task CreateAsync(Customer customer);
}

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly IGenericRepository<MembershipType> _types;

    public CustomerService(IGenericRepository<Customer> customers, IGenericRepository<MembershipType> types)
    {
        _customers = customers;
        _types = types;
    }

    public IQueryable<Customer> IncludeQuery() =>
        _customers.Query().AsNoTracking().Include(c => c.MembershipType).OrderBy(c => c.Name);

    public IQueryable<CustomerListItemVm> ProjectionQuery() =>
        _customers.Query().OrderBy(c => c.Name).Select(c => new CustomerListItemVm(
            c.Name, c.Email, c.MembershipType!.Name, c.MembershipType.DiscountPercent));

    public async Task<List<CustomerListItemVm>> ListWithIncludeAsync() =>
        (await IncludeQuery().ToListAsync()).Select(c => new CustomerListItemVm(
            c.Name, c.Email, c.MembershipType!.Name, c.MembershipType.DiscountPercent)).ToList();

    public Task<List<CustomerListItemVm>> ListWithSelectAsync() => ProjectionQuery().ToListAsync();

    public Task<List<MembershipType>> GetMembershipTypesAsync() => _types.GetAllAsync();

    public async Task CreateAsync(Customer customer)
    {
        await _customers.AddAsync(customer);
        await _customers.SaveChangesAsync();
    }
}
