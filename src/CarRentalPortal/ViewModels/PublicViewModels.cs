using System.ComponentModel.DataAnnotations;
using CarRentalPortal.Models;

namespace CarRentalPortal.ViewModels;

/// <summary>Genel (müşteri) arayüz — ana sayfa, araç vitrini ve kiralama talebi görselleri.</summary>
public class HomeViewModel
{
    public List<CatalogItemViewModel> Featured { get; set; } = new();
    public int VehicleCount { get; set; }
    public int BrandCount { get; set; }
    public int CategoryCount { get; set; }
}

public class CatalogViewModel
{
    public List<CatalogItemViewModel> Items { get; set; } = new();
    public List<Brand> Brands { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public string? Search { get; set; }
    public int? BrandId { get; set; }
    public int? CategoryId { get; set; }
    [DataType(DataType.Date)]
    public DateTime? StartDate { get; set; }
    [DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }
    public string? DateMessage { get; set; }
    public int TotalCount { get; set; }
    public int AvailableCount { get; set; }
}

public class CatalogItemViewModel
{
    public VehicleRowViewModel Vehicle { get; set; } = new();
    public bool Available { get; set; } = true;
    [DataType(DataType.Date)]
    public DateTime? StartDate { get; set; }
    [DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }
}

/// <summary>Müşteri tarafı kiralama talebi formu (araç vitrinden gelir).</summary>
public class ReservationFormViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Araç seçilmedi.")]
    public int VehicleId { get; set; }

    [Required, DataType(DataType.Date)]
    [Display(Name = "Alış tarihi")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required, DataType(DataType.Date)]
    [Display(Name = "İade tarihi")]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(3);

    [Required(ErrorMessage = "Telefon numarası zorunlu.")]
    [StringLength(20)]
    [RegularExpression(@"^[0-9\s\+\-\(\)]{7,20}$", ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Ehliyet no (isteğe bağlı)")]
    public string? LicenseNo { get; set; }

    [StringLength(300)]
    [Display(Name = "Not (isteğe bağlı)")]
    public string? Notes { get; set; }
}

public class ReservationCreateViewModel
{
    public VehicleRowViewModel Vehicle { get; set; } = new();
    public ReservationFormViewModel Form { get; set; } = new();
    public bool Available { get; set; }
    public string? Message { get; set; }
    public int Days { get; set; }
    public decimal TotalPrice { get; set; }
}

public class ReservationRowViewModel
{
    public int Id { get; set; }
    public string Vehicle { get; set; } = string.Empty;
    public string Plate { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Days { get; set; }
    public decimal TotalPrice { get; set; }
    public RentalStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class MyReservationsViewModel
{
    public List<ReservationRowViewModel> Items { get; set; } = new();
}
