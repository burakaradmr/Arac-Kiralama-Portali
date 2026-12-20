namespace CarRentalPortal.ViewModels;

public class DatabaseOverviewViewModel
{
    public string DatabaseName { get; set; } = "-";
    public string ServerVersion { get; set; } = "-";
    public string LoginName { get; set; } = "-";
    public string DataSource { get; set; } = "-";
    public List<DbTableInfoViewModel> Tables { get; set; } = new();
    public List<string> Migrations { get; set; } = new();
    public string? Notice { get; set; }
    public long TotalRows => Tables.Sum(t => t.RowCount);
}

public class DbTableInfoViewModel
{
    public string Name { get; set; } = "";
    public long RowCount { get; set; }
}

public class DbTableViewModel
{
    public string Name { get; set; } = "";
    public long TotalRows { get; set; }
    public int ShownRows { get; set; }
    public List<string> Columns { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
}
