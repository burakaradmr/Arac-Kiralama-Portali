using System.ComponentModel.DataAnnotations;
using CarRentalPortal.Models;

namespace CarRentalPortal.ViewModels;

public class VehicleFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Plaka zorunlu")]
    [StringLength(15)]
    [Display(Name = "Plaka")]
    public string Plate { get; set; } = string.Empty;

    [Required(ErrorMessage = "Model zorunlu")]
    [StringLength(80)]
    [Display(Name = "Model")]
    public string Model { get; set; } = string.Empty;

    [Range(1990, 2100, ErrorMessage = "Geçerli bir yıl girin")]
    [Display(Name = "Yıl")]
    public int Year { get; set; } = DateTime.UtcNow.Year;

    [Range(0.01, 1000000, ErrorMessage = "Günlük fiyat 0'dan büyük olmalı")]
    [Display(Name = "Günlük fiyat (₺)")]
    public decimal DailyPrice { get; set; }

    [Display(Name = "Durum")]
    public VehicleStatus Status { get; set; } = VehicleStatus.Available;

    [Display(Name = "Görsel URL")]
    [StringLength(300)]
    public string? ImageUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Marka seçin")]
    [Display(Name = "Marka")]
    public int BrandId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Kategori seçin")]
    [Display(Name = "Kategori")]
    public int CategoryId { get; set; }

    public List<Brand> Brands { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
}

public class VehicleListViewModel
{
    public List<VehicleRowViewModel> Items { get; set; } = new();
    public List<Brand> Brands { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public string? Search { get; set; }
    public int? BrandId { get; set; }
    public VehicleStatus? Status { get; set; }
    public int TotalCount { get; set; }
    public int AvailableCount { get; set; }
}

public class VehicleRowViewModel
{
    public int Id { get; set; }
    public string Plate { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal DailyPrice { get; set; }
    public VehicleStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int RentalCount { get; set; }
}
