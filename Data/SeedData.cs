using AutobuskeKarte.Models;
using Microsoft.AspNetCore.Identity;

namespace AutobuskeKarte.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var db = serviceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();

        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in new[] { "Admin", "Operator", "Passenger" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        // Use an explicitly supplied password for local demo data only.
        var demoPassword = Environment.GetEnvironmentVariable("PUTNIK_DEMO_PASSWORD");
        if (string.IsNullOrWhiteSpace(demoPassword))
            throw new InvalidOperationException("Set PUTNIK_DEMO_PASSWORD before starting this local demo.");

        var admin = await CreateUserAsync(userManager, "admin@example.test", demoPassword, "Admin", "Demo admin");
        var operatorLasta = await CreateUserAsync(userManager, "operator@example.test", demoPassword, "Operator", "Demo operator");
        var operatorBlue = await CreateUserAsync(userManager, "operator2@example.test", demoPassword, "Operator", "Demo operator2");

        var passengers = new[]
        {
            await CreateUserAsync(userManager, "putnik@example.test", demoPassword, "Passenger", "Demo putnik"),
            await CreateUserAsync(userManager, "ana@example.test", demoPassword, "Passenger", "Demo ana"),
            await CreateUserAsync(userManager, "petar@example.test", demoPassword, "Passenger", "Demo petar"),
            await CreateUserAsync(userManager, "milica@example.test", demoPassword, "Passenger", "Demo milica"),
            await CreateUserAsync(userManager, "nikola@example.test", demoPassword, "Passenger", "Demo nikola")
        };

        if (db.Cities.Any())
        {
            return;
        }

        var cityNames = new[]
        {
            "Beograd", "Novi Sad", "Niš", "Subotica", "Kragujevac",
            "Zlatibor", "Čačak", "Kraljevo", "Užice", "Vršac"
        };

        var cities = cityNames
            .Select(name => new City { Name = name })
            .ToList();

        db.Cities.AddRange(cities);
        await db.SaveChangesAsync();

        var cityByName = cities.ToDictionary(city => city.Name);

        var carriers = new[]
        {
            new Carrier { Name = "Lasta" },
            new Carrier { Name = "Niš-ekspres" },
            new Carrier { Name = "Severtrans" },
            new Carrier { Name = "Autoprevoz Čačak" },
            new Carrier { Name = "Gaga Turs" }
        };

        db.Carriers.AddRange(carriers);
        await db.SaveChangesAsync();

        operatorLasta.CarrierId = carriers[0].Id;
        operatorBlue.CarrierId = carriers[1].Id;
        operatorLasta.IsActive = true;
        operatorBlue.IsActive = true;
        admin.IsActive = true;
        await userManager.UpdateAsync(operatorLasta);
        await userManager.UpdateAsync(operatorBlue);
        await userManager.UpdateAsync(admin);

        var buses = new List<Bus>();
        var registrations = new[]
        {
            "DEMO-BG-1234-AA", "DEMO-BG-7777-ZZ", "DEMO-BG-2026-BS",
            "DEMO-NS-2026-BL", "DEMO-NS-8899-TR", "DEMO-NS-4411-DV",
            "DEMO-NI-3300-NI", "DEMO-NI-9090-BL", "DEMO-KG-2222-MP",
            "DEMO-KG-5555-MP", "DEMO-SU-1313-SU", "DEMO-UE-7812-ZL",
            "DEMO-CA-6677-CA", "DEMO-KV-1010-KV", "DEMO-VR-7890-VR"
        };

        for (var i = 0; i < registrations.Length; i++)
        {
            buses.Add(new Bus
            {
                RegistrationNumber = registrations[i],
                SeatCount = i % 3 == 0 ? 50 : i % 3 == 1 ? 48 : 44,
                CarrierId = carriers[i % carriers.Length].Id
            });
        }

        db.Buses.AddRange(buses);
        await db.SaveChangesAsync();

        var routeDefinitions = new[]
        {
            ("Beograd", "Novi Sad", 90, 1200m),
            ("Novi Sad", "Beograd", 90, 1200m),
            ("Beograd", "Niš", 185, 2300m),
            ("Niš", "Beograd", 185, 2300m),
            ("Beograd", "Subotica", 170, 2100m),
            ("Subotica", "Beograd", 170, 2100m),
            ("Beograd", "Kragujevac", 120, 1350m),
            ("Kragujevac", "Beograd", 120, 1350m),
            ("Beograd", "Zlatibor", 220, 2700m),
            ("Zlatibor", "Beograd", 220, 2700m),
            ("Novi Sad", "Subotica", 75, 900m),
            ("Subotica", "Novi Sad", 75, 900m),
            ("Novi Sad", "Niš", 260, 2800m),
            ("Niš", "Novi Sad", 260, 2800m),
            ("Kragujevac", "Niš", 95, 1100m),
            ("Niš", "Kragujevac", 95, 1100m),
            ("Čačak", "Beograd", 140, 1550m),
            ("Beograd", "Čačak", 140, 1550m),
            ("Kraljevo", "Beograd", 175, 1900m),
            ("Beograd", "Kraljevo", 175, 1900m),
            ("Užice", "Beograd", 205, 2400m),
            ("Beograd", "Užice", 205, 2400m),
            ("Vršac", "Beograd", 105, 1250m),
            ("Beograd", "Vršac", 105, 1250m),
            ("Čačak", "Zlatibor", 95, 1250m)
        };

        var routes = routeDefinitions
            .Select(route => new RouteLine
            {
                DepartureCityId = cityByName[route.Item1].Id,
                ArrivalCityId = cityByName[route.Item2].Id,
                DurationMinutes = route.Item3
            })
            .ToList();

        db.RouteLines.AddRange(routes);
        await db.SaveChangesAsync();

        var prices = routes
            .Select((route, index) => new TicketPrice
            {
                RouteLineId = route.Id,
                Price = routeDefinitions[index].Item4,
                ValidFrom = DateTime.Today.AddMonths(-1)
            })
            .ToList();

        db.TicketPrices.AddRange(prices);

        var trips = new List<Trip>();
        var baseDate = DateTime.Today.AddDays(1);
        var departureHours = new[] { 6, 7, 8, 9, 10, 11, 13, 14, 16, 17, 19, 21 };

        for (var i = 0; i < 40; i++)
        {
            var routeIndex = i % routes.Count;
            var bus = buses[i % buses.Count];
            var hour = departureHours[i % departureHours.Length];

            trips.Add(new Trip
            {
                RouteLineId = routes[routeIndex].Id,
                BusId = bus.Id,
                CarrierId = bus.CarrierId,
                DepartureTime = baseDate.AddDays(i / 8).AddHours(hour).AddMinutes(i % 2 == 0 ? 0 : 30),
                Price = routeDefinitions[routeIndex].Item4,
                IsActive = true
            });
        }

        db.Trips.AddRange(trips);

        db.SystemRules.Add(new SystemRule
        {
            CancellationDeadlineHours = 2,
            MaxActiveReservationsPerUser = 5,
            ReservationExpiryMinutes = 30
        });

        await db.SaveChangesAsync();

        var passengerNames = new[]
        {
            "Demo Passenger 01", "Demo Passenger 02", "Demo Passenger 03", "Demo Passenger 04", "Demo Passenger 05", "Demo Passenger 06", "Demo Passenger 07", "Demo Passenger 08", "Demo Passenger 09", "Demo Passenger 10", "Demo Passenger 11", "Demo Passenger 12", "Demo Passenger 13", "Demo Passenger 14", "Demo Passenger 15"
        };

        var statuses = new[]
        {
            TicketStatus.Reserved,
            TicketStatus.Paid,
            TicketStatus.Confirmed,
            TicketStatus.Cancelled,
            TicketStatus.Expired
        };

        var tickets = new List<Ticket>();
        var ticketCounter = 1000;

        for (var tripIndex = 0; tripIndex < trips.Count; tripIndex++)
        {
            var trip = trips[tripIndex];
            var ticketsForTrip = tripIndex % 4 == 0 ? 5 : tripIndex % 4 == 1 ? 4 : 3;

            for (var seatIndex = 1; seatIndex <= ticketsForTrip; seatIndex++)
            {
                var status = statuses[(tripIndex + seatIndex) % statuses.Length];
                var passengerIndex = (tripIndex + seatIndex) % passengerNames.Length;
                var user = passengers[passengerIndex % passengers.Length];
                var createdAt = DateTime.Now.AddDays(-((tripIndex % 6) + 1)).AddHours(-seatIndex);

                tickets.Add(new Ticket
                {
                    TicketNumber = $"BUS-{DateTime.Today:yyyyMMdd}-{ticketCounter++}",
                    TripId = trip.Id,
                    UserId = user.Id,
                    PassengerFullName = passengerNames[passengerIndex],
                    PassengerDocument = $"DEMO-DOC-{ticketCounter}",
                    SeatNumber = seatIndex + (tripIndex % 10),
                    Status = status,
                    CreatedAt = createdAt,
                    ExpiresAt = status == TicketStatus.Reserved
                        ? DateTime.Now.AddMinutes(30 + seatIndex * 5)
                        : status == TicketStatus.Expired
                            ? DateTime.Now.AddHours(-2)
                            : null,
                    PaidAt = status is TicketStatus.Paid or TicketStatus.Confirmed
                        ? createdAt.AddMinutes(15)
                        : null,
                    CancelledAt = status == TicketStatus.Cancelled
                        ? createdAt.AddHours(1)
                        : null
                });
            }
        }

        db.Tickets.AddRange(tickets);

        db.ActivityLogs.AddRange(
            new ActivityLog { UserName = admin.Email, Action = "Kreiranje sistema", Details = "Administrator je inicijalizovao podatke za aplikaciju." },
            new ActivityLog { UserName = operatorLasta.Email, Action = "Dodavanje polazaka", Details = "Kreirani demo polasci za Lasta." },
            new ActivityLog { UserName = operatorBlue.Email, Action = "Dodavanje polazaka", Details = "Kreirani demo polasci za Niš-ekspres." },
            new ActivityLog { UserName = passengers[0].Email, Action = "Rezervacija", Details = "Rezervisana karta za Beograd → Novi Sad." },
            new ActivityLog { UserName = passengers[1].Email, Action = "Plaćanje karte", Details = "Plaćena karta za Novi Sad → Beograd." },
            new ActivityLog { UserName = passengers[2].Email, Action = "Otkazivanje", Details = "Otkazana rezervacija pre isteka roka." },
            new ActivityLog { UserName = admin.Email, Action = "Podešavanje pravila", Details = "Rok otkazivanja: 2h, maksimalno 5 aktivnih rezervacija." });

        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string role,
        string fullName)
    {
        var existingUser = await userManager.FindByEmailAsync(email);

        if (existingUser != null)
        {
            if (!await userManager.IsInRoleAsync(existingUser, role))
            {
                await userManager.AddToRoleAsync(existingUser, role);
            }

            return existingUser;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Greška pri kreiranju korisnika {email}: {errors}");
        }

        await userManager.AddToRoleAsync(user, role);

        return user;
    }
}
