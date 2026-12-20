using AutoMapper;
using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

public class HomeController : Controller
{
    private readonly VehicleRepository _vehicles;
    private readonly BrandRepository _brands;
    private readonly CategoryRepository _categories;
    private readonly IMapper _mapper;

    public HomeController(VehicleRepository vehicles, BrandRepository brands, CategoryRepository categories, IMapper mapper)
    {
        _vehicles = vehicles;
        _brands = brands;
        _categories = categories;
        _mapper = mapper;
    }

    public async Task<IActionResult> Index()
    {
        // Yönetici paneli girişten sonra /Dashboard'a gider; müşteri/ziyaretçi genel arayüzü görür.
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Admin"))
            return RedirectToAction("Index", "Dashboard");

        var all = await _vehicles.GetAllAsync();
        var featured = all
            .Where(v => v.Status == VehicleStatus.Available)
            .OrderByDescending(v => v.Year)
            .ThenBy(v => v.DailyPrice)
            .Take(6)
            .ToList();

        var vm = new HomeViewModel
        {
            Featured = _mapper.Map<List<VehicleRowViewModel>>(featured)
                .Select(v => new CatalogItemViewModel { Vehicle = v, Available = true })
                .ToList(),
            VehicleCount = all.Count,
            BrandCount = (await _brands.GetAllAsync()).Count,
            CategoryCount = (await _categories.GetAllAsync()).Count
        };
        return View(vm);
    }

    public IActionResult Error() => View();
}
