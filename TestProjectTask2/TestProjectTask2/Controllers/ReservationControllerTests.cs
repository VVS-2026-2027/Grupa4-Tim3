using System.Security.Claims;
using System.Text.Json;
using System.Timers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using ParkirajBa.Controllers;
using ParkirajBa.Data;
using ParkirajBa.Models;
using ParkirajBa.Repositories;
using ParkirajBa.Tests.Helpers;

namespace ParkirajBa.Tests.Controllers
{
    [TestClass]
    public class ReservationControllerTests
    {
        private ApplicationDbContext _db = null!;
        private Mock<UserManager<ApplicationUser>> _userManagerMock = null!;
        private Mock<IParkingRepository> _repoMock = null!;
        private Mock<IEmailSender> _emailMock = null!;
        private TestSession _session = null!;
        private ReservationController _controller = null!;
        private ApplicationUser _testUser = null!;

        public record CijenaSlucaj(string pricingType, decimal jedinicnaCijena, int satiTrajanja, decimal ocekivanaCijena);

        [TestInitialize]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            _db = new ApplicationDbContext(options);

            var store = new Mock<IUserStore<ApplicationUser>>();
            _userManagerMock = new Mock<UserManager<ApplicationUser>>(
                store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

            _repoMock = new Mock<IParkingRepository>();
            _emailMock = new Mock<IEmailSender>();
            _session = new TestSession();

            _testUser = new ApplicationUser
            {
                Id = "user-1",
                Email = "test@parkiraj.ba",
                FirstName = "Test",
                LastName = "Korisnik"
            };
            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(_testUser);

            var httpContext = new DefaultHttpContext { Session = _session };
            _controller = new ReservationController(_db, _userManagerMock.Object, _repoMock.Object, _emailMock.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
            };
        }

        [TestCleanup]
        public void Cleanup()
        {
            _db.Dispose();
            _controller = null!;
        }

        // ─── POMOĆNE METODE ZA PODATKE I FAJLOVE ─────────────────────────────

        public static IEnumerable<object[]> TrajanjaIzCsv() =>
            File.ReadAllLines(Path.Combine("TestData", "trajanja.csv")).Skip(1)
                .Select(l => l.Split(';'))
                .Select(k => new object[] { k[0], int.Parse(k[1]), k[2] });

        public static IEnumerable<object[]> CijeneIzJson() =>
            JsonSerializer.Deserialize<List<CijenaSlucaj>>(File.ReadAllText(Path.Combine("TestData", "cijene.json")))!
                .Select(s => new object[] { s.pricingType, s.jedinicnaCijena, s.satiTrajanja, s.ocekivanaCijena });

        private void PostaviNeprijavljenogKorisnika() =>
            _userManagerMock.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync((ApplicationUser?)null);

        private Ticket KreirajTicket(bool isPaid = true, bool isCancelled = false, bool entered = false, int satiDoIsteka = 2) =>
            new Ticket
            {
                ParkingObjectId = 1,
                IsPaid = isPaid,
                IsCancelled = isCancelled,
                EnteredParking = entered,
                ExpiresAt = DateTime.Now.AddHours(satiDoIsteka),
                Price = 10m
            };

        // ─── GET: Create ─────────────────────────────────────────────────────

