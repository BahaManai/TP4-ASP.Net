using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(DbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public Task<List<T>> GetAllAsync()
        => _dbSet.AsNoTracking().ToListAsync();

    public async Task<T?> GetByIdAsync(object id)
        => await _dbSet.FindAsync(id);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => _dbSet.AsNoTracking().Where(predicate).ToListAsync();

    public IQueryable<T> Query()
        => _dbSet.AsQueryable();

    public async Task AddAsync(T entity)
        => await _dbSet.AddAsync(entity);

    public void Update(T entity)
        => _dbSet.Update(entity);

    public void Remove(T entity)
        => _dbSet.Remove(entity);

    public Task<int> SaveChangesAsync()
        => _context.SaveChangesAsync();
}

public class GenericRepository<T, TContext> : GenericRepository<T>, IGenericRepository<T, TContext>
    where T : class
    where TContext : DbContext
{
    public GenericRepository(TContext context) : base(context)
    {
    }
}
