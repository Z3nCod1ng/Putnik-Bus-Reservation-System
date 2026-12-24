using System.ComponentModel.DataAnnotations;
using AutobuskeKarte.Models;

namespace AutobuskeKarte.ViewModels;

public class SearchTripVm
{
    [Required] public int DepartureCityId { get; set; }
    [Required] public int ArrivalCityId { get; set; }
    [DataType(DataType.Date)] public DateTime Date { get; set; } = DateTime.Today;
}
public class ReserveTicketVm
{
    public int TripId { get; set; }
    [Range(1,80)] public int SeatNumber { get; set; }
    [Required,StringLength(80)] public string PassengerFullName { get; set; } = string.Empty;
    [Required,StringLength(20)] public string PassengerDocument { get; set; } = string.Empty;
}
public class LoginVm
{
    [Required,EmailAddress] public string Email { get; set; } = string.Empty;
    [Required,DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
}
public class RegisterVm
{
    [Required,StringLength(80)] public string FullName { get; set; } = string.Empty;
    [Required,EmailAddress] public string Email { get; set; } = string.Empty;
    [Required,StringLength(100,MinimumLength=6),DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    [Required,DataType(DataType.Password),Compare(nameof(Password),ErrorMessage="Lozinke se ne podudaraju.")] public string ConfirmPassword { get; set; } = string.Empty;
}
public class BusVm
{
    public int Id { get; set; }
    [Required,StringLength(20)] public string RegistrationNumber { get; set; } = string.Empty;
    [Range(1,80)] public int SeatCount { get; set; } = 50;
    [Required] public int CarrierId { get; set; }
}
public class RouteVm
{
    public int Id { get; set; }
    [Required] public int DepartureCityId { get; set; }
    [Required] public int ArrivalCityId { get; set; }
    [Range(1,1440)] public int DurationMinutes { get; set; } = 120;
}
public class TripVm
{
    public int Id { get; set; }
    [Required] public int RouteLineId { get; set; }
    [Required] public int BusId { get; set; }
    [Required] public int CarrierId { get; set; }
    [Required] public DateTime DepartureTime { get; set; } = DateTime.Today.AddDays(1).AddHours(8);
    [Range(1,100000)] public decimal Price { get; set; } = 1200;
    public bool IsActive { get; set; } = true;
}
public class CarrierVm
{
    public int Id { get; set; }
    [Required,StringLength(80)] public string Name { get; set; } = string.Empty;
    [StringLength(30)] public string? Phone { get; set; }
}
public class CityVm
{
    public int Id { get; set; }
    [Required,StringLength(80)] public string Name { get; set; } = string.Empty;
}
public class PriceVm
{
    public int Id { get; set; }
    [Required] public int RouteLineId { get; set; }
    [Range(1,100000)] public decimal Price { get; set; }
    [DataType(DataType.Date)] public DateTime ValidFrom { get; set; } = DateTime.Today;
    [DataType(DataType.Date)] public DateTime? ValidTo { get; set; }
}
public class AdminUserVm
{
    public string? Id { get; set; }
    [Required,StringLength(80)] public string FullName { get; set; } = string.Empty;
    [Required,EmailAddress] public string Email { get; set; } = string.Empty;
    [DataType(DataType.Password)] public string? Password { get; set; }
    [Required] public string Role { get; set; } = "Passenger";
    public bool IsActive { get; set; } = true;
    public int? CarrierId { get; set; }
}
public class ReportFilterVm
{
    [DataType(DataType.Date)] public DateTime From { get; set; } = DateTime.Today.AddMonths(-1);
    [DataType(DataType.Date)] public DateTime To { get; set; } = DateTime.Today.AddDays(1);
}
// Compatibility aliases for old views/controllers
public class CreateBusVm : BusVm { }
public class CreateRouteVm : RouteVm { }
public class CreateTripVm : TripVm { }
