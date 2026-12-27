using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Moq;
using ParkirajBa.Data;
using ParkirajBa.Models;
using ParkirajBa.Repositories;
using ParkirajBa.Services;

namespace TestProjectTask2;

[TestClass]
public sealed class ParkingRepositoryRangiranjeTests
{
    private ApplicationDbContext _database = null!;
    private ParkingRepository _repository = null!;

    [TestInitialize]
    public void Initialize()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _database = new ApplicationDbContext(options);

        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(e => e.WebRootPath).Returns(Path.GetTempPath());
        _repository = new ParkingRepository(_database, new ImageService(environment.Object));
    }

    [TestCleanup]
    public void Cleanup()
    {
        _database.Dispose();
    }

    // White box metoda: obuhvat petlji
    // Slučaj: obje liste su prazne, pa vanjska petlja ima nula prolaza
    [TestMethod]
    public void RangirajParkinge_TC01_PraznaLista_VracaPraznuListu()
    {
        var rezultat = Rangiraj([], [], 10);

        Assert.AreEqual(0, rezultat.Count);
    }

    // White box metoda: obuhvat puteva
    // Slučaj: Max cijena 10 KM, parking A ima 4 KM i 30/100 slobodnih mjesta, parking B 6 KM, 90/100 i kamere
    [TestMethod]
    public void RangirajParkinge_TC02_CijenaSlobodnaMjestaIKamere_ParkingBJePrvi()
    {
        var parkingA = Parking(1, "Parking A", 100, 30);
        var parkingB = Parking(2, "Parking B", 100, 90, hasCameras: true);
        var cijene = new List<Pricing>
        {
            Price(1, 4),
            Price(2, 6)
        };

        var rezultat = Rangiraj(new List<ParkingObject> { parkingA, parkingB }, cijene, 10);

        Assert.AreEqual(2, rezultat.Count);
        Assert.AreEqual(2, rezultat[0].ID);
        Assert.AreEqual(1, rezultat[1].ID);
    }

    // White box metoda: obuhvat grana/odluka
    // Slučaj: parking nema cijenu, nema slobodnih mjesta i nema dodatnih pogodnosti
    [TestMethod]
    public void RangirajParkinge_TC03_BezCijeneIPogodnosti_VracaParkingSaNulaBodova()
    {
        var parking = Parking(3, "Bez cijene", 0, 0);
        var referentniParking = Parking(30, "Referentni parking", 10, 10);

        var rezultat = Rangiraj(new List<ParkingObject> { parking, referentniParking }, [], 10);

        CollectionAssert.AreEqual(new[] { 30, 3 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: MCDC
    // Slučaj: maksimalna cijena je nula, pa se bodovi za cijenu ne računaju
    [TestMethod]
    public void RangirajParkinge_TC04_MaksimalnaCijenaNula_NeDodajeBodoveZaCijenu()
    {
        var parking = Parking(4, "Nulta maksimalna cijena", 10, 5);
        var referentniParking = Parking(40, "Referentni parking", 10, 10);
        var cijene = new List<Pricing> { Price(4, 1) };

        var rezultat = Rangiraj(new List<ParkingObject> { parking, referentniParking }, cijene, 0);

        CollectionAssert.AreEqual(new[] { 40, 4 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: MCDC
    // Slučaj: cijena je jednaka maksimalnoj cijeni, pa dobija nula bodova za cijenu
    [TestMethod]
    public void RangirajParkinge_TC05_CijenaJednakaMaksimalnoj_NeDodajeCjenovneBodove()
    {
        var parking = Parking(5, "Jednaka cijena", 10, 5);
        var referentniParking = Parking(50, "Referentni parking", 10, 10);
        var cijene = new List<Pricing> { Price(5, 10) };

        var rezultat = Rangiraj(new List<ParkingObject> { parking, referentniParking }, cijene, 10);

        CollectionAssert.AreEqual(new[] { 50, 5 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: obuhvat petlji
    // Slučaj: unutrašnja petlja ima dva prolaza, a druga cijena je niža od prve
    [TestMethod]
    public void RangirajParkinge_TC06_DrugaCijenaJeNiza_KoristiNajnizuCijenu()
    {
        var parking = Parking(6, "Dvije cijene", 10, 0);
        var cijene = new List<Pricing>
        {
            Price(6, 8),
            Price(6, 2)
        };

        var referentniParking = Parking(60, "Referentni parking", 10, 0);
        var rezultat = Rangiraj(new List<ParkingObject> { parking, referentniParking }, cijene, 10);

        CollectionAssert.AreEqual(new[] { 6, 60 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: obuhvat grana/odluka
    // Slučaj: totalSpots je null, pa se preskače bodovanje slobodnih mjesta
    [TestMethod]
    public void RangirajParkinge_TC07_TotalSpotsNull_NeDodajeBodoveZaMjesta()
    {
        var parking = Parking(7, "Nepoznat kapacitet", null, 5);
        var referentniParking = Parking(70, "Referentni parking", 10, 1);

        var rezultat = Rangiraj(new List<ParkingObject> { parking, referentniParking }, new List<Pricing>(), 10);

        CollectionAssert.AreEqual(new[] { 70, 7 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: obuhvat uslova
    // Slučaj: totalSpots je nula, pa se preskače bodovanje slobodnih mjesta
    [TestMethod]
    public void RangirajParkinge_TC08_TotalSpotsNula_NeDodajeBodoveZaMjesta()
    {
        var parking = Parking(8, "Nulti kapacitet", 0, 5);
        var referentniParking = Parking(80, "Referentni parking", 10, 1);

        var rezultat = Rangiraj(new List<ParkingObject> { parking, referentniParking }, new List<Pricing>(), 10);

        CollectionAssert.AreEqual(new[] { 80, 8 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: obuhvat grana/odluka
    // Slučaj: broj slobodnih mjesta je negativan i ograničava se na nulu
    [TestMethod]
    public void RangirajParkinge_TC09_NegativnaSlobodnaMjesta_OgranicavaNaNulu()
    {
        var parking = Parking(9, "Negativna mjesta", 100, -5);

        var referentniParking = Parking(90, "Referentni parking", 10, 1);
        var rezultat = Rangiraj(new List<ParkingObject> { parking, referentniParking }, new List<Pricing>(), 10);

        CollectionAssert.AreEqual(new[] { 90, 9 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: obuhvat grana/odluka
    // Slučaj: slobodna mjesta su veća od totalSpots i ograničavaju se na totalSpots
    [TestMethod]
    public void RangirajParkinge_TC10_PrevelikBrojSlobodnihMjesta_OgranicavaNaTotalSpots()
    {
        var parking = Parking(10, "Previše mjesta", 100, 150);

        var referentniParking = Parking(100, "Referentni parking", 100, 0);
        var rezultat = Rangiraj(new List<ParkingObject> { parking, referentniParking }, new List<Pricing>(), 10);

        CollectionAssert.AreEqual(new[] { 10, 100 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: MCDC
    // Slučaj: punjač, kamere i pristup su uključeni pojedinačno na različitim parkingima
    [TestMethod]
    public void RangirajParkinge_TC11_PojedinacnePogodnosti_DodajePoPetBodova()
    {
        var punjac = Parking(11, "Punjač", 100, 0, hasEVCharger: true);
        var kamere = Parking(12, "Kamere", 100, 0, hasCameras: true);
        var pristup = Parking(13, "Pristup", 100, 0, isDisabledAccessible: true);

        var rezultat = Rangiraj(new List<ParkingObject> { pristup, kamere, punjac }, new List<Pricing>(), 10);

        CollectionAssert.AreEqual(new[] { 11, 12, 13 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: obuhvat iskaza/linija
    // Slučaj: jedan parking ima punjač, kamere i pristup za osobe s invaliditetom
    [TestMethod]
    public void RangirajParkinge_TC12_SvePogodnostiZajedno_DodajePetnaestBodova()
    {
        var parking = Parking(14, "Sve pogodnosti", 100, 0,
            hasEVCharger: true, hasCameras: true, isDisabledAccessible: true);

        var referentniParking = Parking(140, "Bez pogodnosti", 100, 0);
        var rezultat = Rangiraj(new List<ParkingObject> { referentniParking, parking }, new List<Pricing>(), 10);

        CollectionAssert.AreEqual(new[] { 14, 140 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: obuhvat grana/odluka
    // Slučaj: dva parkinga imaju isti broj bodova, pa se koriste ID-evi kao drugi kriterij
    [TestMethod]
    public void RangirajParkinge_TC13_IstiBrojBodova_SortiraPoIDU()
    {
        var parkingSaVecimId = Parking(20, "Drugi ID", 100, 50);
        var parkingSaManjimId = Parking(15, "Prvi ID", 100, 50);

        var rezultat = Rangiraj(
            new List<ParkingObject> { parkingSaVecimId, parkingSaManjimId },
            new List<Pricing>(),
            10);

        CollectionAssert.AreEqual(new[] { 15, 20 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: obuhvat petlji
    // Slučaj: vanjska petlja ima dva prolaza, a unutrašnja petlja više od jednog prolaza
    [TestMethod]
    public void RangirajParkinge_TC14_ViseParkingaiCijena_ObjePetljeImajuViseProlaza()
    {
        var prvi = Parking(21, "Prvi", 10, 5);
        var drugi = Parking(22, "Drugi", 10, 6);
        var cijene = new List<Pricing>
        {
            Price(21, 9),
            Price(21, 8),
            Price(22, 7),
            Price(22, 6)
        };

        var rezultat = Rangiraj(new List<ParkingObject> { prvi, drugi }, cijene, 10);

        Assert.AreEqual(2, rezultat.Count);
        Assert.AreEqual(22, rezultat[0].ID);
    }

    // White box metoda: MCDC
    // Slučaj: negativna maksimalna cijena uz postojeću cijenu i aktivnu pogodnost
    [TestMethod]
    public void RangirajParkinge_TC15_NegativnaMaksimalnaCijena_NeDodajeCjenovneBodove()
    {
        var parking = Parking(23, "Negativni filter", 10, 0, hasCameras: true);
        var cijene = new List<Pricing> { Price(23, -5) };

        var referentniParking = Parking(230, "Bez pogodnosti", 10, 0);
        var rezultat = Rangiraj(new List<ParkingObject> { referentniParking, parking }, cijene, -1);

        CollectionAssert.AreEqual(new[] { 23, 230 }, rezultat.Select(p => p.ID).ToArray());
    }

    // White box metoda: obuhvat puteva
    // Slučaj: najniža cijena, slobodna mjesta i sve pogodnosti zajedno daju najviši rezultat
    [TestMethod]
    public void RangirajParkinge_TC16_SviBodoviZajedno_VracaNajboljiParkingPrvi()
    {
        var parking = Parking(24, "Najbolji", 100, 100,
            hasEVCharger: true, hasCameras: true, isDisabledAccessible: true);
        var cijene = new List<Pricing> { Price(24, 0) };

        var rezultat = Rangiraj(new List<ParkingObject> { parking }, cijene, 10);

        Assert.AreEqual(24, rezultat[0].ID);
    }

    // White box metoda: obuhvat puteva
    // Slučaj: sve četiri implementacije rangiraju isti skup parkinga sa više cijena i jednakim bodovima
    [TestMethod]
    public void RangirajParkinge_CodeTuning_RangiranjeJeIdenticnoBaselineu()
    {
        var parkingi = new List<ParkingObject>
        {
            Parking(31, "Prvi", 100, 50, hasEVCharger: true),
            Parking(12, "Drugi", 100, 50, hasCameras: true),
            Parking(27, "Treći", 100, 100),
            Parking(44, "Četvrti", null, -1, isDisabledAccessible: true)
        };
        var cijene = new List<Pricing>
        {
            Price(31, 8),
            Price(31, 4),
            Price(12, 6),
            Price(27, 10)
        };

        var baseline = Rangiraj(parkingi, cijene, 10).Select(p => p.ID).ToArray();
        var prvaOptimizacija = _repository.RangirajParkinge1(parkingi, cijene, 10)
            .Select(p => p.ID).ToArray();
        var drugaOptimizacija = _repository.RangirajParkinge2(parkingi, cijene, 10)
            .Select(p => p.ID).ToArray();
        var trecaOptimizacija = _repository.RangirajParkinge3(parkingi, cijene, 10)
            .Select(p => p.ID).ToArray();
        var refaktorisanaVerzija = _repository.RangirajParkinge(parkingi, cijene, 10)
            .Select(p => p.ID).ToArray();

        CollectionAssert.AreEqual(baseline, prvaOptimizacija);
        CollectionAssert.AreEqual(baseline, drugaOptimizacija);
        CollectionAssert.AreEqual(baseline, trecaOptimizacija);
        CollectionAssert.AreEqual(baseline, refaktorisanaVerzija);
    }

    // White box metoda: obuhvat petlji
    // Slučaj: prazni ulazi daju isti prazan rezultat u baselineu i svim optimizacijama
    [TestMethod]
    public void RangirajParkinge_CodeTuning_PrazniUlaziDajuIstiRezultat()
    {
        var parkingi = new List<ParkingObject>();
        var cijene = new List<Pricing>();

        var baseline = Rangiraj(parkingi, cijene, 10).Select(p => p.ID).ToArray();
        var prvaOptimizacija = _repository.RangirajParkinge1(parkingi, cijene, 10)
            .Select(p => p.ID).ToArray();
        var drugaOptimizacija = _repository.RangirajParkinge2(parkingi, cijene, 10)
            .Select(p => p.ID).ToArray();
        var trecaOptimizacija = _repository.RangirajParkinge3(parkingi, cijene, 10)
            .Select(p => p.ID).ToArray();
        var refaktorisanaVerzija = _repository.RangirajParkinge(parkingi, cijene, 10)
            .Select(p => p.ID).ToArray();

        CollectionAssert.AreEqual(baseline, prvaOptimizacija);
        CollectionAssert.AreEqual(baseline, drugaOptimizacija);
        CollectionAssert.AreEqual(baseline, trecaOptimizacija);
        CollectionAssert.AreEqual(baseline, refaktorisanaVerzija);
    }

    [TestMethod]
    public void RangirajParkinge_NullListaParkinga_VracaPraznuListu()
    {
        var rezultat = _repository.RangirajParkinge(null, new List<Pricing>(), 10);

        Assert.AreEqual(0, rezultat.Count);
    }

    private List<ParkingObject> Rangiraj(
        List<ParkingObject> parkingi,
        List<Pricing> cijene,
        decimal maksimalnaCijena)
    {
        return _repository.RangirajParkinge(parkingi, cijene, maksimalnaCijena);
    }

    private static ParkingObject Parking(
        int id,
        string name,
        int? totalSpots,
        int availableSpots,
        bool hasEVCharger = false,
        bool hasCameras = false,
        bool isDisabledAccessible = false)
    {
        return new ParkingObject
        {
            ID = id,
            name = name,
            totalSpots = totalSpots,
            availableSpots = availableSpots,
            hasEVCharger = hasEVCharger,
            hasCameras = hasCameras,
            isDisabledAccessible = isDisabledAccessible
        };
    }

    private static Pricing Price(int parkingId, decimal price)
    {
        return new Pricing
        {
            ParkingObjectID = parkingId,
            price = price,
            pricingType = PricingType.Hourly
        };
    }

}
