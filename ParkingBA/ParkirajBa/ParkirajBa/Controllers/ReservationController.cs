using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using ParkirajBa.Data;
using ParkirajBa.Models;
using ParkirajBa.Repositories;

namespace ParkirajBa.Controllers
{
    public record StavkaCijene(DateTime Datum, string Oznaka, decimal Iznos);

    [Authorize]
    public class ReservationController : Controller
    {
        private readonly ApplicationDbContext _database;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IParkingRepository _parkingRepository;
        private readonly IEmailSender _emailSender;

        private const decimal VikendFaktor = 0.8m;
        private const int MjeseciUGodini = 12;
        private const int MinimalniBrojPerioda = 1;
        private const string OznakaSat = "Sat";
        private const string OznakaDan = "Dan";
        private const string OznakaVikend = "Dan (vikend -20%)";
        private const string OznakaMjesec = "Mjesec";
        private const string OznakaGodina = "Godina";


        public ReservationController(
            ApplicationDbContext database,
            UserManager<ApplicationUser> userManager,
            IParkingRepository parkingRepository,
            IEmailSender emailSender)
        {
            _database = database;
            _userManager = userManager;
            _parkingRepository = parkingRepository;
            _emailSender = emailSender;
        }

        // GET: /Reservation/Create?parkingObjectId=1
        [HttpGet]
        public async Task<IActionResult> Create(int parkingObjectId)
        {
            var parking = await _parkingRepository.GetByIdWithPricingsAsync(parkingObjectId);

            if (parking == null)
            {
                ViewBag.Error = "Parking objekat nije pronađen.";
                return RedirectToAction("Objekti", "Home");
            }

            ViewBag.Parking = parking;
            ViewBag.Pricings = await _parkingRepository.GetPricingsByParkingIdAsync(parkingObjectId) ?? new List<Pricing>();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(int parkingObjectId, DateTime? startsAt, DateTime? expiresAt, string? pricingType)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "User");

            var parking = await _parkingRepository.GetByIdWithPricingsAsync(parkingObjectId);
            if (parking == null)
            {
                ViewBag.Error = "Parking objekat nije pronađen.";
                return RedirectToAction("Objekti", "Home");
            }

            if (!startsAt.HasValue)
            {
                ViewBag.Error = "Molimo unesite datum i vrijeme početka rezervacije.";
                ViewBag.Parking = parking;
                ViewBag.Pricings = await _parkingRepository.GetPricingsByParkingIdAsync(parkingObjectId) ?? new List<Pricing>();
                return View();
            }

            if (!expiresAt.HasValue)
            {
                ViewBag.Error = "Molimo unesite datum i vrijeme isteka rezervacije.";
                ViewBag.Parking = parking;
                ViewBag.Pricings = await _parkingRepository.GetPricingsByParkingIdAsync(parkingObjectId) ?? new List<Pricing>();
                return View();
            }

            if (startsAt.Value < DateTime.Now.AddMinutes(-5))
                startsAt = DateTime.Now;

            if (expiresAt.Value <= startsAt.Value)
            {
                ViewBag.Error = "Datum isteka mora biti nakon početka rezervacije.";
                ViewBag.Parking = parking;
                ViewBag.Pricings = await _parkingRepository.GetPricingsByParkingIdAsync(parkingObjectId) ?? new List<Pricing>();
                return View();
            }

            // Provjera maksimalnog trajanja po tipu
            var span = expiresAt.Value - startsAt.Value;
            bool prekracuje = pricingType switch
            {
                "Yearly" => expiresAt.Value > startsAt.Value.AddYears(1),
                "Monthly" => expiresAt.Value > startsAt.Value.AddMonths(3),
                "Daily" => span.TotalDays > 15,
                _ => span.TotalHours > 24  // Hourly (default)
            };
            string maxLabel = pricingType switch
            {
                "Yearly" => "1 godinu",
                "Monthly" => "3 mjeseca",
                "Daily" => "15 dana",
                _ => "24 sata"
            };
            if (prekracuje)
            {
                ViewBag.Error = $"Maksimalno trajanje rezervacije za odabrani tip je {maxLabel}.";
                ViewBag.Parking = parking;
                ViewBag.Pricings = await _parkingRepository.GetPricingsByParkingIdAsync(parkingObjectId) ?? new List<Pricing>();
                return View();
            }

