using System.Linq.Expressions;

namespace MovieRental.Repositories;

public interface IGenericRepository<T> where T : class
{
    IQueryable<T> Query();
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);

    // Le repository ne décide jamais quand valider : c'est le service qui appelle cette méthode (Q2)
    Task<int> SaveChangesAsync();
}
