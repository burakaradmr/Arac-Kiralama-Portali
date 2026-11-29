using System.ComponentModel.DataAnnotations;
using CarRentalPortal.Models;

namespace CarRentalPortal.ViewModels;

public class RentalFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Araç seçin")]
    [Display(Name = "Araç")]
    public int VehicleId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Müşteri seçin")]
    [Display(Name = "Müşteri")]
    public int CustomerId { get; set; }

    [Required, DataType(DataType.Date)]
    [Display(Name = "Başlangıç")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required, DataType(DataType.Date)]
    [Display(Name = "Bitiş")]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(3);

    [Display(Name = "Durum")]
    public RentalStatus Status { get; set; } = RentalStatus.Reserved;

    [StringLength(300)]
    [Display(Name = "Not")]
    public string? Notes { get; set; }

    public decimal TotalPrice { get; set; }

    public List<Vehicle> Vehicles { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
}

public class RentalListViewModel
{
    public List<RentalRowViewModel> Items { get; set; } = new();
    public RentalStatus? Status { get; set; }
    public string? Search { get; set; }
    public int TotalCount { get; set; }
    public int ActiveCount { get; set; }
    public decimal TotalRevenue { get; set; }
}
