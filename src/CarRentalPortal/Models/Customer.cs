using System.ComponentModel.DataAnnotations;

namespace CarRentalPortal.Models;

public class Customer
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(30)]
    public string? LicenseNo { get; set; }

    /// <summary>Bu müşteri kaydını oluşturan üyelik hesabı (müşteri kendi rezervasyonlarını görür).</summary>
    public int? AppUserId { get; set; }
    public AppUser? AppUser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}
