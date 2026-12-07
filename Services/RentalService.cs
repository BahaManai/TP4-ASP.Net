using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;
using ASPCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class RentalService : IRentalService
{
    private readonly IMovieRepository _movieRepository;
    private readonly IGenericRepository<Rental, RentalDbContext> _rentalRepository;
    private readonly IGenericRepository<Customer, RentalDbContext> _customerRepository;

    public RentalService(
        IMovieRepository movieRepository,
        IGenericRepository<Rental, RentalDbContext> rentalRepository,
        IGenericRepository<Customer, RentalDbContext> customerRepository)
    {
        _movieRepository = movieRepository;
        _rentalRepository = rentalRepository;
        _customerRepository = customerRepository;
    }

    public async Task<(bool Success, string? Error)> RentAsync(int movieId, int customerId)
    {
        var movie = await _movieRepository.GetByIdAsync(movieId);
        if (movie is null) return (false, "Le film demandé n'existe pas.");
        if (!movie.IsAvailable) return (false, "Ce film est actuellement loué.");

        var customerExists = await _customerRepository.Query().AnyAsync(c => c.Id == customerId);
        if (!customerExists) return (false, "Le client sélectionné n'existe pas.");

        movie.IsAvailable = false;
        try
        {
            await _movieRepository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "Ce film vient tout juste d'être loué par un autre utilisateur.");
        }

        try
        {
            await _rentalRepository.AddAsync(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rentalRepository.SaveChangesAsync();
            return (true, null);
        }
        catch (DbUpdateException)
        {
            movie.IsAvailable = true;
            await _movieRepository.SaveChangesAsync();
            return (false, "La location a échoué. Les modifications ont été annulées.");
        }
    }

    // Q11 : Contrôle de propriété côté service (protection contre IDOR)
    public async Task<(RentalAccessStatus Status, RentalDetailsVm? Details)> GetRentalDetailsForCustomerAsync(
        int rentalId,
        int customerId)
    {
        var rental = await _rentalRepository.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == rentalId);

        if (rental is null)
            return (RentalAccessStatus.NotFound, null);

        if (rental.CustomerId != customerId)
            return (RentalAccessStatus.Forbidden, null);

        var movie = await _movieRepository.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == rental.MovieId);

        var details = new RentalDetailsVm
        {
            RentalId = rental.Id,
            MovieId = rental.MovieId,
            MovieTitle = movie?.Name ?? $"Film #{rental.MovieId}",
            GenreName = movie?.Genre?.Name ?? "-",
            RentedAt = rental.RentedAt
        };

        return (RentalAccessStatus.Ok, details);
    }

    // I.6 Historique des locations d'un client (2 requêtes, évite N+1)
    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentalRepository.Query()
            .AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        return await MapRentalsWithMovieTitlesAsync(rentals);
    }

    // 9. Les n dernières locations d'un client
    public async Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n)
    {
        n = Math.Max(n, 0);
        var rentals = await _rentalRepository.Query()
            .AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();

        return await MapRentalsWithMovieTitlesAsync(rentals);
    }

    // 10. Les films les plus loués avec leur titre et leur nombre de locations
    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        top = Math.Max(top, 0);
        var topRentals = await _rentalRepository.Query()
            .AsNoTracking()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, RentalCount = g.Count() })
            .OrderByDescending(x => x.RentalCount)
            .Take(top)
            .ToListAsync();

        if (topRentals.Count == 0) return new List<MostRentedMovieVm>();

        var movieIds = topRentals.Select(x => x.MovieId).ToList();
        var titles = await _movieRepository.Query()
            .AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return topRentals
            .Select(x => new MostRentedMovieVm
            {
                MovieId = x.MovieId,
                MovieTitle = titles.GetValueOrDefault(x.MovieId, $"Film #{x.MovieId}"),
                RentalCount = x.RentalCount
            })
            .ToList();
    }

    // 11. Films du catalogue jamais loués (deux contextes)
    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        var rentedMovieIds = await _rentalRepository.Query()
            .AsNoTracking()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync();

        return await _movieRepository.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => !rentedMovieIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    // 12. Moyenne du nombre de locations par client
    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        if (!await _customerRepository.Query().AnyAsync())
            return 0;

        return await _customerRepository.Query()
            .AsNoTracking()
            .AverageAsync(c => (double)c.Rentals.Count());
    }

    private async Task<List<RentalHistoryItemVm>> MapRentalsWithMovieTitlesAsync(List<Rental> rentals)
    {
        if (rentals.Count == 0) return new List<RentalHistoryItemVm>();

        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var titles = await _movieRepository.Query()
            .AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return rentals
            .Select(r => new RentalHistoryItemVm
            {
                RentalId = r.Id,
                MovieId = r.MovieId,
                MovieTitle = titles.GetValueOrDefault(r.MovieId, $"Film #{r.MovieId}"),
                RentedAt = r.RentedAt
            })
            .ToList();
    }
}
