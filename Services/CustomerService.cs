using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer, RentalDbContext> _customerRepository;
    private readonly IGenericRepository<MembershipType, RentalDbContext> _membershipRepository;

    public CustomerService(
        IGenericRepository<Customer, RentalDbContext> customerRepository,
        IGenericRepository<MembershipType, RentalDbContext> membershipRepository)
    {
        _customerRepository = customerRepository;
        _membershipRepository = membershipRepository;
    }

    public Task<List<Customer>> GetAllOrderedAsync()
        => _customerRepository.Query()
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();

    public Task<List<Customer>> GetAllWithMembershipAsync()
        => BuildIncludeQuery().ToListAsync();

    public string GetIncludeSql()
        => BuildIncludeQuery().ToQueryString();

    public string GetProjectionSql()
        => _customerRepository.Query()
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new
            {
                c.Name,
                c.Email,
                MembershipType = c.MembershipType!.Name,
                c.MembershipType!.DiscountPercent
            })
            .ToQueryString();

    public Task<List<MembershipType>> GetMembershipsOrderedAsync()
        => _membershipRepository.Query()
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .ToListAsync();

    public async Task CreateAsync(Customer customer)
    {
        await _customerRepository.AddAsync(customer);
        await _customerRepository.SaveChangesAsync();
    }

    private IQueryable<Customer> BuildIncludeQuery()
        => _customerRepository.Query()
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);
}
