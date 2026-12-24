using AutobuskeKarte.Data;
using AutobuskeKarte.Models;
using Microsoft.EntityFrameworkCore;

namespace AutobuskeKarte.Services;

public class ExpiredReservationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExpiredReservationBackgroundService> _logger;

    public ExpiredReservationBackgroundService(IServiceScopeFactory scopeFactory, ILogger<ExpiredReservationBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var expired = await db.Tickets.Where(t => t.Status == TicketStatus.Reserved && t.ExpiresAt < DateTime.Now).ToListAsync(stoppingToken);
                if (expired.Count > 0)
                {
                    foreach (var ticket in expired) ticket.Status = TicketStatus.Expired;
                    db.ActivityLogs.Add(new ActivityLog { Action = "Automatski istek rezervacija", Details = $"Oslobođeno je {expired.Count} sedišta." });
                    await db.SaveChangesAsync(stoppingToken);
                }
            }
            catch (Exception ex) { _logger.LogError(ex, "Greška pri proveri isteklih rezervacija."); }
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
