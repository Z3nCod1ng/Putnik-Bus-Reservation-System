using AutobuskeKarte.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AutobuskeKarte.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Carrier> Carriers => Set<Carrier>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<Bus> Buses => Set<Bus>();
    public DbSet<RouteLine> RouteLines => Set<RouteLine>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketPrice> TicketPrices => Set<TicketPrice>();
    public DbSet<SystemRule> SystemRules => Set<SystemRule>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<RouteLine>()
            .HasOne(route => route.DepartureCity)
            .WithMany()
            .HasForeignKey(route => route.DepartureCityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<RouteLine>()
            .HasOne(route => route.ArrivalCity)
            .WithMany()
            .HasForeignKey(route => route.ArrivalCityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Bus>()
            .HasOne(bus => bus.Carrier)
            .WithMany(carrier => carrier.Buses)
            .HasForeignKey(bus => bus.CarrierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Trip>()
            .HasOne(trip => trip.RouteLine)
            .WithMany(route => route.Trips)
            .HasForeignKey(trip => trip.RouteLineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Trip>()
            .HasOne(trip => trip.Bus)
            .WithMany()
            .HasForeignKey(trip => trip.BusId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Trip>()
            .HasOne(trip => trip.Carrier)
            .WithMany()
            .HasForeignKey(trip => trip.CarrierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<TicketPrice>()
            .HasOne(price => price.RouteLine)
            .WithMany()
            .HasForeignKey(price => price.RouteLineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Ticket>()
            .HasOne(ticket => ticket.Trip)
            .WithMany(trip => trip.Tickets)
            .HasForeignKey(ticket => ticket.TripId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Ticket>()
            .HasOne(ticket => ticket.User)
            .WithMany()
            .HasForeignKey(ticket => ticket.UserId)
            .OnDelete(DeleteBehavior.Restrict);


        builder.Entity<ApplicationUser>()
            .HasOne(user => user.Carrier)
            .WithMany()
            .HasForeignKey(user => user.CarrierId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Ticket>()
            .HasIndex(ticket => new { ticket.TripId, ticket.SeatNumber })
            .IsUnique()
            .HasFilter("[Status] <> 3 AND [Status] <> 5");
    }
}
