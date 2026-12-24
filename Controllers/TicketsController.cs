using AutobuskeKarte.Data;
using AutobuskeKarte.Models;
using AutobuskeKarte.Services;
using AutobuskeKarte.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutobuskeKarte.Controllers;

[Authorize]
public class TicketsController : Controller
{
    private readonly IReservationService _reservationService;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public TicketsController(
        IReservationService reservationService,
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        _reservationService = reservationService;
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Reserve(int tripId, int seat = 1)
    {
        await LoadReservationDetailsAsync(tripId);

        return View(new ReserveTicketVm
        {
            TripId = tripId,
            SeatNumber = seat
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reserve(ReserveTicketVm model)
    {
        if (!ModelState.IsValid)
        {
            await LoadReservationDetailsAsync(model.TripId);
            return View(model);
        }

        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return Challenge();
        }

        var result = await _reservationService.ReserveAsync(
            model.TripId,
            model.SeatNumber,
            user.Id,
            model.PassengerFullName,
            model.PassengerDocument,
            User.Identity?.Name ?? user.Email ?? "unknown");

        TempData[result.Ok ? "Success" : "Error"] = result.Message;

        if (result.Ok)
        {
            return RedirectToAction(nameof(Mine));
        }

        await LoadReservationDetailsAsync(model.TripId);
        return View(model);
    }

    public async Task<IActionResult> Mine()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return Challenge();
        }

        var tickets = await _db.Tickets
            .Include(ticket => ticket.Trip)!
                .ThenInclude(trip => trip!.RouteLine)!
                .ThenInclude(route => route!.DepartureCity)
            .Include(ticket => ticket.Trip)!
                .ThenInclude(trip => trip!.RouteLine)!
                .ThenInclude(route => route!.ArrivalCity)
            .Where(ticket => ticket.UserId == user.Id)
            .OrderByDescending(ticket => ticket.CreatedAt)
            .ToListAsync();

        return View(tickets);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(int id)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return Challenge();
        }

        var ticket = await _db.Tickets.FirstOrDefaultAsync(item =>
            item.Id == id &&
            item.UserId == user.Id &&
            item.Status == TicketStatus.Reserved);

        if (ticket == null)
        {
            TempData["Error"] = "Karta nije pronađena ili ne može da se plati.";
            return RedirectToAction(nameof(Mine));
        }

        ticket.Status = TicketStatus.Paid;
        ticket.PaidAt = DateTime.Now;

        _db.ActivityLogs.Add(new ActivityLog
        {
            UserName = User.Identity?.Name,
            Action = "Plaćanje karte",
            Details = $"Karta {ticket.TicketNumber}"
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Karta je označena kao plaćena.";

        return RedirectToAction(nameof(Mine));
    }

    private async Task LoadReservationDetailsAsync(int tripId)
    {
        var trip = await _db.Trips
            .Include(item => item.Bus)
            .Include(item => item.Carrier)
            .Include(item => item.RouteLine)!
                .ThenInclude(route => route!.DepartureCity)
            .Include(item => item.RouteLine)!
                .ThenInclude(route => route!.ArrivalCity)
            .Include(item => item.Tickets)
            .FirstOrDefaultAsync(item => item.Id == tripId);

        ViewBag.Trip = trip;
        ViewBag.TakenSeats = trip?.Tickets
            .Where(ticket => ticket.Status != TicketStatus.Cancelled && ticket.Status != TicketStatus.Expired)
            .Select(ticket => ticket.SeatNumber)
            .ToHashSet() ?? new HashSet<int>();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return Challenge();
        }

        var isCancelled = await _reservationService.CancelAsync(id, user.Id);
        TempData[isCancelled ? "Success" : "Error"] = isCancelled
            ? "Rezervacija je otkazana."
            : "Rezervacija ne može da se otkaže.";

        return RedirectToAction(nameof(Mine));
    }
}
