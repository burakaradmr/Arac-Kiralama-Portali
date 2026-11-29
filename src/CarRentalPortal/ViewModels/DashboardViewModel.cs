namespace CarRentalPortal.ViewModels;

public class DashboardViewModel
{
    public int TotalVehicles { get; set; }
    public int AvailableVehicles { get; set; }
    public int MaintenanceVehicles { get; set; }
    public int TotalCustomers { get; set; }
    public int ActiveRentals { get; set; }
    public int TotalRentals { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal MonthlyRevenue { get; set; }
    public List<RentalRowViewModel> RecentRentals { get; set; } = new();
    public List<BrandStatViewModel> BrandStats { get; set; } = new();
}

public class RentalRowViewModel
{
    public int Id { get; set; }
    public string Vehicle { get; set; } = string.Empty;
    public string Plate { get; set; } = string.Empty;
    public string Customer { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class BrandStatViewModel
{
    public string Brand { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Revenue { get; set; }
}
