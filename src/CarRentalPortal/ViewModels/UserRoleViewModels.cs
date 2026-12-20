namespace CarRentalPortal.ViewModels;

public class UserRoleViewModel
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
}

public class UserRoleListViewModel
{
    public List<UserRoleViewModel> Users { get; set; } = new();
    public List<string> AvailableRoles { get; set; } = new();
    public string? Message { get; set; }
}
