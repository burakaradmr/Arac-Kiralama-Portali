using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarRentalPortal.Models;

public enum RentalStatus
{
    [Display(Name = "Rezerve")] Reserved = 0,
    [Display(Name = "Devam ediyor")] Active = 1,
    [Display(Name = "Tamamlandı")] Completed = 2,
    [Display(Name = "İptal")] Cancelled = 3
}

public class Rental
{
    public int Id { get; set; }

    [Required]
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    [Required]
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalPrice { get; set; }

    public RentalStatus Status { get; set; } = RentalStatus.Reserved;

    [StringLength(300)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public int Days => Math.Max(1, (EndDate.Date - StartDate.Date).Days);

    [NotMapped]
    public string StatusText => Status switch
    {
        RentalStatus.Reserved => "Rezerve",
        RentalStatus.Active => "Devam ediyor",
        RentalStatus.Completed => "Tamamlandı",
        _ => "İptal"
    };
}
