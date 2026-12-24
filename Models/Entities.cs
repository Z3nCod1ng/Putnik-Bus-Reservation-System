using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutobuskeKarte.Models;

public class Carrier
{
    public int Id { get; set; }

    [Required]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Phone { get; set; }

    public ICollection<Bus> Buses { get; set; } = new List<Bus>();
}

public class City
{
    public int Id { get; set; }

    [Required]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;
}

public class Bus
{
    public int Id { get; set; }

    [Required]
    [StringLength(20)]
    public string RegistrationNumber { get; set; } = string.Empty;

    [Range(1, 80)]
    public int SeatCount { get; set; }

    public int CarrierId { get; set; }
    public Carrier? Carrier { get; set; }
}

public class RouteLine
{
    public int Id { get; set; }

    [Required]
    public int DepartureCityId { get; set; }

    public City? DepartureCity { get; set; }

    [Required]
    public int ArrivalCityId { get; set; }

    public City? ArrivalCity { get; set; }

    [Range(1, 1440)]
    public int DurationMinutes { get; set; }

    public ICollection<Trip> Trips { get; set; } = new List<Trip>();
}

public class TicketPrice
{
    public int Id { get; set; }

    public int RouteLineId { get; set; }
    public RouteLine? RouteLine { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    public DateTime ValidFrom { get; set; } = DateTime.Today;
    public DateTime? ValidTo { get; set; }
}

public class Trip
{
    public int Id { get; set; }

    public int RouteLineId { get; set; }
    public RouteLine? RouteLine { get; set; }

    public int BusId { get; set; }
    public Bus? Bus { get; set; }

    public int CarrierId { get; set; }
    public Carrier? Carrier { get; set; }

    public DateTime DepartureTime { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}

public class Ticket
{
    public int Id { get; set; }

    [Required]
    [StringLength(25)]
    public string TicketNumber { get; set; } = Guid.NewGuid().ToString("N")[..12].ToUpper();

    public int TripId { get; set; }
    public Trip? Trip { get; set; }

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [Required]
    [StringLength(80)]
    public string PassengerFullName { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string PassengerDocument { get; set; } = string.Empty;

    [Range(1, 80)]
    public int SeatNumber { get; set; }

    public TicketStatus Status { get; set; } = TicketStatus.Reserved;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? ExpiresAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? CancelledAt { get; set; }
}

public class SystemRule
{
    public int Id { get; set; }

    [Range(0, 168)]
    public int CancellationDeadlineHours { get; set; } = 2;

    [Range(1, 20)]
    public int MaxActiveReservationsPerUser { get; set; } = 5;

    [Range(5, 1440)]
    public int ReservationExpiryMinutes { get; set; } = 30;
}

public class ActivityLog
{
    public int Id { get; set; }

    [StringLength(80)]
    public string? UserName { get; set; }

    [Required]
    [StringLength(80)]
    public string Action { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Details { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
