using AutobuskeKarte.Models;
using AutobuskeKarte.Repositories;
using AutobuskeKarte.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AutobuskeKarte.Controllers;

[Authorize(Roles="Operator,Admin")]
public class OperatorController : Controller
{
    private readonly IApplicationRepository _repo;
    private readonly UserManager<ApplicationUser> _users;
    public OperatorController(IApplicationRepository repo, UserManager<ApplicationUser> users){_repo=repo;_users=users;}

    private async Task<int?> CarrierIdAsync()=>User.IsInRole("Admin")?null:(await _users.GetUserAsync(User))?.CarrierId;
    private async Task<bool> CanManageCarrierAsync(int id)=>User.IsInRole("Admin") || await CarrierIdAsync()==id;

    public async Task<IActionResult> Trips()
    {
        var cid=await CarrierIdAsync();
        var q=_repo.Trips.Include(t=>t.RouteLine)!.ThenInclude(r=>r!.DepartureCity)
            .Include(t=>t.RouteLine)!.ThenInclude(r=>r!.ArrivalCity).Include(t=>t.Bus).Include(t=>t.Carrier).Include(t=>t.Tickets).AsQueryable();
        if(cid.HasValue) q=q.Where(t=>t.CarrierId==cid.Value);
        return View(await q.OrderBy(t=>t.DepartureTime).ToListAsync());
    }
    public async Task<IActionResult> Tickets(int tripId)
    {
        var trip=await _repo.Trips.FirstOrDefaultAsync(t=>t.Id==tripId);
        if(trip==null || !await CanManageCarrierAsync(trip.CarrierId)) return Forbid();
        ViewBag.TripId=tripId;
        return View(await _repo.Tickets.Include(t=>t.User).Where(t=>t.TripId==tripId).OrderBy(t=>t.SeatNumber).ToListAsync());
    }

    public async Task<IActionResult> Buses()
    {
        var cid=await CarrierIdAsync(); var q=_repo.Buses.Include(b=>b.Carrier).AsQueryable(); if(cid.HasValue) q=q.Where(b=>b.CarrierId==cid);
        return View(await q.OrderBy(b=>b.RegistrationNumber).ToListAsync());
    }
    public async Task<IActionResult> CreateBus(){LoadCarriers(await CarrierIdAsync());return View(new BusVm());}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBus(BusVm m){if(!await CanManageCarrierAsync(m.CarrierId))return Forbid();if(!ModelState.IsValid){LoadCarriers(await CarrierIdAsync());return View(m);}await _repo.AddAsync(new Bus{RegistrationNumber=m.RegistrationNumber,SeatCount=m.SeatCount,CarrierId=m.CarrierId});await Log("Dodavanje autobusa",m.RegistrationNumber);TempData["Success"]="Autobus je dodat.";return RedirectToAction(nameof(Buses));}
    public async Task<IActionResult> EditBus(int id){var b=await _repo.Buses.FirstOrDefaultAsync(x=>x.Id==id);if(b==null)return NotFound();if(!await CanManageCarrierAsync(b.CarrierId))return Forbid();LoadCarriers(await CarrierIdAsync());return View(new BusVm{Id=b.Id,RegistrationNumber=b.RegistrationNumber,SeatCount=b.SeatCount,CarrierId=b.CarrierId});}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> EditBus(BusVm m){var b=await _repo.FindAsync<Bus>(m.Id);if(b==null)return NotFound();if(!await CanManageCarrierAsync(b.CarrierId)||!await CanManageCarrierAsync(m.CarrierId))return Forbid();if(!ModelState.IsValid){LoadCarriers(await CarrierIdAsync());return View(m);}b.RegistrationNumber=m.RegistrationNumber;b.SeatCount=m.SeatCount;b.CarrierId=m.CarrierId;await Log("Izmena autobusa",m.RegistrationNumber);return RedirectToAction(nameof(Buses));}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBus(int id){var b=await _repo.Buses.Include(x=>x.Carrier).FirstOrDefaultAsync(x=>x.Id==id);if(b==null)return NotFound();if(!await CanManageCarrierAsync(b.CarrierId))return Forbid();if(await _repo.Trips.AnyAsync(t=>t.BusId==id)){TempData["Error"]="Autobus ima povezane polaske i ne može biti obrisan.";}else{_repo.Remove(b);await Log("Brisanje autobusa",b.RegistrationNumber);TempData["Success"]="Autobus je obrisan.";}return RedirectToAction(nameof(Buses));}

    public async Task<IActionResult> Routes()=>View(await _repo.RouteLines.Include(r=>r.DepartureCity).Include(r=>r.ArrivalCity).OrderBy(r=>r.DepartureCity!.Name).ToListAsync());
    public IActionResult CreateRoute(){LoadCities();return View(new RouteVm());}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRoute(RouteVm m){ValidateRoute(m);if(!ModelState.IsValid){LoadCities();return View(m);}await _repo.AddAsync(new RouteLine{DepartureCityId=m.DepartureCityId,ArrivalCityId=m.ArrivalCityId,DurationMinutes=m.DurationMinutes});await Log("Dodavanje linije","Nova autobuska linija");TempData["Success"]="Linija je dodata.";return RedirectToAction(nameof(Routes));}
    public async Task<IActionResult> EditRoute(int id){var r=await _repo.FindAsync<RouteLine>(id);if(r==null)return NotFound();LoadCities();return View(new RouteVm{Id=r.Id,DepartureCityId=r.DepartureCityId,ArrivalCityId=r.ArrivalCityId,DurationMinutes=r.DurationMinutes});}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRoute(RouteVm m){ValidateRoute(m);var r=await _repo.FindAsync<RouteLine>(m.Id);if(r==null)return NotFound();if(!ModelState.IsValid){LoadCities();return View(m);}r.DepartureCityId=m.DepartureCityId;r.ArrivalCityId=m.ArrivalCityId;r.DurationMinutes=m.DurationMinutes;await Log("Izmena linije",$"Linija #{m.Id}");return RedirectToAction(nameof(Routes));}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRoute(int id){var r=await _repo.FindAsync<RouteLine>(id);if(r==null)return NotFound();if(await _repo.Trips.AnyAsync(t=>t.RouteLineId==id)){TempData["Error"]="Linija ima povezane polaske.";}else{_repo.Remove(r);await Log("Brisanje linije",$"Linija #{id}");TempData["Success"]="Linija je obrisana.";}return RedirectToAction(nameof(Routes));}

