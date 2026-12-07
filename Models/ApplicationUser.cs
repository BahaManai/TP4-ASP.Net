using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ASPCoreFirstApp.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    // Clé logique vers Customer (dans RentalDbContext) : pas de FK SQL entre deux bases
    public int? CustomerId { get; set; }
}
