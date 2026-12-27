using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using ParkirajBa.Controllers;
using ParkirajBa.Data;
using ParkirajBa.Models;
using ParkirajBa.Repositories;

namespace TestProjectTask2.Controllers;

[TestClass]
[TestCategory("ReportController")]
public sealed class ReportControllerBuildParkingStatsTests
{
    // White box metoda: obuhvat petlji, obuhvat iskaza
    // Slučaj: vanjska foreach petlja se izvrši 0 puta, lista parkinga je prazna (P1: 1-2-24)
    [TestMethod]
    public async Task BuildParkingStats_NemaParkinga_VracaPrazanRezultat()
    {
        var result = await Run(new List<ParkingObject>(), new List<Ticket>());

        Assert.AreEqual(0, result.Count);
    }

    // White box metoda: obuhvat petlji, obuhvat uslova
    // Slučaj: vanjska petlja 1 put, unutrašnja 0 puta; totalSpots = 0 (false grana ternarnog operatora) (P2: 1-2-3-4-18-20-22-23-2-24)
    [TestMethod]
    public async Task BuildParkingStats_ParkingBezKarataIBezMjesta_PopunjenostNula()
    {
        var result = await Run(new List<ParkingObject> { P(1, 0) }, new List<Ticket>());

        var s = Single(result);
        Assert.AreEqual(0, s.TotalTickets);
        Assert.AreEqual(0, s.ActiveTickets);
        Assert.AreEqual(0m, s.TotalRevenue);
        Assert.AreEqual(0.0, s.OccupancyPercent);
        Assert.IsNull(s.TrendPercent);
    }

    // White box metoda: obuhvat grana/odluka, obuhvat uslova
    // Slučaj: totalSpots > 0 (true grana ternarnog operatora), nema aktivnih karata (P3: 1-2-3-4-18-20-21-23-2-24)
    [TestMethod]
    public async Task BuildParkingStats_ParkingBezKarataSaMjestima_PopunjenostNula()
    {
        var result = await Run(new List<ParkingObject> { P(1, 10) }, new List<Ticket>());

        var s = Single(result);
        Assert.AreEqual(0.0, s.OccupancyPercent);
        Assert.AreEqual(0, s.ActiveTickets);
    }

