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
                Ime = "Amina",
                Prezime = "Hadžić",
                Email = "amina@example.com",
                Password = "Lozinka1!",
                ConfirmPassword = "Lozinka1!"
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
                PlateNumber = tablica,
                StartTime = pocetak,
                EndTime = pocetak.AddHours(1),
                DurationHours = 1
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

        // ===== White box testovi za CardPaymentViewModel.Validate =====

        // White box metoda: obuhvat petlje
        // Slučaj: petlja se ne izvrši nijednom (n = 0, prazan broj kartice)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_PrazanBroj_PetljaNulaProlaza_VracaGreskuZaBroj()
        {
            // Arrange
            var model = NapraviPlacanje("", BuduciDatum());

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
            var model = NapraviPlacanje("5", BuduciDatum());

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(nameof(model.CardNumber), errors.Single().MemberNames.Single());
        }

        // White box metoda: obuhvat petlje
        // Slučaj: petlja se izvrši tačno dvaput (broj "18" ima Luhn sumu 10, ali je prekratak)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_DvijeCifre_PetljaDvaProlaza_VracaGreskuZaBroj()
        {
            // Arrange
            var model = NapraviPlacanje("18", BuduciDatum());

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(nameof(model.CardNumber), errors.Single().MemberNames.Single());
        }

        // White box metoda: obuhvat petlje
        // Slučaj: petlja se izvrši m puta, m < n (16 cifara)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_ŠesnaestCifara_PetljaMManjeOdN_BezGreske()
        {
            // Arrange
            var model = NapraviPlacanje("4111111111111111", BuduciDatum());

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(0, errors.Count);
        }

        // White box metoda: obuhvat petlje
        // Slučaj: granične vrijednosti za dužinu 19 (n-1 = 18, n = 19, n+1 = 20) uz Luhn provjeru
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        [DataRow("004111111111111111", false)]
        [DataRow("0004111111111111111", false)]
        [DataRow("00004111111111111111", true)]
        public void CardPaymentViewModel_GraniceDuzine_PetljaNMinusJedanNNPlusJedan(string broj, bool ocekivanaGreska)
        {
            // Arrange
            var model = NapraviPlacanje(broj, BuduciDatum());

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(ocekivanaGreska, errors.Any(error => error.MemberNames.Contains(nameof(model.CardNumber))));
        }

        // White box metoda: obuhvat grana/odluka
        // Slučaj: udvostručena cifra je veća od 9 pa se oduzima 9 (nx > 9 je true: 5 * 2 = 10, 10 - 9 = 1)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_UdvostrucenaCifraVecaOdDeset_OduzimaDevet_BezGreske()
        {
            // Arrange
            var model = NapraviPlacanje("5555555555554444", BuduciDatum());

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(0, errors.Count);
        }

        // White box metoda: obuhvat grana/odluka
        // Slučaj: match.Success je false (datum nije oblika MM/yy), provjera isteka se preskače
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_DatumBezKoseCrte_PreskaceProvjeruIsteka()
        {
            // Arrange
            var model = NapraviPlacanje("4111111111111111", "1229");

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(0, errors.Count);
        }

        // White box metoda: obuhvat grana/odluka
        // Slučaj: lastDayOfMonth < UtcNow je false (kartica ističe u tekućem mjesecu, zadnji dan je u budućnosti)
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

        // White box metoda: obuhvat iskaza/linija
        // Slučaj: normalizacija broja kartice uklanja crtice i razmake (Replace) nad ispravnim brojem
        [TestMethod]
        [Priority(2)]
        [Timeout(2000)]
        public void CardPaymentViewModel_BrojSaCrticama_UklanjaCrtice_BezGreske()
        {
            // Arrange
            var model = NapraviPlacanje("4111-1111-1111-1111", BuduciDatum());

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(0, errors.Count);
        }

        // White box metoda: obuhvat uslova
        // Slučaj: pojedinačni uslovi (Length < 13, Length > 19, sum % 10 != 0) imaju true i false ishode
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        [DataRow("4111111111111111", false)]
        [DataRow("4222222222222", false)]
        [DataRow("111111111113", true)]
        [DataRow("00004111111111111111", true)]
        [DataRow("4111111111111112", true)]
        public void CardPaymentViewModel_UsloviZaBroj_SvakiUslovImaTrueIFalse(string broj, bool ocekivanaGreska)
        {
            // Arrange
            var model = NapraviPlacanje(broj, BuduciDatum());

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(ocekivanaGreska, errors.Any(error => error.MemberNames.Contains(nameof(model.CardNumber))));
        }

        // White box metoda: MCDC
        // Slučaj: baza (F,F,F) i samostalna promjena uslova (T,F,F), (F,T,F), (F,F,T) mijenjaju ishod odluke
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        [DataRow("4111111111111111", false)]
        [DataRow("111111111113", true)]
        [DataRow("00004111111111111111", true)]
        [DataRow("4111111111111112", true)]
        public void CardPaymentViewModel_MCDC_SvakiUslovSamostalnoMijenjaIshod(string broj, bool ocekivanaGreska)
        {
            // Arrange
            var model = NapraviPlacanje(broj, BuduciDatum());

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(ocekivanaGreska, errors.Any(error => error.MemberNames.Contains(nameof(model.CardNumber))));
        }

        // White box metoda: obuhvat toka podataka
        // Slučaj: DU putanja varijable sum (definicija sum += nx u petlji do upotrebe u sum % 10 != 0)
        // za broj čija suma nije djeljiva sa 10 (zadnja cifra izmijenjena sa 1 na 2)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_SumaNijeDjeljivaSaDeset_TokPodatakaSum_VracaGreskuZaBroj()
        {
            // Arrange
            var model = NapraviPlacanje("4012888888881882", BuduciDatum());

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(nameof(model.CardNumber), errors.Single().MemberNames.Single());
        }

        // White box metoda: obuhvat puteva
        // Slučaj: neispravan broj + datum pogrešnog oblika (put: greška za broj, provjera isteka se preskače)
        [TestMethod]
        [Priority(1)]
        [Timeout(2000)]
        public void CardPaymentViewModel_NeispravanBrojINeispravanFormatDatuma_SamoGreskaZaBroj()
        {
            // Arrange
            var model = NapraviPlacanje("123", "1229");

            // Act
            var errors = model.Validate(new ValidationContext(model)).ToList();

            // Assert
            Assert.AreEqual(nameof(model.CardNumber), errors.Single().MemberNames.Single());
        }

        // White box metoda: obuhvat puteva
        // Slučaj: neispravan broj + istekla kartica (put: oba yield return, redom CardNumber pa ExpiryDate)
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

        // =====================================================================================
        // Zalijepi UNUTAR klase ValidationModelsTests, iznad metode ValidirajSvojstvo.
        // Provjerava da Validate1, Validate2, Validate3 (tuning) i Validate4 (refaktoring)
        // daju isti rezultat kao bazna Validate. Ulazi bez slova namjerno nisu uključeni:
        // bazna Validate za slovo baca FormatException, a ostale verzije se ponašaju drugačije
        // (to ide u izvještaj kao poznata razlika).
        // =====================================================================================

        public static IEnumerable<object[]> VerzijeMetode() =>
            new[] { "Validate1", "Validate2", "Validate3", "Validate4" }.Select(verzija => new object[] { verzija });

        private static IEnumerable<ValidationResult> PozoviVerziju(CardPaymentViewModel model, string verzija)
        {
            var context = new ValidationContext(model);
            return verzija switch
            {
                "Validate1" => model.Validate1(context),
                "Validate2" => model.Validate2(context),
                "Validate3" => model.Validate3(context),
                "Validate4" => model.Validate4(context),
                _ => model.Validate(context)
            };
        }

        private static string Sazmi(IEnumerable<ValidationResult> greske) =>
            string.Join("|", greske.Select(g => g.ErrorMessage + ":" + string.Join(",", g.MemberNames)));

        // Provjera ekvivalentnosti: svaka tuning/refaktoring verzija daje isti rezultat kao bazna Validate
        [TestMethod]
        [TestCategory("Tuning")]
        [Priority(1)]
        [Timeout(5000)]
        [DynamicData(nameof(VerzijeMetode))]
        public void CardPaymentViewModel_TuningIRefaktoringVerzije_DajuIstiRezultatKaoBaznaValidate(string verzija)
        {
            // Arrange
            string[] brojevi =
            {
        "4111111111111111", "4111 1111 1111 1111", "4111-1111-1111-1111", "4111111111111112",
        "4222222222222", "111111111113", "00004111111111111111", "5555555555554444",
        "123", "18", ""
    };
            string[] datumi =
            {
        BuduciDatum(),
        DateTime.UtcNow.AddMonths(-2).ToString("MM/yy", CultureInfo.InvariantCulture),
        DateTime.UtcNow.ToString("MM/yy", CultureInfo.InvariantCulture),
        "1229",
        ""
    };

            foreach (var broj in brojevi)
            {
                foreach (var datum in datumi)
                {
                    var model = NapraviPlacanje(broj, datum);

                    // Act
                    var ocekivano = Sazmi(model.Validate(new ValidationContext(model)).ToList());
                    var dobijeno = Sazmi(PozoviVerziju(model, verzija).ToList());

                    // Assert
                    Assert.AreEqual(ocekivano, dobijeno, $"Verzija: {verzija}, broj: '{broj}', datum: '{datum}'");
                }
            }
        }

        private static bool ValidirajSvojstvo(object model, string nazivSvojstva, object vrijednost)
        {
            var context = new ValidationContext(model) { MemberName = nazivSvojstva };
            return Validator.TryValidateProperty(vrijednost, context, new List<ValidationResult>());
        }

        private static ReservationViewModel NapraviRezervaciju(DateTime pocetak, DateTime kraj) => new()
        {
            PlateNumber = "AB-123",
            StartTime = pocetak,
            EndTime = kraj,
            DurationHours = 1
        };

        private static CardPaymentViewModel NapraviPlacanje(string brojKartice, string datumIsteka) => new()
        {
            TicketId = 1,
            CardName = "Amina Hadzic",
            CardNumber = brojKartice,
            ExpiryDate = datumIsteka,
            CVV = "123"
        };

        private static string BuduciDatum() =>
            DateTime.UtcNow.AddYears(2).ToString("MM/yy", CultureInfo.InvariantCulture);
    }

    
}

