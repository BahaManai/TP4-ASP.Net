using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Repositories;

public class MovieRepository : GenericRepository<Movie, CatalogDbContext>, IMovieRepository
{
    public MovieRepository(CatalogDbContext context) : base(context)
    {
    }

    public Task<List<Movie>> GetByGenreAsync(Guid genreId)
        => _dbSet
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.GenreId == genreId)
            .ToListAsync();

    public Task<List<Movie>> GetAvailableAsync()
        => _dbSet
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable)
            .ToListAsync();
}
