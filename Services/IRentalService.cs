using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.ViewModels;

namespace ASPCoreFirstApp.Services;

public interface IRentalService
{
    Task<(bool Success, string? Error)> RentAsync(int movieId, int customerId);
    Task<(RentalAccessStatus Status, RentalDetailsVm? Details)> GetRentalDetailsForCustomerAsync(int rentalId, int customerId);

    // I.6 Service traversant deux contextes (Q4)
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);

    // I.5 Requêtes 9 à 12
    Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
    Task<List<Movie>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
}