            // resolve pricing type — default to Hourly
            PricingType selectedType = pricingType switch
            {
                "Daily" => PricingType.Daily,
                "Monthly" => PricingType.Monthly,
                "Yearly" => PricingType.Yearly,
                _ => PricingType.Hourly
            };

            var pricing = await _parkingRepository.GetActivePricingAsync(parkingObjectId, selectedType);

            // fallback to Hourly if selected type has no pricing defined
            if (pricing == null && selectedType != PricingType.Hourly)
            {
                pricing = await _parkingRepository.GetActivePricingAsync(parkingObjectId, PricingType.Hourly);
                selectedType = PricingType.Hourly;
            }


            decimal cijena = 0;
            if (pricing != null)
            {
                var rezultat = IzracunajCijenu(startsAt.Value, expiresAt.Value, selectedType, pricing.price);
                cijena = rezultat.UkupnaCijena;
            }


            var rezervacijaData = new
            {
                ApplicationUserId = user.Id,
                ParkingObjectId = parkingObjectId,
                IssuedAt = startsAt.Value.ToString("o"),
                ExpiresAt = expiresAt.Value.ToString("o"),
                Price = cijena
            };

            HttpContext.Session.SetString("PendingReservation",
                System.Text.Json.JsonSerializer.Serialize(rezervacijaData));

            return RedirectToAction("Checkout", "Payment", new { fromSession = true });
        }

        // GET: /Reservation/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "User");

            var ticket = await _parkingRepository.GetTicketByIdAsync(id, user.Id);

            if (ticket == null)
            {
                ViewBag.Error = "Rezervacija nije pronađena.";
                return RedirectToAction("Rezervacije", "Home");
            }

