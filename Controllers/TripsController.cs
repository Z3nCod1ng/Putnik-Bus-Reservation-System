using AutobuskeKarte.Repositories;
using AutobuskeKarte.Services;
using AutobuskeKarte.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AutobuskeKarte.Controllers;

public class TripsController : Controller
{
    private readonly IApplicationRepository _repo;
    public TripsController(IApplicationRepository repo) => _repo = repo;

    public IActionResult Search() { LoadCities(); return View(new SearchTripVm()); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Results(SearchTripVm model)
    {
        LoadCities();
        if (model.DepartureCityId == model.ArrivalCityId) ModelState.AddModelError(string.Empty,"Polazište i odredište ne mogu biti isti.");
        if (!ModelState.IsValid) return View(new List<Models.Trip>());
        var from=model.Date.Date; var to=from.AddDays(1);
        var trips=await _repo.Trips.Include(t=>t.Bus).Include(t=>t.Carrier)
            .Include(t=>t.RouteLine)!.ThenInclude(r=>r!.DepartureCity)
            .Include(t=>t.RouteLine)!.ThenInclude(r=>r!.ArrivalCity)
            .Include(t=>t.Tickets)
            .Where(t=>t.RouteLine!.DepartureCityId==model.DepartureCityId && t.RouteLine.ArrivalCityId==model.ArrivalCityId && t.DepartureTime>=from && t.DepartureTime<to && t.IsActive)
            .OrderBy(t=>t.DepartureTime).ToListAsync();
        ViewBag.Search=model; return View(trips);
    }

    public async Task<IActionResult> Details(int id)
    {
        var trip=await _repo.Trips.Include(t=>t.Bus).Include(t=>t.Carrier)
            .Include(t=>t.RouteLine)!.ThenInclude(r=>r!.DepartureCity)
            .Include(t=>t.RouteLine)!.ThenInclude(r=>r!.ArrivalCity).Include(t=>t.Tickets)
            .FirstOrDefaultAsync(t=>t.Id==id);
        return trip==null?NotFound():View(trip);
    }
    private void LoadCities()=>ViewBag.Cities=new SelectList(_repo.Cities.OrderBy(c=>c.Name),"Id","Name");
}
