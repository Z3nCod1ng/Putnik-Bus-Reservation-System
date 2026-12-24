using AutobuskeKarte.Models;

namespace AutobuskeKarte.Services;

public interface IReservationService
{
    Task<(bool Ok, string Message, Ticket? Ticket)> ReserveAsync(
        int tripId,
        int seatNumber,
        string userId,
        string fullName,
        string document,
        string userName);

    Task<bool> CancelAsync(
        int ticketId,
        string userId,
        bool isAdminOrOperator = false);

    Task ExpireOldReservationsAsync();
}
