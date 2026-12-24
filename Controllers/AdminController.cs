using AutobuskeKarte.Models;
using AutobuskeKarte.Repositories;
using AutobuskeKarte.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AutobuskeKarte.Controllers;

[Authorize(Roles="Admin")]
public class AdminController : Controller
{
    private readonly IApplicationRepository _repo; private readonly UserManager<ApplicationUser> _users; private readonly RoleManager<IdentityRole> _roles;
    public AdminController(IApplicationRepository repo,UserManager<ApplicationUser> users,RoleManager<IdentityRole> roles){_repo=repo;_users=users;_roles=roles;}

    public async Task<IActionResult> Dashboard(){ViewBag.Sold=await _repo.Tickets.CountAsync(t=>t.Status==TicketStatus.Paid||t.Status==TicketStatus.Confirmed);ViewBag.Reserved=await _repo.Tickets.CountAsync(t=>t.Status==TicketStatus.Reserved);ViewBag.Cancelled=await _repo.Tickets.CountAsync(t=>t.Status==TicketStatus.Cancelled);ViewBag.Revenue=await _repo.Tickets.Where(t=>t.Status==TicketStatus.Paid||t.Status==TicketStatus.Confirmed).SumAsync(t=>(decimal?)t.Trip!.Price)??0;ViewBag.TripCount=await _repo.Trips.CountAsync();ViewBag.UserCount=await _users.Users.CountAsync();ViewBag.Rules=await _repo.SystemRules.FirstOrDefaultAsync()??new SystemRule();ViewBag.Logs=await _repo.ActivityLogs.OrderByDescending(x=>x.CreatedAt).Take(10).ToListAsync();return View();}
    public async Task<IActionResult> Tickets()=>View(await _repo.Tickets.Include(t=>t.User).Include(t=>t.Trip)!.ThenInclude(x=>x!.RouteLine)!.ThenInclude(x=>x!.DepartureCity).Include(t=>t.Trip)!.ThenInclude(x=>x!.RouteLine)!.ThenInclude(x=>x!.ArrivalCity).OrderByDescending(t=>t.CreatedAt).ToListAsync());
    public async Task<IActionResult> Trips()=>View(await _repo.Trips.Include(t=>t.RouteLine)!.ThenInclude(r=>r!.DepartureCity).Include(t=>t.RouteLine)!.ThenInclude(r=>r!.ArrivalCity).Include(t=>t.Bus).Include(t=>t.Carrier).Include(t=>t.Tickets).OrderBy(t=>t.DepartureTime).ToListAsync());
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> CancelTicket(int id){var t=await _repo.FindAsync<Ticket>(id);if(t==null)return NotFound();t.Status=TicketStatus.Cancelled;t.CancelledAt=DateTime.Now;await Log("Admin otkazivanje karte",t.TicketNumber);return RedirectToAction(nameof(Tickets));}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> DeleteTicket(int id){var t=await _repo.FindAsync<Ticket>(id);if(t==null)return NotFound();var n=t.TicketNumber;_repo.Remove(t);await Log("Admin brisanje karte",n);return RedirectToAction(nameof(Tickets));}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> ToggleTrip(int id){var t=await _repo.FindAsync<Trip>(id);if(t==null)return NotFound();t.IsActive=!t.IsActive;await Log("Admin promena polaska",$"#{id}");return RedirectToAction(nameof(Trips));}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> DeleteTrip(int id){var t=await _repo.Trips.Include(x=>x.Tickets).FirstOrDefaultAsync(x=>x.Id==id);if(t==null)return NotFound();_repo.RemoveRange(t.Tickets);_repo.Remove(t);await Log("Admin brisanje polaska",$"#{id}");return RedirectToAction(nameof(Trips));}

