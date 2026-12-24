using AutobuskeKarte.Models;

namespace AutobuskeKarte.Repositories;

public interface IApplicationRepository
{
    IQueryable<City> Cities { get; }
    IQueryable<Carrier> Carriers { get; }
    IQueryable<Bus> Buses { get; }
    IQueryable<RouteLine> RouteLines { get; }
    IQueryable<Trip> Trips { get; }
    IQueryable<Ticket> Tickets { get; }
    IQueryable<TicketPrice> TicketPrices { get; }
    IQueryable<SystemRule> SystemRules { get; }
    IQueryable<ActivityLog> ActivityLogs { get; }

    Task<T?> FindAsync<T>(params object[] keyValues) where T : class;
    Task AddAsync<T>(T entity) where T : class;
    void Remove<T>(T entity) where T : class;
    void RemoveRange<T>(IEnumerable<T> entities) where T : class;
    Task<int> SaveChangesAsync();
}
