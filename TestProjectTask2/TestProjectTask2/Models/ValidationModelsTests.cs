using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using ParkirajBa.Models;

namespace ParkirajBa.Tests.Models
{
    [TestClass]
    [TestCategory("Models")]
    [TestProperty("Autor", "Tim3")]
    public sealed class ValidationModelsTests
    {
        public record CardNumberCase(string broj, bool validan);

        public static IEnumerable<object[]> BrojeviKarticaIzJson() =>
            JsonSerializer.Deserialize<List<CardNumberCase>>(
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "validation_card_numbers.json")))!
                .Select(testCase => new object[] { testCase.broj, testCase.validan });

        public record ReservationPlateCase(string tablica, string normalizovana, bool validna);

        public static IEnumerable<object[]> RegistracijeIzJson() =>
            JsonSerializer.Deserialize<List<ReservationPlateCase>>(
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "validation_plates.json")))!
                .Select(testCase => new object[] { testCase.tablica, testCase.normalizovana, testCase.validna });

        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void ExtendedRegisterViewModel_IspravniPodaci_ProlazeValidaciju()
        {
            // Arrange
            var model = new ExtendedRegisterViewModel
            {
                Ime = "Amina", Prezime = "Hadžić", Email = "amina@example.com",
                Password = "Lozinka1!", ConfirmPassword = "Lozinka1!"
            };
            var errors = new List<ValidationResult>();

            // Act
            var validno = Validator.TryValidateObject(model, new ValidationContext(model), errors, true);

            // Assert
            Assert.IsTrue(validno);
            Assert.AreEqual(0, errors.Count);
        }

        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void ExtendedRegisterViewModel_PraznaObaveznaPolja_NeProlazeValidaciju()
        {
            // Arrange
            var model = new ExtendedRegisterViewModel();
            var errors = new List<ValidationResult>();

            // Act
            var validno = Validator.TryValidateObject(model, new ValidationContext(model), errors, true);

            // Assert
            Assert.IsFalse(validno);
            Assert.AreEqual(5, errors.Count);
        }

        [TestMethod]
        [TestCategory("DataDriven")]
        [Priority(1)]
        [Timeout(2000)]
        [DynamicData(nameof(RegistracijeIzJson))]
        public void ReservationViewModel_RegistracijeIzJson_NormalizujeIValidira(string tablica, string normalizovana, bool validna)
        {
            // Arrange
            var pocetak = DateTime.Now.AddHours(1);
            var model = new ReservationViewModel
            {
                PlateNumber = tablica, StartTime = pocetak, EndTime = pocetak.AddHours(1), DurationHours = 1
            };

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();
            var validacijaTablice = ValidirajSvojstvo(model, nameof(model.PlateNumber), model.PlateNumber);

            // Assert
            Assert.AreEqual(normalizovana, model.PlateNumber);
            Assert.AreEqual(0, errors.Count);
            Assert.AreEqual(validna, validacijaTablice);
        }

        [TestMethod]
        [Priority(2)]
        [Timeout(2000)]
        public void ReservationViewModel_IdIKomentar_PostavljajuSeIVracaju()
        {
            // Arrange
            var model = NapraviRezervaciju(DateTime.Now.AddHours(1), DateTime.Now.AddHours(2));

            // Act
            model.ParkingObjectId = 42;
            model.Comment = "Test komentar";

            // Assert
            Assert.AreEqual(42, model.ParkingObjectId);
            Assert.AreEqual("Test komentar", model.Comment);
        }

        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void ReservationViewModel_PocetakUProslosti_VracaGreskuZaPocetak()
        {
            // Arrange
            var model = NapraviRezervaciju(DateTime.Now.AddHours(-1), DateTime.Now.AddHours(1));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(nameof(model.StartTime), errors.Single().MemberNames.Single());
        }

        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        [DataRow(0)]
        [DataRow(-1)]
        public void ReservationViewModel_KrajNijeNakonPocetka_VracaGreskuZaKraj(int pomakMinuta)
        {
            // Arrange
            var pocetak = DateTime.Now.AddHours(1);
            var model = NapraviRezervaciju(pocetak, pocetak.AddMinutes(pomakMinuta));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(nameof(model.EndTime), errors.Single().MemberNames.Single());
        }

        [TestMethod]
        [TestCategory("DataDriven")]
        [Priority(1)]
        [Timeout(2000)]
        [DynamicData(nameof(BrojeviKarticaIzJson))]
        public void CardPaymentViewModel_BrojeviIzJson_ProvjeravaLuhn(string broj, bool validan)
        {
            // Arrange
            var model = NapraviPlacanje(broj, DateTime.UtcNow.AddYears(2).ToString("MM/yy", CultureInfo.InvariantCulture));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(validan, errors.All(error => !error.MemberNames.Contains(nameof(model.CardNumber))));
        }

        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_IsteklaKartica_VracaGreskuZaIstek()
        {
            // Arrange
            var datumIsteka = DateTime.UtcNow.AddMonths(-2).ToString("MM/yy", CultureInfo.InvariantCulture);
            var model = NapraviPlacanje("4111111111111111", datumIsteka);

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(nameof(model.ExpiryDate), errors.Single().MemberNames.Single());
        }

        [TestMethod]
        [Priority(2)]
        [Timeout(2000)]
        public void CardPaymentViewModel_NeispravanFormatIsteka_PadaValidacijaAtributa()
        {
            // Arrange
            var model = NapraviPlacanje("4111111111111111", "13/29");
            var errors = new List<ValidationResult>();

            // Act
            var validno = Validator.TryValidateObject(model, new ValidationContext(model), errors, true);

            // Assert
            Assert.IsFalse(validno);
            CollectionAssert.Contains(errors.SelectMany(error => error.MemberNames).ToList(), nameof(model.ExpiryDate));
        }

        // White box metoda: obuhvat petlje
        // Slučaj: petlja se ne izvrši nijednom (prazan broj kartice)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_PrazanBroj_PetljaBezProlaza_VracaGreskuZaBroj()
        {
            // Arrange
            var model = NapraviPlacanje("", DateTime.UtcNow.AddYears(2).ToString("MM/yy", CultureInfo.InvariantCulture));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(nameof(model.CardNumber), errors.Single().MemberNames.Single());
        }

        // White box metoda: obuhvat petlje
        // Slučaj: petlja se izvrši tačno jednom (jedna cifra)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_JednaCifra_PetljaJedanProlaz_VracaGreskuZaBroj()
        {
            // Arrange
            var model = NapraviPlacanje("5", DateTime.UtcNow.AddYears(2).ToString("MM/yy", CultureInfo.InvariantCulture));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(nameof(model.CardNumber), errors.Single().MemberNames.Single());
        }

        // White box metoda: obuhvat petlje
        // Slučaj: petlja se izvrši tačno dvaput (broj "18" ima ispravnu Luhn sumu, ali je prekratak)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_DvijeCifre_PetljaDvaProlaza_VracaGreskuZaBroj()
        {
            // Arrange
            var model = NapraviPlacanje("18", DateTime.UtcNow.AddYears(2).ToString("MM/yy", CultureInfo.InvariantCulture));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(nameof(model.CardNumber), errors.Single().MemberNames.Single());
        }

        // White box metoda: obuhvat petlje
        // Slučaj: petlja se izvrši više puta (16 cifara)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_ŠesnaestCifara_PetljaViseProlaza_BezGreske()
        {
            // Arrange
            var model = NapraviPlacanje("4111111111111111", DateTime.UtcNow.AddYears(2).ToString("MM/yy", CultureInfo.InvariantCulture));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(0, errors.Count);
        }

        // White box metoda: obuhvat grana
        // Slučaj: udvostručena cifra je veća od 9 pa se oduzima 9 (5 * 2 = 10 - 9 = 1)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_UdvostrucenaCifraVecaOdDeset_OduzimaDevet_BezGreske()
        {
            // Arrange
            var model = NapraviPlacanje("5555555555554444", DateTime.UtcNow.AddYears(2).ToString("MM/yy", CultureInfo.InvariantCulture));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(0, errors.Count);
        }

        // White box metoda: obuhvat uslova (granične vrijednosti dužine)
        // Slučaj: svi brojevi imaju ispravnu Luhn sumu, pa na grešku utiče samo dužina:
        // 12 cifara (Length < 13 true), 13 i 19 (oba uslova false), 20 (Length > 19 true)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        [DataRow("111111111113", true)]
        [DataRow("4222222222222", false)]
        [DataRow("0004111111111111111", false)]
        [DataRow("00004111111111111111", true)]
        public void CardPaymentViewModel_GraniceDuzineBroja_SamoDuzinaOdlucuje(string broj, bool ocekivanaGreska)
        {
            // Arrange
            var model = NapraviPlacanje(broj, DateTime.UtcNow.AddYears(2).ToString("MM/yy", CultureInfo.InvariantCulture));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(ocekivanaGreska, errors.Any(error => error.MemberNames.Contains(nameof(model.CardNumber))));
        }

        // White box metoda: obuhvat iskaza
        // Slučaj: crtice u broju kartice se uklanjaju (Replace("-", "")), broj je ispravan
        [TestMethod]
        [Priority(2)]
        [Timeout(2000)]
        public void CardPaymentViewModel_BrojSaCrticama_UklanjaCrtice_BezGreske()
        {
            // Arrange
            var model = NapraviPlacanje("4111-1111-1111-1111", DateTime.UtcNow.AddYears(2).ToString("MM/yy", CultureInfo.InvariantCulture));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(0, errors.Count);
        }

        // White box metoda: obuhvat grana
        // Slučaj: match.Success je false (datum nema oblik MM/yy), provjera isteka se preskače
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_DatumBezKosePrecrte_PreskaceProvjeruIsteka()
        {
            // Arrange
            var model = NapraviPlacanje("4111111111111111", "1229");

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(0, errors.Count);
        }

        // White box metoda: obuhvat uslova (granična vrijednost)
        // Slučaj: kartica ističe u tekućem mjesecu, zadnji dan mjeseca je u budućnosti pa nije istekla
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_IstekUTekucemMjesecu_NijeIstekla()
        {
            // Arrange
            var model = NapraviPlacanje("4111111111111111", DateTime.UtcNow.ToString("MM/yy", CultureInfo.InvariantCulture));

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(0, errors.Count);
        }

        // White box metoda: obuhvat puteva
        // Slučaj: put u kojem se izvrše oba yield return (neispravan broj i istekla kartica)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_NeispravanBrojIIstekla_VracaObjeGreskeRedom()
        {
            // Arrange
            var datumIsteka = DateTime.UtcNow.AddMonths(-2).ToString("MM/yy", CultureInfo.InvariantCulture);
            var model = NapraviPlacanje("4111111111111112", datumIsteka);

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(2, errors.Count);
            Assert.AreEqual(nameof(model.CardNumber), errors[0].MemberNames.Single());
            Assert.AreEqual(nameof(model.ExpiryDate), errors[1].MemberNames.Single());
        }

        private static bool ValidirajSvojstvo(object model, string nazivSvojstva, object vrijednost)
        {
            var context = new ValidationContext(model) { MemberName = nazivSvojstva };
            return Validator.TryValidateProperty(vrijednost, context, new List<ValidationResult>());
        }

        private static ReservationViewModel NapraviRezervaciju(DateTime pocetak, DateTime kraj) => new()
        {
            PlateNumber = "AB-123", StartTime = pocetak, EndTime = kraj, DurationHours = 1
        };

        private static CardPaymentViewModel NapraviPlacanje(string brojKartice, string datumIsteka) => new()
        {
            TicketId = 1, CardName = "Amina Hadzic", CardNumber = brojKartice, ExpiryDate = datumIsteka, CVV = "123"
        };
    }
}
