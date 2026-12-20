using AutoMapper;
using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize(Roles = "Admin")]
public class CustomersController : Controller
{
    private readonly CustomerRepository _customers;
    private readonly RentalRepository _rentals;
    private readonly IMapper _mapper;

    public CustomersController(CustomerRepository customers, RentalRepository rentals, IMapper mapper)
    {
        _customers = customers;
        _rentals = rentals;
        _mapper = mapper;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var list = await _customers.GetAllAsync();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLowerInvariant();
            list = list.Where(c => c.FullName.ToLowerInvariant().Contains(s)
                                || c.Email.ToLowerInvariant().Contains(s)
                                || c.Phone.Contains(s)).ToList();
        }

        ViewBag.RentalCounts = (await _rentals.GetAllAsync())
            .GroupBy(r => r.CustomerId).ToDictionary(g => g.Key, g => g.Count());
        ViewBag.Search = search;
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => View(new CustomerFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        vm.FullName = vm.FullName.Trim();
        vm.Email = vm.Email.Trim();
        vm.Phone = vm.Phone.Trim();
        vm.LicenseNo = vm.LicenseNo?.Trim();
        var customer = _mapper.Map<Customer>(vm);
        await _customers.AddAsync(customer);
        TempData["Success"] = "Müşteri eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _customers.GetByIdAsync(id);
        if (c is null) return NotFound();

        return View(_mapper.Map<CustomerFormViewModel>(c));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CustomerFormViewModel vm)
    {
        var c = await _customers.GetByIdAsync(vm.Id);
        if (c is null) return NotFound();
        if (!ModelState.IsValid) return View(vm);

        vm.FullName = vm.FullName.Trim();
        vm.Email = vm.Email.Trim();
        vm.Phone = vm.Phone.Trim();
        vm.LicenseNo = vm.LicenseNo?.Trim();
        _mapper.Map(vm, c);
        await _customers.UpdateAsync(c);
        TempData["Success"] = "Müşteri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await _customers.GetByIdAsync(id);
        if (c is null) return NotFound();

        if (_rentals.Where(r => r.CustomerId == id).Any())
        {
            TempData["Error"] = "Müşterinin kiralama kaydı var, silinemez.";
            return RedirectToAction(nameof(Index));
        }

        await _customers.DeleteAsync(c.Id);
        TempData["Success"] = "Müşteri silindi.";
        return RedirectToAction(nameof(Index));
    }
}