        [TestMethod]
        [TestCategory("Create")]
        [TestProperty("Autor", "Omer Masleša")]
        [Timeout(2000)]
        public async Task CreateGet_NepostojeciParking_PreusmjeravaNaObjekte()
        {
            // Arrange
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(99)).ReturnsAsync((ParkingObject?)null);
            // Act
            var rez = await _controller.Create(99) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Objekti", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Create")]
        [TestProperty("Autor", "Omer Masleša")]
        [Timeout(2000)]
        public async Task CreateGet_PostojeciParking_VracaViewSaPodacima()
        {
            // Arrange
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(1)).ReturnsAsync(new ParkingObject());
            _repoMock.Setup(r => r.GetPricingsByParkingIdAsync(1)).ReturnsAsync((List<Pricing>?)null);
            // Act
            var rez = await _controller.Create(1) as ViewResult;
            // Assert
            Assert.IsNotNull(rez);
        }

        // ─── POST: Create ────────────────────────────────────────────────────

        [TestMethod]
        [TestCategory("Create")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task CreatePost_NeprijavljenKorisnik_PreusmjeravaNaLogin()
        {
            // Arrange
            PostaviNeprijavljenogKorisnika();
            // Act
            var rez = await _controller.Create(1, DateTime.Now, DateTime.Now.AddHours(1), "Hourly") as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Login", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Create")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task CreatePost_NepostojeciParking_PreusmjeravaNaObjekte()
        {
            // Arrange
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(99)).ReturnsAsync((ParkingObject?)null);
            // Act
            var rez = await _controller.Create(99, DateTime.Now, DateTime.Now.AddHours(1), "Hourly") as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Objekti", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Create")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task CreatePost_NullStartsAt_VracaViewSaGreskom()
        {
            // Arrange
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(1)).ReturnsAsync(new ParkingObject());
            // Act
            var rez = await _controller.Create(1, null, DateTime.Now.AddHours(1), "Hourly") as ViewResult;
            // Assert
            Assert.AreEqual("Molimo unesite datum i vrijeme početka rezervacije.", _controller.ViewBag.Error);
        }

        [TestMethod]
        [TestCategory("Create")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task CreatePost_NullExpiresAt_VracaViewSaGreskom()
        {
            // Arrange
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(1)).ReturnsAsync(new ParkingObject());
            // Act
            var rez = await _controller.Create(1, DateTime.Now, null, "Hourly") as ViewResult;
            // Assert
            Assert.AreEqual("Molimo unesite datum i vrijeme isteka rezervacije.", _controller.ViewBag.Error);
        }

        [TestMethod]
        [TestCategory("Create")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task CreatePost_ExpiresAtPrijeStartsAt_VracaViewSaGreskom()
        {
            // Arrange
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(1)).ReturnsAsync(new ParkingObject());
            var start = DateTime.Now.AddHours(2);
            // Act
            var rez = await _controller.Create(1, start, start.AddHours(-1), "Hourly") as ViewResult;
            // Assert
            Assert.AreEqual("Datum isteka mora biti nakon početka rezervacije.", _controller.ViewBag.Error);
        }

        [TestMethod]
        [TestCategory("Create")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task CreatePost_StartsAtUProslosti_KorigujeVrijemeIPreusmjeravaNaCheckout()
        {
            // Arrange
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(1)).ReturnsAsync(new ParkingObject());
            // Act
            var rez = await _controller.Create(1, DateTime.Now.AddMinutes(-10), DateTime.Now.AddHours(2), null) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Checkout", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("DataDriven")]
        [TestProperty("Autor", "Omer Masleša")]
        [Priority(1)]
        [DynamicData(nameof(TrajanjaIzCsv), DynamicDataSourceType.Method)]
        public async Task CreatePost_TrajanjaIzCsv_ProvjeravaMaksimalnoTrajanje(string tip, int sati, string ocekivanaAkcija)
        {
            // Arrange
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(1)).ReturnsAsync(new ParkingObject());
            var start = DateTime.Now;
            // Act
            var rez = await _controller.Create(1, start, start.AddHours(sati), tip) as RedirectToActionResult;
            // Assert
            Assert.AreEqual(ocekivanaAkcija, rez?.ActionName ?? string.Empty);
        }

        [TestMethod]
        [TestCategory("DataDriven")]
        [TestProperty("Autor", "Omer Masleša")]
        [Priority(1)]
        [DynamicData(nameof(CijeneIzJson), DynamicDataSourceType.Method)]
        public async Task CreatePost_CijeneIzJson_IzracunavaIspravnuCijenuUSesiji(string tip, decimal cijenaPoJedinici, int sati, decimal ocekivano)
        {
            // Arrange
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(1)).ReturnsAsync(new ParkingObject());
            _repoMock.Setup(r => r.GetActivePricingAsync(1, It.IsAny<PricingType>())).ReturnsAsync(new Pricing { price = cijenaPoJedinici });
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            // Act
            await _controller.Create(1, start, start.AddHours(sati), tip);
            // Assert
            StringAssert.Contains(_session.GetString("PendingReservation"), $"\"Price\":{ocekivano.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        }

        [TestMethod]
        [TestCategory("Create")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task CreatePost_NemaCijeneZaDaily_KoristiHourlyFallback()
        {
            // Arrange
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(1)).ReturnsAsync(new ParkingObject());
            _repoMock.Setup(r => r.GetActivePricingAsync(1, PricingType.Hourly)).ReturnsAsync(new Pricing { price = 2m });
            // Act
            await _controller.Create(1, DateTime.Now, DateTime.Now.AddDays(2), "Daily");
            // Assert
            _repoMock.Verify(r => r.GetActivePricingAsync(1, PricingType.Hourly), Times.Once);
        }

        // ─── WHITE-BOX TESTOVI: IzracunajCijenu (Damir Muharem) ──────────────

        [TestMethod]
        [TestCategory("Create")]
        [TestProperty("Autor", "Damir Muharem")]
        public async Task CreatePost_NemaCijeneZaDaily_ObracunavaPoSatnojTarifi()
        {
            // Arrange - ponedjeljak 07.06.2027. do srijede 09.06.2027. (48 sati x 2 KM = 96 KM)
            _repoMock.Setup(r => r.GetByIdWithPricingsAsync(1)).ReturnsAsync(new ParkingObject());
            _repoMock.Setup(r => r.GetActivePricingAsync(1, PricingType.Daily)).ReturnsAsync((Pricing?)null);
            _repoMock.Setup(r => r.GetActivePricingAsync(1, PricingType.Hourly)).ReturnsAsync(new Pricing { price = 2m });
            var start = new DateTime(2027, 6, 7, 10, 0, 0);

            // Act
            await _controller.Create(1, start, start.AddDays(2), "Daily");

            // Assert
            using var doc = JsonDocument.Parse(_session.GetString("PendingReservation")!);
            Assert.AreEqual(96m, doc.RootElement.GetProperty("Price").GetDecimal());
        }

        // ─── GET: Details ────────────────────────────────────────────────────

        [TestMethod]
        [TestCategory("Details")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task Details_NeprijavljenKorisnik_PreusmjeravaNaLogin()
        {
            // Arrange
            PostaviNeprijavljenogKorisnika();
            // Act
            var rez = await _controller.Details(1) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Login", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Details")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task Details_NepostojecaRezervacija_PreusmjeravaNaRezervacije()
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync((Ticket?)null);
            // Act
            var rez = await _controller.Details(1) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Rezervacije", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Details")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task Details_PostojecaRezervacija_VracaViewSaTicketom()
        {
            // Arrange
            var ticket = KreirajTicket();
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(ticket);
            // Act
            var rez = await _controller.Details(1) as ViewResult;
            // Assert
            Assert.AreSame(ticket, rez?.Model);
        }

        // ─── GET: Extend ─────────────────────────────────────────────────────

        [TestMethod]
        [TestCategory("Extend")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task ExtendGet_NeprijavljenKorisnik_PreusmjeravaNaLogin()
        {
            // Arrange
            PostaviNeprijavljenogKorisnika();
            // Act
            var rez = await _controller.Extend(1) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Login", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Extend")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task ExtendGet_NeplacenaRezervacija_PreusmjeravaNaRezervacije()
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(KreirajTicket(isPaid: false));
            // Act
            var rez = await _controller.Extend(1) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Rezervacije", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Extend")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task ExtendGet_IsteklaRezervacija_PreusmjeravaNaDetails()
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(KreirajTicket(satiDoIsteka: -1));
            // Act
            var rez = await _controller.Extend(1) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Details", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Extend")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task ExtendGet_AktivnaPlacenaRezervacija_VracaView()
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(KreirajTicket());
            // Act
            var rez = await _controller.Extend(1) as ViewResult;
            // Assert
            Assert.IsNotNull(rez);
        }

        // ─── POST: Extend ────────────────────────────────────────────────────

        [TestMethod]
        [TestCategory("Extend")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task ExtendPost_NeprijavljenKorisnik_PreusmjeravaNaLogin()
        {
            // Arrange
            PostaviNeprijavljenogKorisnika();
            // Act
            var rez = await _controller.Extend(1, 2) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Login", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Extend")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task ExtendPost_OtkazanaRezervacija_PreusmjeravaNaRezervacije()
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(KreirajTicket(isCancelled: true));
            // Act
            var rez = await _controller.Extend(1, 2) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Rezervacije", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Extend")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task ExtendPost_IsteklaRezervacija_PreusmjeravaNaDetails()
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(KreirajTicket(satiDoIsteka: -2));
            // Act
            var rez = await _controller.Extend(1, 2) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Details", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Granice")]
        [TestProperty("Autor", "Omer Masleša")]
        [DataRow(0, "Details")]
        [DataRow(1, "Checkout")]
        [DataRow(24, "Checkout")]
        [DataRow(25, "Details")]
        public async Task ExtendPost_GranicniBrojSati_VracaOcekivanuAkciju(int extraHours, string ocekivanaAkcija)
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(KreirajTicket());
            // Act
            var rez = await _controller.Extend(1, extraHours) as RedirectToActionResult;
            // Assert
            Assert.AreEqual(ocekivanaAkcija, rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Extend")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task ExtendPost_ValidnoProduzenje_AzuriraCijenuIDeaktiviraQrKod()
        {
            // Arrange
            var ticket = KreirajTicket();
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(ticket);
            _repoMock.Setup(r => r.GetActivePricingAsync(1, PricingType.Hourly)).ReturnsAsync(new Pricing { price = 3m });
            // Act
            await _controller.Extend(1, 4);
            // Assert
            Assert.AreEqual(12m, ticket.AdditionalCharge);
            Assert.IsFalse(ticket.QrCodeActive);
        }

        // ─── POST: Cancel ────────────────────────────────────────────────────

        [TestMethod]
        [TestCategory("Cancel")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task Cancel_NeprijavljenKorisnik_PreusmjeravaNaLogin()
        {
            // Arrange
            PostaviNeprijavljenogKorisnika();
            // Act
            var rez = await _controller.Cancel(1) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Login", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Cancel")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task Cancel_NepostojecaRezervacija_PreusmjeravaNaRezervacije()
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync((Ticket?)null);
            // Act
            var rez = await _controller.Cancel(1) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Rezervacije", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Cancel")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task Cancel_IsteklaRezervacija_PreusmjeravaNaDetails()
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(KreirajTicket(satiDoIsteka: -1));
            // Act
            var rez = await _controller.Cancel(1) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Details", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Cancel")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task Cancel_EvidentiranUlazak_PreusmjeravaNaDetails()
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(KreirajTicket(entered: true));
            // Act
            var rez = await _controller.Cancel(1) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Details", rez?.ActionName);
        }

        [TestMethod]
        [TestCategory("Mock")]
        [TestProperty("Autor", "Omer Masleša")]
        [Priority(1)]
        public async Task Cancel_PlacenaRezervacija_OslobadjaMjestoISaljeEmail()
        {
            // Arrange
            var ticket = KreirajTicket(isPaid: true);
            var parking = new ParkingObject { availableSpots = 4, totalSpots = 10 };
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(ticket);
            _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(parking);
            // Act
            await _controller.Cancel(1);
            // Assert
            Assert.IsTrue(ticket.IsCancelled);
            Assert.AreEqual(5, parking.availableSpots);
            _emailMock.Verify(e => e.SendEmailAsync(_testUser.Email!, It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        }

        [TestMethod]
        [TestCategory("Mock")]
        [TestProperty("Autor", "Omer Masleša")]
        public async Task Cancel_SlanjeEmailaBacaIzuzetak_IpakOtkazujeRezervaciju()
        {
            // Arrange
            _repoMock.Setup(r => r.GetTicketByIdAsync(1, _testUser.Id)).ReturnsAsync(KreirajTicket(isPaid: false));
            _emailMock.Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new InvalidOperationException("SMTP greška"));
            // Act
            var rez = await _controller.Cancel(1) as RedirectToActionResult;
            // Assert
            Assert.AreEqual("Rezervacije", rez?.ActionName);
            Assert.AreEqual("Rezervacija je uspješno otkazana.", _controller.TempData["Success"]);
        }

        // White box metoda: obuhvat uslova / modifikovani obuhvat uslova/odluka (MCDC) / obuhvat puteva
        // Slučaj: P1 (1->2->29), prvi uslov u (kraj <= pocetak || jedinicnaCijena <= 0m) je true
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_KrajJednakPocetku_VracaNuluIPraznuListu()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, start, PricingType.Daily, 10m);
            Assert.AreEqual(0m, rez.UkupnaCijena);
            Assert.AreEqual(0, rez.Stavke.Count);
        }

        // White box metoda: obuhvat iskaza/linija / obuhvat uslova / MCDC / obuhvat puteva
        // Slučaj: P2 (1->2->3->29), kraj > pocetak (false), jedinicnaCijena <= 0m (true)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_CijenaNula_VracaNuluIPraznuListu()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, start.AddDays(1), PricingType.Daily, 0m);
            Assert.AreEqual(0m, rez.UkupnaCijena);
            Assert.AreEqual(0, rez.Stavke.Count);
        }

        // White box metoda: obuhvat iskaza/linija / obuhvat grana/odluka / obuhvat uslova / MCDC / obuhvat petlji / obuhvat toka podataka / obuhvat puteva
        // Slučaj: P3 (1->2->3->4->5->6->7->8->9->11->6->29), oba uslova false, Daily, 1 radni dan (1 prolaz petlje)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_DailyJedanRadniDan_NaplacujePunuCijenu()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0); // ponedjeljak
            var rez = ReservationController.IzracunajCijenu(start, start.AddDays(1), PricingType.Daily, 10m);
            Assert.AreEqual(10m, rez.UkupnaCijena);
            Assert.AreEqual(1, rez.Stavke.Count);
            Assert.AreEqual("Dan", rez.Stavke[0].Oznaka);
        }

        // White box metoda: obuhvat grana/odluka / obuhvat uslova / MCDC / obuhvat toka podataka / obuhvat puteva
        // Slučaj: P4 (1->2->3->4->5->6->7->8->10->11->6->29), subota (prvi vikend uslov true -> popust 20%)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_DailySubota_PrimenjujeVikendPopust()
        {
            var start = new DateTime(2026, 12, 19, 10, 0, 0); // subota
            var rez = ReservationController.IzracunajCijenu(start, start.AddDays(1), PricingType.Daily, 10m);
            Assert.AreEqual(8m, rez.UkupnaCijena);
            Assert.AreEqual(1, rez.Stavke.Count);
            Assert.AreEqual("Dan (vikend -20%)", rez.Stavke[0].Oznaka);
        }

        // White box metoda: obuhvat grana/odluka / obuhvat uslova / MCDC / obuhvat toka podataka / obuhvat puteva
        // Slučaj: P5 (1->2->3->4->5->6->7->8->9->10->11->6->29), nedjelja (prvi false, drugi true -> popust 20%)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_DailyNedjelja_PrimenjujeVikendPopust()
        {
            var start = new DateTime(2026, 12, 20, 10, 0, 0); // nedjelja
            var rez = ReservationController.IzracunajCijenu(start, start.AddDays(1), PricingType.Daily, 10m);
            Assert.AreEqual(8m, rez.UkupnaCijena);
            Assert.AreEqual(1, rez.Stavke.Count);
            Assert.AreEqual("Dan (vikend -20%)", rez.Stavke[0].Oznaka);
        }

        // White box metoda: obuhvat petlji / obuhvat toka podataka
        // Slučaj: petlja Daily se izvrši tačno 2 puta (ponedjeljak i utorak)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_DailyDvaRadnaDana_DvaProlazaPetlje()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, start.AddDays(2), PricingType.Daily, 10m);
            Assert.AreEqual(20m, rez.UkupnaCijena);
            Assert.AreEqual(2, rez.Stavke.Count);
        }

        // White box metoda: obuhvat petlji / obuhvat grana/odluka
        // Slučaj: primjer iz specifikacije, 3 prolaza (petak 10 + subota 8 + nedjelja 8 = 26 KM)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_DailyPetakDoPonedjeljka_Vraca26KM()
        {
            var start = new DateTime(2026, 12, 18, 10, 0, 0); // petak
            var rez = ReservationController.IzracunajCijenu(start, new DateTime(2026, 12, 21, 10, 0, 0), PricingType.Daily, 10m);
            Assert.AreEqual(26m, rez.UkupnaCijena);
            Assert.AreEqual(3, rez.Stavke.Count);
        }

        // White box metoda: obuhvat petlji
        // Slučaj: slučajni broj prolaza m < n (7 dana) i granični slučajevi n-1 (14), n (15), n+1 (16)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        [DataRow(7, 66)]
        [DataRow(14, 132)]
        [DataRow(15, 142)]
        [DataRow(16, 152)]
        public void IzracunajCijenu_DailyGranicePetlje_TacanObracun(int dana, int ocekivano)
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0); // ponedjeljak
            var rez = ReservationController.IzracunajCijenu(start, start.AddDays(dana), PricingType.Daily, 10m);
            Assert.AreEqual((decimal)ocekivano, rez.UkupnaCijena);
            Assert.AreEqual(dana, rez.Stavke.Count);
        }

        // White box metoda: obuhvat iskaza/linija / obuhvat grana/odluka / obuhvat petlji / obuhvat toka podataka / obuhvat puteva
        // Slučaj: P7 (1->2->3->4->12->13->14->15->16->17->18->17->29), Monthly unutar istog mjeseca (mjeseci < 1 -> 1)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_MonthlyIstiMjesec_NaplacujeJedanMjesec()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, new DateTime(2027, 6, 20, 10, 0, 0), PricingType.Monthly, 50m);
            Assert.AreEqual(50m, rez.UkupnaCijena);
            Assert.AreEqual(1, rez.Stavke.Count);
        }

        // White box metoda: obuhvat grana/odluka / obuhvat petlji / obuhvat toka podataka / obuhvat puteva
        // Slučaj: P8 (1->2->3->4->12->13->14->16->17->18->17->29), Monthly tačno 1 mjesec (mjeseci >= 1)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_MonthlyJedanMjesec_JedanProlazPetlje()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, new DateTime(2027, 7, 7, 10, 0, 0), PricingType.Monthly, 50m);
            Assert.AreEqual(50m, rez.UkupnaCijena);
            Assert.AreEqual(1, rez.Stavke.Count);
        }

        // White box metoda: obuhvat petlji
        // Slučaj: Monthly, više prolaza petlje (3 mjeseca = maksimalno dozvoljeno u Create)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_MonthlyTriMjeseca_TriProlazaPetlje()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, new DateTime(2027, 9, 7, 10, 0, 0), PricingType.Monthly, 50m);
            Assert.AreEqual(150m, rez.UkupnaCijena);
            Assert.AreEqual(3, rez.Stavke.Count);
        }

        // White box metoda: obuhvat iskaza/linija / obuhvat grana/odluka / obuhvat petlji / obuhvat toka podataka / obuhvat puteva
        // Slučaj: P10 (1->2->3->4->12->19->20->21->22->23->24->25->24->29), Yearly unutar iste godine (godine < 1 -> 1)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_YearlyIstaGodina_NaplacujeJednuGodinu()
        {
            var start = new DateTime(2027, 1, 10, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, new DateTime(2027, 6, 10, 10, 0, 0), PricingType.Yearly, 200m);
            Assert.AreEqual(200m, rez.UkupnaCijena);
            Assert.AreEqual(1, rez.Stavke.Count);
        }

        // White box metoda: obuhvat grana/odluka / obuhvat petlji / obuhvat toka podataka / obuhvat puteva
        // Slučaj: P11 (1->2->3->4->12->19->20->21->23->24->25->24->29), Yearly tačno 1 godina (godine >= 1)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_YearlyJednaGodina_JedanProlazPetlje()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, new DateTime(2028, 6, 7, 10, 0, 0), PricingType.Yearly, 200m);
            Assert.AreEqual(200m, rez.UkupnaCijena);
            Assert.AreEqual(1, rez.Stavke.Count);
        }

        // White box metoda: obuhvat petlji
        // Slučaj: Yearly, 2 prolaza petlje (2 godine)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_YearlyDvijeGodine_DvaProlazaPetlje()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, new DateTime(2029, 6, 7, 10, 0, 0), PricingType.Yearly, 200m);
            Assert.AreEqual(400m, rez.UkupnaCijena);
            Assert.AreEqual(2, rez.Stavke.Count);
        }

        // White box metoda: obuhvat iskaza/linija / obuhvat grana/odluka / obuhvat petlji / obuhvat toka podataka / obuhvat puteva
        // Slučaj: P13 (1->2->3->4->12->19->26->27->28->27->29), Hourly (default grana), 0.5h zaokruženo na 1 sat (1 prolaz)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_HourlyPolaSata_ZaokruzujeNaJedanSat()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, start.AddMinutes(30), PricingType.Hourly, 2m);
            Assert.AreEqual(2m, rez.UkupnaCijena);
            Assert.AreEqual(1, rez.Stavke.Count);
        }

        // White box metoda: obuhvat petlji
        // Slučaj: Hourly, 2 sata (2 prolaza), 5 započetih sati (m < n) i 24 sata (granično n)
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        [DataRow(120, 2, 4)]
        [DataRow(255, 5, 10)]
        [DataRow(1440, 24, 48)]
        public void IzracunajCijenu_HourlyViseSati_TacanBrojProlaza(int minuta, int ocekivaneStavke, int ocekivanaCijena)
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, start.AddMinutes(minuta), PricingType.Hourly, 2m);
            Assert.AreEqual((decimal)ocekivanaCijena, rez.UkupnaCijena);
            Assert.AreEqual(ocekivaneStavke, rez.Stavke.Count);
        }

        // White box metoda: obuhvat grana/odluka
        // Slučaj: nepoznata enum vrijednost ulazi u default (else) granu i računa po satu
        [TestMethod]
        [TestCategory("WhiteBox")]
        [TestProperty("Autor", "Damir Muharem")]
        public void IzracunajCijenu_NepoznatTip_KoristiSatniObracun()
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var rez = ReservationController.IzracunajCijenu(start, start.AddHours(2), (PricingType)99, 3m);
            Assert.AreEqual(6m, rez.UkupnaCijena);
            Assert.AreEqual(2, rez.Stavke.Count);
        }

        [TestMethod]
        [TestCategory("Tuning")]
        [TestProperty("Autor", "Damir Muharem")]
        [DataRow(PricingType.Daily, 14)]
        [DataRow(PricingType.Monthly, 90)]
        [DataRow(PricingType.Yearly, 365)]
        [DataRow(PricingType.Hourly, 1)]
        [DataRow((PricingType)99, 1)]
        public void SveVerzijeIzracunajCijenu_VracajuIdenticanRezultat(PricingType tip, int dana)
        {
            var start = new DateTime(2027, 6, 7, 10, 0, 0);
            var end = start.AddDays(dana);

            var r0 = ReservationController.IzracunajCijenu(start, end, tip, 10m);
            var r1 = ReservationController.IzracunajCijenu1(start, end, tip, 10m);
            var r2 = ReservationController.IzracunajCijenu2(start, end, tip, 10m);
            var r3 = ReservationController.IzracunajCijenu3(start, end, tip, 10m);

            Assert.AreEqual(r0.UkupnaCijena, r1.UkupnaCijena);
            Assert.AreEqual(r0.UkupnaCijena, r2.UkupnaCijena);
            Assert.AreEqual(r0.UkupnaCijena, r3.UkupnaCijena);
            CollectionAssert.AreEqual(r0.Stavke, r1.Stavke);
            CollectionAssert.AreEqual(r0.Stavke, r2.Stavke);
            CollectionAssert.AreEqual(r0.Stavke, r3.Stavke);
        }

    }
}