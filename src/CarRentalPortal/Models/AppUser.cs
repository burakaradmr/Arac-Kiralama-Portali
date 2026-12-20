using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CarRentalPortal.Models;

/// <summary>
/// ASP.NET Identity kullanıcısı (AspNetUsers tablosu).
/// Rol bilgisi Identity rol tablolarında tutulur (Admin / User).
/// </summary>
public class AppUser : IdentityUser<int>
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