            return View(ticket);
        }
        // GET: /Reservation/Extend/5
        [HttpGet]
        public async Task<IActionResult> Extend(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "User");

            var ticket = await _parkingRepository.GetTicketByIdAsync(id, user.Id);

            if (ticket == null || !ticket.IsPaid || ticket.IsCancelled)
            {
                TempData["Error"] = "Rezervacija nije pronađena ili nije dostupna za produženje.";
                return RedirectToAction("Rezervacije", "Home");
            }

            if (ticket.ExpiresAt.HasValue && ticket.ExpiresAt.Value < DateTime.Now)
            {
                TempData["Error"] = "Nije moguće produžiti isteklu rezervaciju.";
                return RedirectToAction("Details", new { id });
            }

            ViewBag.Ticket = ticket;
            ViewBag.Parking = ticket.ParkingObject;
            ViewBag.Pricings = await _parkingRepository.GetPricingsByParkingIdAsync(ticket.ParkingObjectId) ?? new List<Pricing>();
            return View();
        }

        // POST: /Reservation/Extend
        [HttpPost]
        public async Task<IActionResult> Extend(int id, int extraHours)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "User");

            var ticket = await _parkingRepository.GetTicketByIdAsync(id, user.Id);

            if (ticket == null || !ticket.IsPaid || ticket.IsCancelled)
            {
                TempData["Error"] = "Rezervacija nije pronađena.";
                return RedirectToAction("Rezervacije", "Home");
            }

            if (ticket.ExpiresAt.HasValue && ticket.ExpiresAt.Value < DateTime.Now)
            {
                TempData["Error"] = "Nije moguće produžiti isteklu rezervaciju.";
                return RedirectToAction("Details", new { id });
            }

            if (extraHours < 1 || extraHours > 24)
            {
                TempData["Error"] = "Broj sati mora biti između 1 i 24.";
                return RedirectToAction("Details", new { id });
            }

            var pricing = await _parkingRepository.GetActivePricingAsync(ticket.ParkingObjectId, PricingType.Hourly);
            decimal extraPrice = pricing != null ? pricing.price * extraHours : 0;

            // Produžiti ExpiresAt na postojećem ticketu
            ticket.ExpiresAt = (ticket.ExpiresAt ?? DateTime.Now).AddHours(extraHours);
            ticket.AdditionalCharge = extraPrice;
            ticket.AdditionalChargePaid = false;
            ticket.QrCodeActive = false;
            ticket.OverstayEmailSent = false;

            await _database.SaveChangesAsync();

            return RedirectToAction("Checkout", "Payment", new { ticketId = id, additionalCharge = true });
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "User");

            var ticket = await _parkingRepository.GetTicketByIdAsync(id, user.Id);

            if (ticket == null)
            {
                TempData["Error"] = "Rezervacija nije pronađena.";
                return RedirectToAction("Rezervacije", "Home");
            }

            if (ticket.ExpiresAt.HasValue && ticket.ExpiresAt < DateTime.Now)
            {
                TempData["Error"] = "Nije moguće otkazati isteklu rezervaciju.";
                return RedirectToAction("Details", new { id });
            }

            // Blokiranje otkazivanja ako je ulaz već evidentiran
            if (ticket.EnteredParking)
            {
                TempData["Error"] = "Nije moguće otkazati rezervaciju nakon što je ulazak evidentiran.";
                return RedirectToAction("Details", new { id });
            }

            string parkingName = ticket.ParkingObject?.name ?? "ParkirajBa Parking";
            string vrijediDo = ticket.ExpiresAt.HasValue
                ? ticket.ExpiresAt.Value.ToString("dd.MM.yyyy HH:mm") : "—";
            decimal cijena = ticket.Price;
            string korisnikIme = user.FullName ?? user.Email ?? "Korisnik";

            // Označi kao otkazana umjesto brisanja
            ticket.IsCancelled = true;
            ticket.QrCodeActive = false;

            var parking = await _parkingRepository.GetByIdAsync(ticket.ParkingObjectId);
            if (parking != null && ticket.IsPaid && parking.availableSpots < parking.totalSpots)
                parking.availableSpots++;

            await _database.SaveChangesAsync();

            try
            {
                await _emailSender.SendEmailAsync(
                    user.Email!,
                    "Otkazivanje rezervacije - ParkirajBa",
                    $"<p>Poštovani/a <strong>{korisnikIme}</strong>,</p>" +
                    $"<p>Vaša rezervacija je uspješno otkazana.</p>" +
                    $"<p><strong>Parking:</strong> {parkingName}<br/>" +
                    $"<strong>Iznos:</strong> {cijena:0.00} KM<br/>" +
                    $"<strong>Vrijedio do:</strong> {vrijediDo}</p>" +
                    $"<p>Sredstva će biti vraćena na vašu platnu karticu.</p>" +
                    $"<p>Hvala što koristite ParkirajBa!</p>"
                );
            }
            catch { }

            TempData["Success"] = "Rezervacija je uspješno otkazana.";
            return RedirectToAction("Rezervacije", "Home");
        }

        [NonAction]
        public static (decimal UkupnaCijena, List<StavkaCijene> Stavke) IzracunajCijenu(
            DateTime pocetak, DateTime kraj, PricingType tip, decimal jedinicnaCijena)
        {
            if (kraj <= pocetak || jedinicnaCijena <= 0m)
                return (0m, new List<StavkaCijene>(0));

            return tip switch
            {
                PricingType.Daily => IzracunajDnevneStavke(pocetak, kraj, jedinicnaCijena),
                PricingType.Monthly => IzracunajUniformneStavke(
                    pocetak,
                    Math.Max(MinimalniBrojPerioda, (kraj.Year - pocetak.Year) * MjeseciUGodini + kraj.Month - pocetak.Month),
                    jedinicnaCijena,
                    OznakaMjesec,
                    static (d, i) => d.AddMonths(i)),
                PricingType.Yearly => IzracunajUniformneStavke(
                    pocetak,
                    Math.Max(MinimalniBrojPerioda, kraj.Year - pocetak.Year),
                    jedinicnaCijena,
                    OznakaGodina,
                    static (d, i) => d.AddYears(i)),
                _ => IzracunajUniformneStavke(
                    pocetak,
                    (int)Math.Ceiling((kraj - pocetak).TotalHours),
                    jedinicnaCijena,
                    OznakaSat,
                    static (d, i) => d.AddHours(i))
            };
        }

        private static (decimal UkupnaCijena, List<StavkaCijene> Stavke) IzracunajDnevneStavke(
            DateTime pocetak, DateTime kraj, decimal jedinicnaCijena)
        {
            int dani = (int)Math.Ceiling((kraj - pocetak).TotalDays);
            var stavke = new List<StavkaCijene>(dani);
            decimal vikendCijena = jedinicnaCijena * VikendFaktor;
            decimal ukupno = 0m;

            for (int i = 0; i < dani; i++)
            {
                DateTime dan = pocetak.AddDays(i);
                DayOfWeek danUSedmici = dan.DayOfWeek;
                bool vikend = JeVikend(danUSedmici);
                decimal cijenaDana = vikend ? vikendCijena : jedinicnaCijena;
                string oznaka = vikend ? OznakaVikend : OznakaDan;

                ukupno += cijenaDana;
                stavke.Add(new StavkaCijene(dan, oznaka, cijenaDana));
            }

            return (ukupno, stavke);
        }

        private static (decimal UkupnaCijena, List<StavkaCijene> Stavke) IzracunajUniformneStavke(
            DateTime pocetak,
            int brojPerioda,
            decimal jedinicnaCijena,
            string oznaka,
            Func<DateTime, int, DateTime> pomjeriDatum)
        {
            var stavke = new List<StavkaCijene>(brojPerioda);
            decimal ukupno = jedinicnaCijena * brojPerioda;

            for (int i = 0; i < brojPerioda; i++)
            {
                stavke.Add(new StavkaCijene(pomjeriDatum(pocetak, i), oznaka, jedinicnaCijena));
            }

            return (ukupno, stavke);
        }

        private static bool JeVikend(DayOfWeek dan) =>
            dan == DayOfWeek.Saturday || dan == DayOfWeek.Sunday;

        [NonAction]
        public static (decimal UkupnaCijena, List<StavkaCijene> Stavke) IzracunajCijenu1(
    DateTime pocetak, DateTime kraj, PricingType tip, decimal jedinicnaCijena)
        {
            var stavke = new List<StavkaCijene>();
            decimal ukupno = 0m;

            if (kraj <= pocetak || jedinicnaCijena <= 0m)
                return (ukupno, stavke);

            if (tip == PricingType.Daily)
            {
                int dani = (int)Math.Ceiling((kraj - pocetak).TotalDays);
                decimal vikendCijena = jedinicnaCijena * 0.8m; // izračunato jednom prije petlje

                for (int i = 0; i < dani; i++)
                {
                    DateTime dan = pocetak.AddDays(i);
                    decimal cijenaDana = jedinicnaCijena;
                    string oznaka = "Dan";

                    if (dan.DayOfWeek == DayOfWeek.Saturday || dan.DayOfWeek == DayOfWeek.Sunday)
                    {
                        cijenaDana = vikendCijena;
                        oznaka = "Dan (vikend -20%)";
                    }

                    ukupno += cijenaDana;
                    stavke.Add(new StavkaCijene(dan, oznaka, cijenaDana));
                }
            }
            else if (tip == PricingType.Monthly)
            {
                int mjeseci = (kraj.Year - pocetak.Year) * 12 + kraj.Month - pocetak.Month;
                if (mjeseci < 1)
                    mjeseci = 1;

                for (int i = 0; i < mjeseci; i++)
                {
                    ukupno += jedinicnaCijena;
                    stavke.Add(new StavkaCijene(pocetak.AddMonths(i), "Mjesec", jedinicnaCijena));
                }
            }
            else if (tip == PricingType.Yearly)
            {
                int godine = kraj.Year - pocetak.Year;
                if (godine < 1)
                    godine = 1;

                for (int i = 0; i < godine; i++)
                {
                    ukupno += jedinicnaCijena;
                    stavke.Add(new StavkaCijene(pocetak.AddYears(i), "Godina", jedinicnaCijena));
                }
            }
            else
            {
                int sati = (int)Math.Ceiling((kraj - pocetak).TotalHours);
                for (int i = 0; i < sati; i++)
                {
                    ukupno += jedinicnaCijena;
                    stavke.Add(new StavkaCijene(pocetak.AddHours(i), "Sat", jedinicnaCijena));
                }
            }

            return (ukupno, stavke);
        }

        [NonAction]
        public static (decimal UkupnaCijena, List<StavkaCijene> Stavke) IzracunajCijenu2(
    DateTime pocetak, DateTime kraj, PricingType tip, decimal jedinicnaCijena)
        {
            var stavke = new List<StavkaCijene>();
            decimal ukupno = 0m;

            if (kraj <= pocetak || jedinicnaCijena <= 0m)
                return (ukupno, stavke);

            if (tip == PricingType.Daily)
            {
                int dani = (int)Math.Ceiling((kraj - pocetak).TotalDays);
                decimal vikendCijena = jedinicnaCijena * 0.8m;

                for (int i = 0; i < dani; i++)
                {
                    DateTime dan = pocetak.AddDays(i);
                    DayOfWeek danUSedmici = dan.DayOfWeek; // pročitano jednom po prolazu
                    decimal cijenaDana = jedinicnaCijena;
                    string oznaka = "Dan";

                    if (danUSedmici == DayOfWeek.Saturday || danUSedmici == DayOfWeek.Sunday)
                    {
                        cijenaDana = vikendCijena;
                        oznaka = "Dan (vikend -20%)";
                    }

                    ukupno += cijenaDana;
                    stavke.Add(new StavkaCijene(dan, oznaka, cijenaDana));
                }
            }
            else if (tip == PricingType.Monthly)
            {
                int mjeseci = (kraj.Year - pocetak.Year) * 12 + kraj.Month - pocetak.Month;
                if (mjeseci < 1)
                    mjeseci = 1;

                for (int i = 0; i < mjeseci; i++)
                {
                    ukupno += jedinicnaCijena;
                    stavke.Add(new StavkaCijene(pocetak.AddMonths(i), "Mjesec", jedinicnaCijena));
                }
            }
            else if (tip == PricingType.Yearly)
            {
                int godine = kraj.Year - pocetak.Year;
                if (godine < 1)
                    godine = 1;

                for (int i = 0; i < godine; i++)
                {
                    ukupno += jedinicnaCijena;
                    stavke.Add(new StavkaCijene(pocetak.AddYears(i), "Godina", jedinicnaCijena));
                }
            }
            else
            {
                int sati = (int)Math.Ceiling((kraj - pocetak).TotalHours);
                for (int i = 0; i < sati; i++)
                {
                    ukupno += jedinicnaCijena;
                    stavke.Add(new StavkaCijene(pocetak.AddHours(i), "Sat", jedinicnaCijena));
                }
            }

            return (ukupno, stavke);
        }

        [NonAction]
        public static (decimal UkupnaCijena, List<StavkaCijene> Stavke) IzracunajCijenu3(
    DateTime pocetak, DateTime kraj, PricingType tip, decimal jedinicnaCijena)
        {
            if (kraj <= pocetak || jedinicnaCijena <= 0m)
                return (0m, new List<StavkaCijene>(0));

            decimal ukupno = 0m;

            if (tip == PricingType.Daily)
            {
                int dani = (int)Math.Ceiling((kraj - pocetak).TotalDays);
                var stavke = new List<StavkaCijene>(dani);
                decimal vikendCijena = jedinicnaCijena * 0.8m;

                for (int i = 0; i < dani; i++)
                {
                    DateTime dan = pocetak.AddDays(i);
                    DayOfWeek danUSedmici = dan.DayOfWeek;
                    decimal cijenaDana = jedinicnaCijena;
                    string oznaka = "Dan";

                    if (danUSedmici == DayOfWeek.Saturday || danUSedmici == DayOfWeek.Sunday)
                    {
                        cijenaDana = vikendCijena;
                        oznaka = "Dan (vikend -20%)";
                    }

                    ukupno += cijenaDana;
                    stavke.Add(new StavkaCijene(dan, oznaka, cijenaDana));
                }

                return (ukupno, stavke);
            }
            else if (tip == PricingType.Monthly)
            {
                int mjeseci = (kraj.Year - pocetak.Year) * 12 + kraj.Month - pocetak.Month;
                if (mjeseci < 1)
                    mjeseci = 1;

                var stavke = new List<StavkaCijene>(mjeseci);
                for (int i = 0; i < mjeseci; i++)
                {
                    ukupno += jedinicnaCijena;
                    stavke.Add(new StavkaCijene(pocetak.AddMonths(i), "Mjesec", jedinicnaCijena));
                }

                return (ukupno, stavke);
            }
            else if (tip == PricingType.Yearly)
            {
                int godine = kraj.Year - pocetak.Year;
                if (godine < 1)
                    godine = 1;

                var stavke = new List<StavkaCijene>(godine);
                for (int i = 0; i < godine; i++)
                {
                    ukupno += jedinicnaCijena;
                    stavke.Add(new StavkaCijene(pocetak.AddYears(i), "Godina", jedinicnaCijena));
                }

                return (ukupno, stavke);
            }
            else
            {
                int sati = (int)Math.Ceiling((kraj - pocetak).TotalHours);
                var stavke = new List<StavkaCijene>(sati);
                for (int i = 0; i < sati; i++)
                {
                    ukupno += jedinicnaCijena;
                    stavke.Add(new StavkaCijene(pocetak.AddHours(i), "Sat", jedinicnaCijena));
                }

                return (ukupno, stavke);
            }
        }

    }
}
