using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarRentalPortal.Models;

public enum VehicleStatus
{
    [Display(Name = "Müsait")] Available = 0,
    [Display(Name = "Kirada")] Rented = 1,
    [Display(Name = "Bakımda")] Maintenance = 2
}

public class Vehicle
{
    public int Id { get; set; }

    [Required, StringLength(15)]
    public string Plate { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Model { get; set; } = string.Empty;

    [Range(1990, 2100)]
    public int Year { get; set; } = DateTime.UtcNow.Year;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 1000000)]
    public decimal DailyPrice { get; set; }

    public VehicleStatus Status { get; set; } = VehicleStatus.Available;

    [StringLength(300)]
    public string? ImageUrl { get; set; }

    [Required]
    public int BrandId { get; set; }
    public Brand? Brand { get; set; }

    [Required]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();

    [NotMapped]
    public string StatusText => Status switch
    {
        VehicleStatus.Available => "Müsait",
        VehicleStatus.Rented => "Kirada",
        _ => "Bakımda"
    };
}
