using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public interface ICustomerService
{
    Task<List<Customer>> GetAllOrderedAsync();
    Task<List<Customer>> GetAllWithMembershipAsync();
    string GetIncludeSql();
    string GetProjectionSql();
    Task<List<MembershipType>> GetMembershipsOrderedAsync();
    Task CreateAsync(Customer customer);
}
