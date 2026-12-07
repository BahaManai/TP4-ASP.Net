using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public interface IReviewService
{
    Task<List<MovieReview>> GetByMovieAsync(int movieId);
    Task AddAsync(MovieReview review);
    Task<double> GetAverageRatingAsync(int movieId);
}
