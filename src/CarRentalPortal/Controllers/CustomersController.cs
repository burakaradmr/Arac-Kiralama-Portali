using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize]
public class CustomersController : Controller
{
    private readonly ICustomerRepository _customers;
    private readonly IRentalRepository _rentals;

    public CustomersController(ICustomerRepository customers, IRentalRepository rentals)
    {
        _customers = customers;
        _rentals = rentals;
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

        await _customers.AddAsync(new Customer
        {
            FullName = vm.FullName.Trim(),
            Email = vm.Email.Trim(),
            Phone = vm.Phone.Trim(),
            LicenseNo = vm.LicenseNo?.Trim()
        });
        await _customers.SaveAsync();
        TempData["Success"] = "Müşteri eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _customers.GetByIdAsync(id);
        if (c is null) return NotFound();

        return View(new CustomerFormViewModel
        {
            Id = c.Id, FullName = c.FullName, Email = c.Email, Phone = c.Phone, LicenseNo = c.LicenseNo
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CustomerFormViewModel vm)
    {
        var c = await _customers.GetByIdAsync(vm.Id);
        if (c is null) return NotFound();
        if (!ModelState.IsValid) return View(vm);

        c.FullName = vm.FullName.Trim();
        c.Email = vm.Email.Trim();
        c.Phone = vm.Phone.Trim();
        c.LicenseNo = vm.LicenseNo?.Trim();
        _customers.Update(c);
        await _customers.SaveAsync();
        TempData["Success"] = "Müşteri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await _customers.GetByIdAsync(id);
        if (c is null) return NotFound();

        if ((await _rentals.FindAsync(r => r.CustomerId == id)).Any())
        {
            TempData["Error"] = "Müşterinin kiralama kaydı var, silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _customers.Remove(c);
        await _customers.SaveAsync();
        TempData["Success"] = "Müşteri silindi.";
        return RedirectToAction(nameof(Index));
    }
}