    public async Task<IActionResult> Users()=>View(await _users.Users.Include(u=>u.Carrier).OrderBy(u=>u.FullName).ToListAsync());
    public IActionResult CreateUser(){LoadUserLists();return View(new AdminUserVm());}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(AdminUserVm m){if(await _users.FindByEmailAsync(m.Email)!=null)ModelState.AddModelError(nameof(m.Email),"Email je već u upotrebi.");if(string.IsNullOrWhiteSpace(m.Password))ModelState.AddModelError(nameof(m.Password),"Lozinka je obavezna.");if(!ModelState.IsValid){LoadUserLists();return View(m);}var u=new ApplicationUser{UserName=m.Email,Email=m.Email,EmailConfirmed=true,FullName=m.FullName,IsActive=m.IsActive,CarrierId=m.Role=="Operator"?m.CarrierId:null};var result=await _users.CreateAsync(u,m.Password!);if(!result.Succeeded){foreach(var e in result.Errors)ModelState.AddModelError("",e.Description);LoadUserLists();return View(m);}await _users.AddToRoleAsync(u,m.Role);await Log("Kreiranje korisnika",m.Email);return RedirectToAction(nameof(Users));}
    public async Task<IActionResult> EditUser(string id){var u=await _users.FindByIdAsync(id);if(u==null)return NotFound();var role=(await _users.GetRolesAsync(u)).FirstOrDefault()??"Passenger";LoadUserLists();return View(new AdminUserVm{Id=u.Id,FullName=u.FullName,Email=u.Email??"",Role=role,IsActive=u.IsActive,CarrierId=u.CarrierId});}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(AdminUserVm m){var u=await _users.FindByIdAsync(m.Id!);if(u==null)return NotFound();if(!ModelState.IsValid){LoadUserLists();return View(m);}u.FullName=m.FullName;u.Email=m.Email;u.UserName=m.Email;u.IsActive=m.IsActive;u.CarrierId=m.Role=="Operator"?m.CarrierId:null;var current=await _users.GetRolesAsync(u);if(current.Any())await _users.RemoveFromRolesAsync(u,current);await _users.AddToRoleAsync(u,m.Role);await _users.UpdateAsync(u);if(!string.IsNullOrWhiteSpace(m.Password)){var token=await _users.GeneratePasswordResetTokenAsync(u);await _users.ResetPasswordAsync(u,token,m.Password);}await Log("Izmena korisnika",m.Email);return RedirectToAction(nameof(Users));}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string id){var u=await _users.FindByIdAsync(id);if(u==null)return NotFound();if(u.Id==_users.GetUserId(User)){TempData["Error"]="Ne možete obrisati sopstveni nalog.";return RedirectToAction(nameof(Users));}var has=await _repo.Tickets.AnyAsync(t=>t.UserId==id);if(has){u.IsActive=false;await _users.UpdateAsync(u);TempData["Success"]="Korisnik ima istoriju karata i zato je deaktiviran.";}else await _users.DeleteAsync(u);await Log("Brisanje/deaktivacija korisnika",u.Email??u.Id);return RedirectToAction(nameof(Users));}

    public async Task<IActionResult> Carriers()=>View(await _repo.Carriers.OrderBy(c=>c.Name).ToListAsync());
    public IActionResult CreateCarrier()=>View(new CarrierVm());
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> CreateCarrier(CarrierVm m){if(!ModelState.IsValid)return View(m);await _repo.AddAsync(new Carrier{Name=m.Name,Phone=m.Phone});await Log("Dodavanje prevoznika",m.Name);return RedirectToAction(nameof(Carriers));}
    public async Task<IActionResult> EditCarrier(int id){var x=await _repo.FindAsync<Carrier>(id);return x==null?NotFound():View(new CarrierVm{Id=x.Id,Name=x.Name,Phone=x.Phone});}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> EditCarrier(CarrierVm m){var x=await _repo.FindAsync<Carrier>(m.Id);if(x==null)return NotFound();if(!ModelState.IsValid)return View(m);x.Name=m.Name;x.Phone=m.Phone;await Log("Izmena prevoznika",m.Name);return RedirectToAction(nameof(Carriers));}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> DeleteCarrier(int id){var x=await _repo.FindAsync<Carrier>(id);if(x==null)return NotFound();if(await _repo.Buses.AnyAsync(b=>b.CarrierId==id)||await _repo.Trips.AnyAsync(t=>t.CarrierId==id)){TempData["Error"]="Prevoznik ima povezane podatke.";}else{_repo.Remove(x);await Log("Brisanje prevoznika",x.Name);}return RedirectToAction(nameof(Carriers));}

    public async Task<IActionResult> Cities()=>View(await _repo.Cities.OrderBy(c=>c.Name).ToListAsync());
    public IActionResult CreateCity()=>View(new CityVm());
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> CreateCity(CityVm m){if(!ModelState.IsValid)return View(m);await _repo.AddAsync(new City{Name=m.Name});await Log("Dodavanje grada",m.Name);return RedirectToAction(nameof(Cities));}
    public async Task<IActionResult> EditCity(int id){var x=await _repo.FindAsync<City>(id);return x==null?NotFound():View(new CityVm{Id=x.Id,Name=x.Name});}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> EditCity(CityVm m){var x=await _repo.FindAsync<City>(m.Id);if(x==null)return NotFound();if(!ModelState.IsValid)return View(m);x.Name=m.Name;await Log("Izmena grada",m.Name);return RedirectToAction(nameof(Cities));}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> DeleteCity(int id){var x=await _repo.FindAsync<City>(id);if(x==null)return NotFound();if(await _repo.RouteLines.AnyAsync(r=>r.DepartureCityId==id||r.ArrivalCityId==id)){TempData["Error"]="Grad je povezan sa linijama.";}else{_repo.Remove(x);await Log("Brisanje grada",x.Name);}return RedirectToAction(nameof(Cities));}

    public async Task<IActionResult> Prices()=>View(await _repo.TicketPrices.Include(p=>p.RouteLine)!.ThenInclude(r=>r!.DepartureCity).Include(p=>p.RouteLine)!.ThenInclude(r=>r!.ArrivalCity).OrderByDescending(p=>p.ValidFrom).ToListAsync());
    public IActionResult CreatePrice(){LoadRoutes();return View(new PriceVm());}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> CreatePrice(PriceVm m){if(!ModelState.IsValid){LoadRoutes();return View(m);}await _repo.AddAsync(new TicketPrice{RouteLineId=m.RouteLineId,Price=m.Price,ValidFrom=m.ValidFrom,ValidTo=m.ValidTo});await Log("Dodavanje cene",m.Price.ToString("N2"));return RedirectToAction(nameof(Prices));}
    public async Task<IActionResult> EditPrice(int id){var x=await _repo.FindAsync<TicketPrice>(id);if(x==null)return NotFound();LoadRoutes();return View(new PriceVm{Id=x.Id,RouteLineId=x.RouteLineId,Price=x.Price,ValidFrom=x.ValidFrom,ValidTo=x.ValidTo});}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> EditPrice(PriceVm m){var x=await _repo.FindAsync<TicketPrice>(m.Id);if(x==null)return NotFound();if(!ModelState.IsValid){LoadRoutes();return View(m);}x.RouteLineId=m.RouteLineId;x.Price=m.Price;x.ValidFrom=m.ValidFrom;x.ValidTo=m.ValidTo;await Log("Izmena cene",m.Price.ToString("N2"));return RedirectToAction(nameof(Prices));}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> DeletePrice(int id){var x=await _repo.FindAsync<TicketPrice>(id);if(x==null)return NotFound();_repo.Remove(x);await Log("Brisanje cene",$"#{id}");return RedirectToAction(nameof(Prices));}

    [HttpGet] public async Task<IActionResult> Reports(ReportFilterVm m){if(m.To<=m.From)m.To=m.From.AddDays(1);var paid=_repo.Tickets.Include(t=>t.Trip)!.ThenInclude(t=>t!.RouteLine)!.ThenInclude(r=>r!.DepartureCity).Include(t=>t.Trip)!.ThenInclude(t=>t!.RouteLine)!.ThenInclude(r=>r!.ArrivalCity).Where(t=>t.CreatedAt>=m.From&&t.CreatedAt<m.To&&(t.Status==TicketStatus.Paid||t.Status==TicketStatus.Confirmed));ViewBag.Revenue=await paid.SumAsync(t=>(decimal?)t.Trip!.Price)??0;ViewBag.Sold=await paid.CountAsync();ViewBag.Popularity=await paid.GroupBy(t=>new{From=t.Trip!.RouteLine!.DepartureCity!.Name,To=t.Trip.RouteLine.ArrivalCity!.Name}).Select(g=>new ReportRow{Label=g.Key.From+" → "+g.Key.To,Count=g.Count(),Amount=g.Sum(x=>x.Trip!.Price)}).OrderByDescending(x=>x.Count).ToListAsync();ViewBag.Occupancy=await _repo.Trips.Include(t=>t.Bus).Include(t=>t.RouteLine)!.ThenInclude(r=>r!.DepartureCity).Include(t=>t.RouteLine)!.ThenInclude(r=>r!.ArrivalCity).Include(t=>t.Tickets).Where(t=>t.DepartureTime>=m.From&&t.DepartureTime<m.To).ToListAsync();return View(m);}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> UpdateRules(SystemRule m){var x=await _repo.SystemRules.FirstOrDefaultAsync();if(x==null)await _repo.AddAsync(m);else{x.CancellationDeadlineHours=m.CancellationDeadlineHours;x.MaxActiveReservationsPerUser=m.MaxActiveReservationsPerUser;x.ReservationExpiryMinutes=m.ReservationExpiryMinutes;}await Log("Izmena pravila sistema","Administrator je izmenio pravila.");return RedirectToAction(nameof(Dashboard));}

    private void LoadUserLists(){ViewBag.Roles=new SelectList(new[]{"Passenger","Operator","Admin"});ViewBag.Carriers=new SelectList(_repo.Carriers.OrderBy(c=>c.Name),"Id","Name");}
    private void LoadRoutes(){var r=_repo.RouteLines.Include(x=>x.DepartureCity).Include(x=>x.ArrivalCity).Select(x=>new{x.Id,Name=x.DepartureCity!.Name+" → "+x.ArrivalCity!.Name}).ToList();ViewBag.Routes=new SelectList(r,"Id","Name");}
    private async Task Log(string action,string details){await _repo.AddAsync(new ActivityLog{UserName=User.Identity?.Name,Action=action,Details=details});await _repo.SaveChangesAsync();}
}
public class ReportRow{public string Label{get;set;}="";public int Count{get;set;}public decimal Amount{get;set;}}
