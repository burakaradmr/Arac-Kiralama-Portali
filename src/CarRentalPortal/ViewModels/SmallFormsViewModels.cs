using System.ComponentModel.DataAnnotations;

namespace CarRentalPortal.ViewModels;

public class BrandFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Marka adı zorunlu")]
    [StringLength(60)]
    [Display(Name = "Marka")]
    public string Name { get; set; } = string.Empty;

    [StringLength(60)]
    [Display(Name = "Ülke")]
    public string? Country { get; set; }
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kategori adı zorunlu")]
    [StringLength(60)]
    [Display(Name = "Kategori")]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }
}

public class CustomerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunlu")]
    [StringLength(100)]
    [Display(Name = "Ad soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress(ErrorMessage = "Geçerli e-posta girin")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunlu")]
    [Phone(ErrorMessage = "Geçerli telefon girin")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Ehliyet no")]
    public string? LicenseNo { get; set; }
}

public class AvailabilityResultViewModel
{
    public bool Available { get; set; }
    public string Message { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public int Days { get; set; }
}
