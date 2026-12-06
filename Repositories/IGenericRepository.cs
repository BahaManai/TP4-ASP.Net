using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Repositories;

public interface IGenericRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);
    IQueryable<T> Query();
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    Task<int> SaveChangesAsync();
}

public interface IGenericRepository<T, TContext> : IGenericRepository<T>
    where T : class
    where TContext : DbContext
{
}
