using AutobuskeKarte.Data;
using AutobuskeKarte.Models;
using Microsoft.EntityFrameworkCore;

namespace AutobuskeKarte.Repositories;

public class ApplicationRepository : IApplicationRepository
{
    private readonly ApplicationDbContext _db;
    public ApplicationRepository(ApplicationDbContext db) => _db = db;

    public IQueryable<City> Cities => _db.Cities;
    public IQueryable<Carrier> Carriers => _db.Carriers;
    public IQueryable<Bus> Buses => _db.Buses;
    public IQueryable<RouteLine> RouteLines => _db.RouteLines;
    public IQueryable<Trip> Trips => _db.Trips;
    public IQueryable<Ticket> Tickets => _db.Tickets;
    public IQueryable<TicketPrice> TicketPrices => _db.TicketPrices;
    public IQueryable<SystemRule> SystemRules => _db.SystemRules;
    public IQueryable<ActivityLog> ActivityLogs => _db.ActivityLogs;

    public async Task<T?> FindAsync<T>(params object[] keyValues) where T : class =>
        await _db.Set<T>().FindAsync(keyValues);
    public async Task AddAsync<T>(T entity) where T : class => await _db.Set<T>().AddAsync(entity);
    public void Remove<T>(T entity) where T : class => _db.Set<T>().Remove(entity);
    public void RemoveRange<T>(IEnumerable<T> entities) where T : class => _db.Set<T>().RemoveRange(entities);
    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();
}
