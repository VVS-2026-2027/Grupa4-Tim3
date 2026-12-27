using Microsoft.EntityFrameworkCore;
using ParkirajBa.Data;
using ParkirajBa.Models;
using ParkirajBa.Services;

public static class MjerenjeTarik
{
    public static void Pokreni()
    {
        // 1. Baza u memoriji: jedan parking s 20 satnih cijena
        DbContextOptions<ApplicationDbContext> opcije = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase("mjerenje-tarik")
            .Options;
        using ApplicationDbContext db = new ApplicationDbContext(opcije);

        DateTime dan = new DateTime(2026, 12, 15);
        for (int i = 0; i < 10; i++)
        {
            db.Pricing.Add(new Pricing { ParkingObjectID = 1, pricingType = PricingType.Hourly, price = 3m, validFrom = dan.AddHours(6), validTo = dan.AddHours(22) });
            db.Pricing.Add(new Pricing { ParkingObjectID = 1, pricingType = PricingType.Hourly, price = 2m, validFrom = dan.AddHours(22), validTo = dan.AddHours(6) });
        }
        db.SaveChanges();

        // 2. Karta koja je istekla prije 72 sata
        Ticket karta = new Ticket { ApplicationUserId = "korisnik-1", ParkingObjectId = 1, ExpiresAt = dan, EnteredParking = true, AdditionalChargePaid = false };
        DateTime sada = dan.AddHours(72);

        // 3. Servis se pravi jednom, da sačuvane cijene ostanu između poziva
        using OverstayChargeService servis = new OverstayChargeService(null!);   // DetermineCharge ne koristi scope factory

        // 4. Mjerenje, jedan red po verziji
        Mjerenje.Ispisi("DetermineCharge", () => servis.DetermineCharge(karta, db, sada).GetAwaiter().GetResult(), zagrijavanje: 10000, iteracije: 5000);
        Mjerenje.Ispisi("DetermineCharge1", () => servis.DetermineCharge1(karta, db, sada).GetAwaiter().GetResult(), zagrijavanje: 10000, iteracije: 5000);
        Mjerenje.Ispisi("DetermineCharge2", () => servis.DetermineCharge2(karta, db, sada).GetAwaiter().GetResult(), zagrijavanje: 10000, iteracije: 5000);
        Mjerenje.Ispisi("DetermineCharge3", () => servis.DetermineCharge3(karta, db, sada).GetAwaiter().GetResult(), zagrijavanje: 10000, iteracije: 5000);
    }
}
