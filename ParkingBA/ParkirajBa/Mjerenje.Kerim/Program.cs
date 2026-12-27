using ParkirajBa.Controllers;
using ParkirajBa.Models;
using System.Net.Sockets;

// Podaci za mjerenje: 200 parkinga i 20.000 karata, fiksni seed (ponovljivo)
var rnd = new Random(42);
var now = DateTime.Now;

var parkings = Enumerable.Range(1, 200)
    .Select(i => new ParkingObject { ID = i, name = $"Parking {i}", address = "Test", totalSpots = rnd.Next(10, 200) })
    .ToList();

var tickets = new List<Ticket>(20000);
for (int i = 0; i < 20000; i++)
{
    var issued = now.AddDays(rnd.Next(-90, 5)).AddMinutes(rnd.Next(0, 1440));
    tickets.Add(new Ticket
    {
        ParkingObjectId = rnd.Next(1, 201),
        Price = rnd.Next(1, 100),
        IssuedAt = issued,
        ExpiresAt = rnd.Next(3) == 0 ? null : issued.AddHours(rnd.Next(1, 24 * 40)),
        IsPaid = rnd.Next(5) != 0,
        IsCancelled = rnd.Next(7) == 0
    });
}

// ReportController se pravi s null za bazu i UserManager, jer ih BuildParkingStatsAsync ne koristi
var controller = new ReportController(null!, null!, new FakeParkingRepository(tickets));

Console.WriteLine("Mjerenje: Release mod, bez debuggera. 200 parkinga, 20000 karata.");
Console.WriteLine("Zagrijavanje 100, serija 7, po 1000 iteracija, medijan serija.\n");

Mjerenje.Ispisi("0. Baseline", () => controller.BuildParkingStatsAsync(parkings).GetAwaiter().GetResult());
Mjerenje.Ispisi("1. Bez ToList", () => controller.BuildParkingStats1(parkings).GetAwaiter().GetResult());
Mjerenje.Ispisi("2. Rjecnik", () => controller.BuildParkingStats2(parkings).GetAwaiter().GetResult());
Mjerenje.Ispisi("3. Granice mjeseci", () => controller.BuildParkingStats3(parkings).GetAwaiter().GetResult());
﻿

MjerenjeTarik.Pokreni();
