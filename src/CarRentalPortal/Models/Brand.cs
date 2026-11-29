using System.ComponentModel.DataAnnotations;

namespace CarRentalPortal.Models;

public class Brand
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Country { get; set; }

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
}
