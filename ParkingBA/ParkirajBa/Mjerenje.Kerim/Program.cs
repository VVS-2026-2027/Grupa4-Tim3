using ParkirajBa.Models;
using ParkirajBa.Repositories;

const int brojParkinga = 200;
const int brojCijena = 2000;
const decimal maksimalnaCijena = 20m;

var generator = new Random(202602);
var parkingi = GenerisiParkinge(generator, brojParkinga);
var cijene = GenerisiCijene(generator, brojCijena, brojParkinga);

var repository = new ParkingRepository(null!, null!);

Console.WriteLine("Benchmark rangiranja parkinga");
Console.WriteLine($"Ulazni podaci: {parkingi.Count} parkinga, {cijene.Count} cijena");
Console.WriteLine($"Maksimalna cijena: {maksimalnaCijena:F2}");
Console.WriteLine();
Console.WriteLine($"{"Verzija",-28} {"Vrijeme",12} {"Alocirano",14}");
Console.WriteLine(new string('-', 62));

const int zagrijavanje = 3;
const int iteracije = 10;
const int serije = 5;

Mjerenje.Ispisi(
    "RangirajParkinge (baseline)",
    () => repository.RangirajParkinge(parkingi, cijene, maksimalnaCijena),
    zagrijavanje, iteracije, serije);

Mjerenje.Ispisi(
    "RangirajParkinge1",
    () => repository.RangirajParkinge1(parkingi, cijene, maksimalnaCijena),
    zagrijavanje, iteracije, serije);

Mjerenje.Ispisi(
    "RangirajParkinge2",
    () => repository.RangirajParkinge2(parkingi, cijene, maksimalnaCijena),
    zagrijavanje, iteracije, serije);

Mjerenje.Ispisi(
    "RangirajParkinge3",
    () => repository.RangirajParkinge3(parkingi, cijene, maksimalnaCijena),
    zagrijavanje, iteracije, serije);

static List<ParkingObject> GenerisiParkinge(Random generator, int broj)
{
    var parkingi = new List<ParkingObject>(broj);

    for (int i = 1; i <= broj; i++)
    {
        var ukupnoMjesta = generator.Next(40, 301);

        parkingi.Add(new ParkingObject
        {
            ID = i,
            name = $"Parking {i:000}",
            address = $"Ulica {generator.Next(1, 120)}, Sarajevo",
            latitude = 43.84 + generator.NextDouble() * 0.08,
            longitude = 18.30 + generator.NextDouble() * 0.10,
            totalSpots = ukupnoMjesta,
            availableSpots = generator.Next(0, ukupnoMjesta + 1),
            hasEVCharger = generator.Next(0, 4) == 0,
            hasCameras = generator.Next(0, 5) != 0,
            isDisabledAccessible = generator.Next(0, 3) != 0,
            isUnderground = generator.Next(0, 2) == 0,
            isApproved = true
        });
    }

    return parkingi;
}

static List<Pricing> GenerisiCijene(Random generator, int broj, int brojParkinga)
{
    var cijene = new List<Pricing>(broj);

    for (int i = 1; i <= broj; i++)
    {
        cijene.Add(new Pricing
        {
            ID = i,
            ParkingObjectID = ((i - 1) % brojParkinga) + 1,
            pricingType = (PricingType)((i - 1) % 5),
            price = 2m + generator.Next(0, 1801) / 100m,
            validFrom = DateTime.UtcNow.Date,
            validTo = DateTime.UtcNow.Date.AddYears(1)
        });
    }

    return cijene;
}