    public async Task<IActionResult> CreateTrip(){LoadTripLists(await CarrierIdAsync());return View(new TripVm());}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTrip(TripVm m){if(!await CanManageCarrierAsync(m.CarrierId))return Forbid();if(!ModelState.IsValid){LoadTripLists(await CarrierIdAsync());return View(m);}await _repo.AddAsync(new Trip{RouteLineId=m.RouteLineId,BusId=m.BusId,CarrierId=m.CarrierId,DepartureTime=m.DepartureTime,Price=m.Price,IsActive=true});await Log("Dodavanje polaska",m.DepartureTime.ToString("g"));TempData["Success"]="Polazak je kreiran.";return RedirectToAction(nameof(Trips));}
    public async Task<IActionResult> EditTrip(int id){var t=await _repo.FindAsync<Trip>(id);if(t==null)return NotFound();if(!await CanManageCarrierAsync(t.CarrierId))return Forbid();LoadTripLists(await CarrierIdAsync());return View(new TripVm{Id=t.Id,RouteLineId=t.RouteLineId,BusId=t.BusId,CarrierId=t.CarrierId,DepartureTime=t.DepartureTime,Price=t.Price,IsActive=t.IsActive});}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTrip(TripVm m){var t=await _repo.FindAsync<Trip>(m.Id);if(t==null)return NotFound();if(!await CanManageCarrierAsync(t.CarrierId)||!await CanManageCarrierAsync(m.CarrierId))return Forbid();if(!ModelState.IsValid){LoadTripLists(await CarrierIdAsync());return View(m);}t.RouteLineId=m.RouteLineId;t.BusId=m.BusId;t.CarrierId=m.CarrierId;t.DepartureTime=m.DepartureTime;t.Price=m.Price;t.IsActive=m.IsActive;await Log("Izmena polaska",$"Polazak #{m.Id}");return RedirectToAction(nameof(Trips));}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleTrip(int id){var t=await _repo.FindAsync<Trip>(id);if(t==null)return NotFound();if(!await CanManageCarrierAsync(t.CarrierId))return Forbid();t.IsActive=!t.IsActive;await Log("Promena statusa polaska",$"Polazak #{id}");return RedirectToAction(nameof(Trips));}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTrip(int id){var t=await _repo.Trips.Include(x=>x.Tickets).FirstOrDefaultAsync(x=>x.Id==id);if(t==null)return NotFound();if(!await CanManageCarrierAsync(t.CarrierId))return Forbid();if(t.Tickets.Any()){TempData["Error"]="Polazak ima karte. Prvo ga deaktivirajte.";}else{_repo.Remove(t);await Log("Brisanje polaska",$"Polazak #{id}");TempData["Success"]="Polazak je obrisan.";}return RedirectToAction(nameof(Trips));}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SetTicketStatus(int id,TicketStatus status){var ticket=await _repo.Tickets.Include(t=>t.Trip).FirstOrDefaultAsync(t=>t.Id==id);if(ticket==null)return NotFound();if(!await CanManageCarrierAsync(ticket.Trip!.CarrierId))return Forbid();ticket.Status=status;if(status==TicketStatus.Cancelled)ticket.CancelledAt=DateTime.Now;if(status==TicketStatus.Confirmed)ticket.PaidAt??=DateTime.Now;await Log("Promena statusa karte",$"{ticket.TicketNumber}: {status}");return RedirectToAction(nameof(Tickets),new{tripId=ticket.TripId});}

    private void ValidateRoute(RouteVm m){if(m.DepartureCityId==m.ArrivalCityId)ModelState.AddModelError(string.Empty,"Polazište i odredište ne mogu biti isti.");}
    private void LoadCities()=>ViewBag.Cities=new SelectList(_repo.Cities.OrderBy(c=>c.Name),"Id","Name");
    private void LoadCarriers(int? cid){IQueryable<Carrier> q=_repo.Carriers.OrderBy(c=>c.Name);if(cid.HasValue)q=q.Where(c=>c.Id==cid.Value);ViewBag.Carriers=new SelectList(q,"Id","Name");}
    private void LoadTripLists(int? cid){LoadCarriers(cid);IQueryable<Bus> b=_repo.Buses.OrderBy(x=>x.RegistrationNumber);if(cid.HasValue)b=b.Where(x=>x.CarrierId==cid.Value);ViewBag.Buses=new SelectList(b,"Id","RegistrationNumber");var routes=_repo.RouteLines.Include(r=>r.DepartureCity).Include(r=>r.ArrivalCity).Select(r=>new{r.Id,Name=r.DepartureCity!.Name+" → "+r.ArrivalCity!.Name}).ToList();ViewBag.Routes=new SelectList(routes,"Id","Name");}
    private async Task Log(string action,string details){await _repo.AddAsync(new ActivityLog{UserName=User.Identity?.Name,Action=action,Details=details});await _repo.SaveChangesAsync();}
}
