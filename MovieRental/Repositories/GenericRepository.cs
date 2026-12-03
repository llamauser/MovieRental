using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;

namespace MovieRental.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbContext Context;
    protected readonly DbSet<T> Set;

    // Deux DbContext : on choisit celui dont le modèle contient l'entité T (voir Q1)
    public GenericRepository(CatalogDbContext catalog, RentalDbContext rentals)
    {
        Context = catalog.Model.FindEntityType(typeof(T)) is not null ? catalog
                : rentals.Model.FindEntityType(typeof(T)) is not null ? rentals
                : throw new InvalidOperationException($"Aucun DbContext ne contient l'entité {typeof(T).Name}.");
        Set = Context.Set<T>();
    }

    public IQueryable<T> Query() => Set;
    public Task<List<T>> GetAllAsync() => Set.AsNoTracking().ToListAsync();
    public async Task<T?> GetByIdAsync(object id) => await Set.FindAsync(id);
    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) => Set.AsNoTracking().Where(predicate).ToListAsync();
    public async Task AddAsync(T entity) => await Set.AddAsync(entity);
    public void Update(T entity) => Set.Update(entity);
    public void Remove(T entity) => Set.Remove(entity);
    public Task<int> SaveChangesAsync() => Context.SaveChangesAsync();
}
