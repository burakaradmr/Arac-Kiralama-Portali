using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => RedirectToAction("Index", "Dashboard");

    public IActionResult Error() => View();
}