    // White box metoda: MCDC, obuhvat uslova (IsCancelled || !IsPaid)
    // Slučaj: IsCancelled = true samostalno određuje ishod, karta se preskače (P4: ...4-5-4-18...)
    [TestMethod]
    public async Task BuildParkingStats_OtkazanaKarta_JePreskocena()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket> { T(1, 10m, now, cancelled: true) };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(0, s.TotalTickets);
        Assert.AreEqual(0m, s.TotalRevenue);
        Assert.AreEqual(0, s.ActiveTickets);
    }

    // White box metoda: MCDC, obuhvat uslova (IsCancelled || !IsPaid)
    // Slučaj: IsCancelled = false, IsPaid = false samostalno određuje ishod, karta se preskače (P5: ...4-5-6-4-18...)
    [TestMethod]
    public async Task BuildParkingStats_NeplacenaKarta_JePreskocena()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket> { T(1, 10m, now, paid: false) };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(0, s.TotalTickets);
        Assert.AreEqual(0m, s.TotalRevenue);
    }

    // White box metoda: MCDC (IssuedAt <= now), obuhvat uslova
    // Slučaj: IssuedAt je u budućnosti (prvi uslov false), nije ni ovaj ni prošli mjesec (P6: ...7-8-12-15-4...)
    [TestMethod]
    public async Task BuildParkingStats_KartaUBuducnosti_NijeAktivnaINijeUMjesecnomPrihodu()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket> { T(1, 10m, now.AddMonths(1)) };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(1, s.TotalTickets);
        Assert.AreEqual(10m, s.TotalRevenue);
        Assert.AreEqual(0, s.ActiveTickets);
        Assert.AreEqual(0m, s.RevenueThisMonth);
        Assert.AreEqual(0m, s.RevenueLastMonth);
    }

    // White box metoda: obuhvat petlji (unutrašnja petlja tačno 1 put), MCDC (!ExpiresAt.HasValue), obuhvat toka podataka
    // Slučaj: karta bez ExpiresAt izdana ovog mjeseca, aktivna je; prošli mjesec je 0 pa se trend ne računa (P7: ...8-9-11-12-13-14-4...)
    [TestMethod]
    public async Task BuildParkingStats_KartaBezIstekaOvajMjesec_AktivnaBezTrenda()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket> { T(1, 10m, now) };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(1, s.TotalTickets);
        Assert.AreEqual(1, s.ActiveTickets);
        Assert.AreEqual(10m, s.RevenueThisMonth);
        Assert.AreEqual(0m, s.RevenueLastMonth);
        Assert.AreEqual(10.0, s.OccupancyPercent, 0.00001);
        Assert.IsNull(s.TrendPercent);
    }

    // White box metoda: MCDC (ExpiresAt >= now), obuhvat uslova
    // Slučaj: ExpiresAt postoji i nije istekao, karta je aktivna (P7/P8: ...8-9-10-11-12...)
    [TestMethod]
    public async Task BuildParkingStats_KartaSaIstekomUBuducnosti_JeAktivna()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket> { T(1, 10m, now, expiresAt: now.AddHours(1)) };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(1, s.ActiveTickets);
    }

    // White box metoda: MCDC (ExpiresAt >= now), obuhvat uslova
    // Slučaj: ExpiresAt je prošao, karta nije aktivna ali ulazi u prihod (...8-9-10-12...)
    [TestMethod]
    public async Task BuildParkingStats_IstekaKarta_NijeAktivnaAliUlaziUPrihod()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket> { T(1, 10m, now, expiresAt: now.AddTicks(-1)) };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(1, s.TotalTickets);
        Assert.AreEqual(0, s.ActiveTickets);
        Assert.AreEqual(10m, s.RevenueThisMonth);
    }

    // White box metoda: MCDC (Month == now.Month && Year == now.Year), obuhvat uslova
    // Slučaj: isti mjesec, ali prošla godina (Month true, Year false), karta nije u mjesečnom prihodu (P8: ...12-13-15-4...)
    [TestMethod]
    public async Task BuildParkingStats_IstiMjesecProslaGodina_NijeUMjesecnomPrihodu()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket> { T(1, 10m, now.AddYears(-1), expiresAt: now.AddHours(1)) };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(10m, s.TotalRevenue);
        Assert.AreEqual(0m, s.RevenueThisMonth);
        Assert.AreEqual(0m, s.RevenueLastMonth);
        Assert.AreEqual(1, s.ActiveTickets);
    }

    // White box metoda: MCDC (Month == last.Month && Year == last.Year), obuhvat toka podataka
    // Slučaj: karta iz prošlog mjeseca, oba uslova true, računa se trend: (0 - 10) / 10 * 100 = -100 (P9: ...12-15-16-17-4-18-19-20...)
    [TestMethod]
    public async Task BuildParkingStats_KartaProsliMjesec_RacunaTrendMinusStotinu()
    {
        var now = DateTime.Now;
        var issued = now.AddMonths(-1);
        var tickets = new List<Ticket> { T(1, 10m, issued, expiresAt: issued.AddHours(1)) };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(10m, s.RevenueLastMonth);
        Assert.AreEqual(0m, s.RevenueThisMonth);
        Assert.IsNotNull(s.TrendPercent);
        Assert.AreEqual(-100.0, s.TrendPercent!.Value, 0.00001);
    }

    // White box metoda: MCDC (Year == last.Year), obuhvat uslova
    // Slučaj: prošlomjesečni mjesec ali prije godinu dana (Month true, Year false), nema trenda (P10: ...15-16-4...)
    [TestMethod]
    public async Task BuildParkingStats_ProsliMjesecProslaGodina_NijeUPrihoduProslogMjeseca()
    {
        var now = DateTime.Now;
        var issued = now.AddMonths(-1).AddYears(-1);
        var tickets = new List<Ticket> { T(1, 10m, issued, expiresAt: issued.AddHours(1)) };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(10m, s.TotalRevenue);
        Assert.AreEqual(0m, s.RevenueLastMonth);
        Assert.AreEqual(0m, s.RevenueThisMonth);
        Assert.IsNull(s.TrendPercent);
    }

    // White box metoda: MCDC (Month uslovi), obuhvat uslova
    // Slučaj: karta iz drugog mjeseca iste godine (nije ni tekući ni prošli), Month = false u oba uslova (...12-15-4...)
    [TestMethod]
    public async Task BuildParkingStats_DrugiMjesecIstaGodina_UlaziSamoUUkupniPrihod()
    {
        var now = DateTime.Now;
        int otherMonth = now.Month <= 6 ? now.Month + 3 : now.Month - 3;
        var issued = new DateTime(now.Year, otherMonth, 15);
        var tickets = new List<Ticket> { T(1, 10m, issued) };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(1, s.TotalTickets);
        Assert.AreEqual(10m, s.TotalRevenue);
        Assert.AreEqual(0m, s.RevenueThisMonth);
        Assert.AreEqual(0m, s.RevenueLastMonth);
        Assert.IsNull(s.TrendPercent);
    }

    // White box metoda: obuhvat petlji (unutrašnja petlja 2 puta), obuhvat grana, obuhvat toka podataka
    // Slučaj: prošli mjesec > 0, trend raste: (150 - 100) / 100 * 100 = 50 (P11: ...18-19-20...)
    [TestMethod]
    public async Task BuildParkingStats_PrihodRaste_TrendPedesetPosto()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket>
        {
            T(1, 150m, now),
            T(1, 100m, now.AddMonths(-1))
        };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(2, s.TotalTickets);
        Assert.AreEqual(250m, s.TotalRevenue);
        Assert.AreEqual(150m, s.RevenueThisMonth);
        Assert.AreEqual(100m, s.RevenueLastMonth);
        Assert.AreEqual(2, s.ActiveTickets);
        Assert.IsNotNull(s.TrendPercent);
        Assert.AreEqual(50.0, s.TrendPercent!.Value, 0.00001);
    }

    // White box metoda: obuhvat toka podataka (def-use za trendPercent)
    // Slučaj: prihod pada, trend je negativan: (50 - 100) / 100 * 100 = -50
    [TestMethod]
    public async Task BuildParkingStats_PrihodPada_TrendNegativan()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket>
        {
            T(1, 50m, now),
            T(1, 100m, now.AddMonths(-1))
        };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.IsNotNull(s.TrendPercent);
        Assert.AreEqual(-50.0, s.TrendPercent!.Value, 0.00001);
    }

    // White box metoda: obuhvat petlji (vanjska petlja 3 puta, od toga jedan parking bez karata), obuhvat puteva
    // Slučaj: više parkinga, svaki dobija samo svoje karte (P12: povratna grana 23-2)
    [TestMethod]
    public async Task BuildParkingStats_ViseParkinga_RacunaNezavisnoPoParkingu()
    {
        var now = DateTime.Now;
        var parkings = new List<ParkingObject> { P(1, 10), P(2, 20), P(3, 5) };
        var tickets = new List<Ticket>
        {
            T(1, 10m, now),
            T(2, 30m, now),
            T(2, 20m, now)
        };

        var result = await Run(parkings, tickets);

        Assert.AreEqual(3, result.Count);
        Assert.AreEqual(1, result[0].TotalTickets);
        Assert.AreEqual(10m, result[0].TotalRevenue);
        Assert.AreEqual(2, result[1].TotalTickets);
        Assert.AreEqual(50m, result[1].TotalRevenue);
        Assert.AreEqual(0, result[2].TotalTickets);
        Assert.AreEqual(0m, result[2].TotalRevenue);
    }

    // White box metoda: obuhvat petlji (unutrašnja petlja m < n, više prolaza), obuhvat puteva
    // Slučaj: 5 karata (2 važeće ovog mjeseca, 1 otkazana, 1 neplaćena, 1 važeća iz prošlog mjeseca), trend = (30 - 40) / 40 * 100 = -25
    [TestMethod]
    public async Task BuildParkingStats_ViseKarataSaMjesavinom_ZbrajaSamoVazece()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket>
        {
            T(1, 10m, now),
            T(1, 20m, now),
            T(1, 5m, now, cancelled: true),
            T(1, 7m, now, paid: false),
            T(1, 40m, now.AddMonths(-1))
        };

        var result = await Run(new List<ParkingObject> { P(1, 10) }, tickets);

        var s = Single(result);
        Assert.AreEqual(3, s.TotalTickets);
        Assert.AreEqual(70m, s.TotalRevenue);
        Assert.AreEqual(30m, s.RevenueThisMonth);
        Assert.AreEqual(40m, s.RevenueLastMonth);
        Assert.AreEqual(3, s.ActiveTickets);
        Assert.IsNotNull(s.TrendPercent);
        Assert.AreEqual(-25.0, s.TrendPercent!.Value, 0.00001);
    }

    // White box metoda: obuhvat toka podataka (Math.Min kao gornja granica), obuhvat grana
    // Slučaj: aktivnih karata ima više nego mjesta (200%), popunjenost se ograničava na 100
    [TestMethod]
    public async Task BuildParkingStats_VecaPopunjenostOdSto_OgranicenaNaSto()
    {
        var now = DateTime.Now;
        var tickets = new List<Ticket>
        {
            T(1, 10m, now),
            T(1, 10m, now)
        };

        var result = await Run(new List<ParkingObject> { P(1, 1) }, tickets);

        var s = Single(result);
        Assert.AreEqual(2, s.ActiveTickets);
        Assert.AreEqual(100.0, s.OccupancyPercent, 0.00001);
    }

    // White box metoda: obuhvat puteva (regresija nakon code tuninga)
    // Slučaj: verzija 1 (bez ToList) daje isti rezultat kao originalna metoda nad 2000 nasumičnih karata
    [TestMethod]
    public async Task Tuning1_DajeIsteRezultateKaoOriginal()
    {
        await ProvjeriVerziju((controller, parkings) => controller.BuildParkingStats1(parkings));
    }

    private static async Task ProvjeriVerziju(
        Func<ReportController, List<ParkingObject>, Task<List<ParkingStatViewModel>>> verzija)
    {
        var rnd = new Random(12345);
        var now = DateTime.Now;

        var parkings = Enumerable.Range(1, 30).Select(i => P(i, rnd.Next(0, 50))).ToList();
        var tickets = new List<Ticket>();
        for (int i = 0; i < 2000; i++)
        {
            var issued = now.AddDays(rnd.Next(-800, 60)).AddMinutes(rnd.Next(0, 1440));
            DateTime? expires = rnd.Next(3) == 0 ? null : issued.AddHours(rnd.Next(1, 24 * 40));
            tickets.Add(T(rnd.Next(1, 35), rnd.Next(1, 100), issued, expires,
                paid: rnd.Next(5) != 0, cancelled: rnd.Next(7) == 0));
        }

        using var fixture = new Fixture();
        fixture.Repository
            .Setup(repository => repository.GetTicketsByParkingIdsAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(tickets);

        var expected = await fixture.Controller.BuildParkingStatsAsync(parkings);
        var actual = await verzija(fixture.Controller, parkings);

        Assert.AreEqual(expected.Count, actual.Count);
        for (int i = 0; i < expected.Count; i++)
        {
            Assert.AreSame(expected[i].Parking, actual[i].Parking);
            Assert.AreEqual(expected[i].TotalTickets, actual[i].TotalTickets);
            Assert.AreEqual(expected[i].ActiveTickets, actual[i].ActiveTickets);
            Assert.AreEqual(expected[i].TotalRevenue, actual[i].TotalRevenue);
            Assert.AreEqual(expected[i].OccupancyPercent, actual[i].OccupancyPercent);
            Assert.AreEqual(expected[i].RevenueThisMonth, actual[i].RevenueThisMonth);
            Assert.AreEqual(expected[i].RevenueLastMonth, actual[i].RevenueLastMonth);
            Assert.AreEqual(expected[i].TrendPercent, actual[i].TrendPercent);
        }
    }

    // White box metoda: obuhvat puteva (regresija nakon code tuninga)
    // Slučaj: verzija 2 (rječnik) daje isti rezultat kao originalna metoda nad 2000 nasumičnih karata
    [TestMethod]
    public async Task Tuning2_DajeIsteRezultateKaoOriginal()
    {
        await ProvjeriVerziju((controller, parkings) => controller.BuildParkingStats2(parkings));
    }

    // White box metoda: obuhvat puteva (regresija nakon code tuninga)
    // Slučaj: verzija 3 (granice mjeseci) daje isti rezultat kao originalna metoda nad 2000 nasumičnih karata
    [TestMethod]
    public async Task Tuning3_DajeIsteRezultateKaoOriginal()
    {
        await ProvjeriVerziju((controller, parkings) => controller.BuildParkingStats3(parkings));
    }
    // ---------- Pomoćne metode ----------

    private static async Task<List<ParkingStatViewModel>> Run(List<ParkingObject> parkings, List<Ticket> tickets)
    {
        using var fixture = new Fixture();
        fixture.Repository
            .Setup(repository => repository.GetTicketsByParkingIdsAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(tickets);

        return await fixture.Controller.BuildParkingStatsAsync(parkings);
    }

    private static ParkingStatViewModel Single(List<ParkingStatViewModel> result)
    {
        Assert.AreEqual(1, result.Count);
        return result[0];
    }

    private static ParkingObject P(int id, int spots) => new()
    {
        ID = id,
        name = $"Parking {id}",
        address = "Test",
        totalSpots = spots
    };

    private static Ticket T(int parkingId, decimal price, DateTime issuedAt,
        DateTime? expiresAt = null, bool paid = true, bool cancelled = false) => new()
        {
            ParkingObjectId = parkingId,
            Price = price,
            IssuedAt = issuedAt,
            ExpiresAt = expiresAt,
            IsPaid = paid,
            IsCancelled = cancelled
        };

    private sealed class Fixture : IDisposable
    {
        public ApplicationDbContext Database { get; }
        public Mock<IParkingRepository> Repository { get; } = new();
        public ReportController Controller { get; }

        public Fixture()
        {
            Database = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            var store = new Mock<IUserStore<ApplicationUser>>();
            var userManager = new Mock<UserManager<ApplicationUser>>(store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
            Controller = new ReportController(Database, userManager.Object, Repository.Object);
        }

        public void Dispose()
        {
            Controller.Dispose();
            Database.Dispose();
        }
    }
}