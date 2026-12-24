using AutobuskeKarte.Data;
using AutobuskeKarte.Models;
using Microsoft.EntityFrameworkCore;

namespace AutobuskeKarte.Services;

public class ReservationService : IReservationService
{
    private readonly ApplicationDbContext _db;

    public ReservationService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task ExpireOldReservationsAsync()
    {
        var now = DateTime.Now;

        var expiredTickets = await _db.Tickets
            .Where(ticket => ticket.Status == TicketStatus.Reserved && ticket.ExpiresAt < now)
            .ToListAsync();

        foreach (var ticket in expiredTickets)
        {
            ticket.Status = TicketStatus.Expired;
        }

        await _db.SaveChangesAsync();
    }

    public async Task<(bool Ok, string Message, Ticket? Ticket)> ReserveAsync(
        int tripId,
        int seatNumber,
        string userId,
        string fullName,
        string document,
        string userName)
    {
        await ExpireOldReservationsAsync();

        var trip = await _db.Trips
            .Include(item => item.Bus)
            .FirstOrDefaultAsync(item => item.Id == tripId && item.IsActive);

        if (trip == null)
        {
            return (false, "Polazak nije pronađen.", null);
        }

        if (trip.Bus == null || seatNumber < 1 || seatNumber > trip.Bus.SeatCount)
        {
            return (false, "Neispravan broj sedišta.", null);
        }

        var isSeatTaken = await _db.Tickets.AnyAsync(ticket =>
            ticket.TripId == tripId &&
            ticket.SeatNumber == seatNumber &&
            ticket.Status != TicketStatus.Cancelled &&
            ticket.Status != TicketStatus.Expired);

        if (isSeatTaken)
        {
            return (false, "Sedište je već zauzeto.", null);
        }

        var rule = await _db.SystemRules.FirstOrDefaultAsync() ?? new SystemRule();

        var activeReservations = await _db.Tickets.CountAsync(ticket =>
            ticket.UserId == userId &&
            (ticket.Status == TicketStatus.Reserved || ticket.Status == TicketStatus.Paid));

        if (activeReservations >= rule.MaxActiveReservationsPerUser)
        {
            return (false, "Dostignut je maksimalan broj aktivnih rezervacija.", null);
        }

        var newTicket = new Ticket
        {
            TripId = tripId,
            UserId = userId,
            PassengerFullName = fullName,
            PassengerDocument = document,
            SeatNumber = seatNumber,
            Status = TicketStatus.Reserved,
            ExpiresAt = DateTime.Now.AddMinutes(rule.ReservationExpiryMinutes)
        };

        _db.Tickets.Add(newTicket);
        _db.ActivityLogs.Add(new ActivityLog
        {
            UserName = userName,
            Action = "Rezervacija",
            Details = $"Karta {newTicket.TicketNumber}, polazak {tripId}, sedište {seatNumber}"
        });

        await _db.SaveChangesAsync();

        return (true, "Rezervacija je uspešno kreirana.", newTicket);
    }

    public async Task<bool> CancelAsync(
        int ticketId,
        string userId,
        bool isAdminOrOperator = false)
    {
        var ticket = await _db.Tickets
            .Include(item => item.Trip)
            .FirstOrDefaultAsync(item => item.Id == ticketId);

        if (ticket == null || (!isAdminOrOperator && ticket.UserId != userId))
        {
            return false;
        }

        var rule = await _db.SystemRules.FirstOrDefaultAsync() ?? new SystemRule();
        var latestCancellationTime = ticket.Trip!.DepartureTime.AddHours(-rule.CancellationDeadlineHours);

        if (!isAdminOrOperator && latestCancellationTime < DateTime.Now)
        {
            return false;
        }

        ticket.Status = TicketStatus.Cancelled;
        ticket.CancelledAt = DateTime.Now;

        _db.ActivityLogs.Add(new ActivityLog
        {
            UserName = userId,
            Action = "Otkazivanje",
            Details = $"Karta {ticket.TicketNumber}"
        });

        await _db.SaveChangesAsync();
        return true;
    }
}
