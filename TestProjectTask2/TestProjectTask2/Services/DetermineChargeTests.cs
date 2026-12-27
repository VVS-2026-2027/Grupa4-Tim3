using Microsoft.Extensions.DependencyInjection;
using Moq;
using ParkirajBa.Data;
using ParkirajBa.Models;
using ParkirajBa.Services;
using TestProjectTask2.Pomocne;

namespace TestProjectTask2.Services;

[TestClass]
public class DetermineChargeTests
{
    private ApplicationDbContext _baza = null!;
    private OverstayChargeService _servis = null!;

    [TestInitialize]
    public void Inicijalizuj()
    {
        _baza = TestBaza.Nova();
        
        _servis = new OverstayChargeService(new Mock<IServiceScopeFactory>().Object);
    }

    [TestCleanup]
    public void Ocisti()
    {
        _servis.Dispose();
        _baza.Dispose();
    }

    // ---------------------------------------------------------------
    // Pomoćne metode
    // ---------------------------------------------------------------

    // Fiksan datum, da rezultat ne zavisi od toga kad se testovi pokreću
    private static DateTime Vrijeme(int sat, int minuta = 0) => new DateTime(2026, 12, 15, sat, minuta, 0);

    private void DodajCijenu(decimal cijena, DateTime? vaziOd, DateTime? vaziDo)
    {
        _baza.Pricing.Add(new Pricing
        {
            ParkingObjectID = 1,
            pricingType = PricingType.Hourly,
            price = cijena,
            validFrom = vaziOd,
            validTo = vaziDo
        });
        _baza.SaveChanges();
    }

    // AdditionalChargePaid je u modelu po defaultu true, pa ga ovdje postavljamo na false
    private static Ticket NovaKarta(DateTime istek) => new Ticket
    {
        ApplicationUserId = "korisnik-1",
        ParkingObjectId = 1,
        ExpiresAt = istek,
        EnteredParking = true,
        AdditionalChargePaid = false
    };

    // ---------------------------------------------------------------
    // Bazni put
    // ---------------------------------------------------------------

    // TC-01
    // White box metoda: obuhvat puteva (bazni put), MCDC (sve složene odluke, zajednički slučaj)
    // Slučaj: 1 sat prekoračenja, jedna cijena koja važi u tom satu
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_JedanSatDnevnaCijena_VracaCijenuIUpisujeNaknadu()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(3m, rezultat);
        Assert.AreEqual(3m, karta.AdditionalCharge);
        Assert.IsFalse(karta.QrCodeActive);
    }

    // ---------------------------------------------------------------
    // Raniji izlaz i trenutno vrijeme (čvorovi 1-7)
    // ---------------------------------------------------------------

    // TC-02
    // White box metoda: obuhvat puteva, MCDC (odluka 5||7: 5 = true, 7 = false)
    // Slučaj: karta još nije istekla
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_KartaNijeIstekla_VracaMinusJedan()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(19, 30));

        // Assert
        Assert.AreEqual(-1m, rezultat);
    }

    // TC-03
    // White box metoda: obuhvat puteva, MCDC (odluka 5||7: 5 = false, 7 = true)
    // Slučaj: karta je istekla, ali je vozilo već izašlo
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_VoziloIzaslo_VracaMinusJedan()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(20));
        karta.ExitedParking = true;

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(-1m, rezultat);
    }

    // TC-04
    // White box metoda: obuhvat puteva, obuhvat grana (odluka 1 = true)
    // Slučaj: vrijeme nije proslijeđeno, pa metoda koristi DateTime.Now
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_VrijemeNijeProslijedjeno_KoristiTrenutnoVrijeme()
    {
        // Arrange - cijena važi od 00:00 do 23:59:59, da rezultat ne zavisi od doba dana
        DodajCijenu(3m, Vrijeme(0), Vrijeme(0).AddDays(1).AddTicks(-1));
        Ticket karta = NovaKarta(DateTime.Now.AddMinutes(-30));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza);

        // Assert
        Assert.AreEqual(3m, rezultat);
    }

    // ---------------------------------------------------------------
    // Upis naknade u kartu (čvorovi 31-33)
    // ---------------------------------------------------------------

    // TC-05
    // White box metoda: obuhvat puteva, MCDC (odluka 31&&32: 31 = false, 32 = true)
    // Slučaj: isti iznos je već upisan u kartu
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_IznosVecUpisan_NeGasiQrKod()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(20));
        karta.AdditionalCharge = 3m;

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(3m, rezultat);
        Assert.IsTrue(karta.QrCodeActive);
    }

    // TC-06
    // White box metoda: obuhvat puteva, MCDC (odluka 31&&32: 31 = true, 32 = false)
    // Slučaj: dodatna naknada je označena kao plaćena
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_NaknadaPlacena_NeUpisujeNaknadu()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(20));
        karta.AdditionalChargePaid = true;

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(3m, rezultat);
        Assert.AreEqual(0m, karta.AdditionalCharge);
        Assert.IsTrue(karta.QrCodeActive);
    }

    // ---------------------------------------------------------------
    // Izbor cijene za sat (čvorovi 9-24)
    // ---------------------------------------------------------------

    // TC-07
    // White box metoda: obuhvat puteva, obuhvat petlje
    // Slučaj: petlja po cijenama nema nijedan prolaz, jer parking nema cijena
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_NemaCijena_VracaNulu()
    {
        // Arrange
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(0m, rezultat);
    }

    // TC-08
    // White box metoda: obuhvat puteva, MCDC (odluka 16&&17: 16 = false, 17 = true; odluka 22&&23: 22 = false, 23 = true)
    // Slučaj: sat počinje u 05:00, prije početka perioda 06-22
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_SatPrijePocetkaPerioda_VracaNulu()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(5));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(5, 30));

        // Assert
        Assert.AreEqual(0m, rezultat);
    }

    // TC-09
    // White box metoda: obuhvat puteva, MCDC (odluka 16&&17: 16 = true, 17 = false)
    // Slučaj: sat počinje tačno u 22:00, kad period 06-22 više ne važi
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_SatNaKrajuPerioda_VracaNulu()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(22));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(22, 30));

        // Assert
        Assert.AreEqual(0m, rezultat);
    }

    // TC-10
    // White box metoda: obuhvat puteva, MCDC (odluka 19||20: 19 = true, 20 = false)
    // Slučaj: period preko ponoći 22-06, sat počinje u 23:00
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_NocnaCijenaPrijePonoci_VracaNocnuCijenu()
    {
        // Arrange
        DodajCijenu(2m, Vrijeme(22), Vrijeme(6));
        Ticket karta = NovaKarta(Vrijeme(23));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(23, 30));

        // Assert
        Assert.AreEqual(2m, rezultat);
    }

    // TC-11
    // White box metoda: obuhvat puteva, MCDC (odluka 19||20: 19 = false, 20 = true)
    // Slučaj: period preko ponoći 22-06, sat počinje u 02:00
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_NocnaCijenaPoslijePonoci_VracaNocnuCijenu()
    {
        // Arrange
        DodajCijenu(2m, Vrijeme(22), Vrijeme(6));
        Ticket karta = NovaKarta(Vrijeme(2));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(2, 30));

        // Assert
        Assert.AreEqual(2m, rezultat);
    }

    // TC-12
    // White box metoda: obuhvat puteva, MCDC (odluka 19||20: 19 = false, 20 = false)
    // Slučaj: period preko ponoći 22-06, sat počinje u 20:00 pa cijena ne važi
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_NocnaCijenaIzvanPerioda_VracaNulu()
    {
        // Arrange
        DodajCijenu(2m, Vrijeme(22), Vrijeme(6));
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(0m, rezultat);
    }

    // TC-13
    // White box metoda: obuhvat puteva, MCDC (odluka 10||11: 10 = true, 11 = false)
    // Slučaj: cijena nema validFrom, pa se računa kao cjelodnevna
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_CijenaBezPocetka_VaziCijeliDan()
    {
        // Arrange
        DodajCijenu(5m, null, Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(5m, rezultat);
    }

    // TC-14
    // White box metoda: obuhvat puteva, MCDC (odluka 10||11: 10 = false, 11 = true)
    // Slučaj: cijena nema validTo, pa se računa kao cjelodnevna
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_CijenaBezKraja_VaziCijeliDan()
    {
        // Arrange
        DodajCijenu(5m, Vrijeme(6), null);
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(5m, rezultat);
    }

    // TC-15
    // White box metoda: obuhvat puteva, obuhvat grana (odluka 12 = false), obuhvat petlje (dva prolaza po cijenama)
    // Slučaj: dvije cjelodnevne cijene, koristi se ona s kasnijim validFrom
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_DvijeCjelodnevneCijene_KoristiPrvuIzSortiraneListe()
    {
        // Arrange
        DodajCijenu(4m, Vrijeme(5), null);
        DodajCijenu(5m, Vrijeme(6), null);
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(5m, rezultat);
    }

    // TC-16
    // White box metoda: obuhvat puteva, MCDC (odluka 22&&23: 22 = true, 23 = false)
    // Slučaj: dvije cijene važe u istom satu, sat se naplaćuje samo jednom
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_CijeneSePreklapaju_SatSeNaplacujeJednom()
    {
        // Arrange
        DodajCijenu(4m, Vrijeme(6), Vrijeme(22));
        DodajCijenu(3m, Vrijeme(8), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(3m, rezultat);
    }

    // ---------------------------------------------------------------
    // Putevi koji se razlikuju po broju prolaza kroz petlje
    // ---------------------------------------------------------------

    // TC-17
    // White box metoda: obuhvat puteva, obuhvat petlje
    // Slučaj: sve tri petlje (9, 14, 25) imaju dva prolaza, jer sat od 21:00 ide po dnevnoj, a sat od 22:00 po noćnoj cijeni
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_PrekoracenjeOd21Do23_SabiraDnevnuINocnuCijenu()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        DodajCijenu(2m, Vrijeme(22), Vrijeme(6));
        Ticket karta = NovaKarta(Vrijeme(21));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(22, 30));

        // Assert
        Assert.AreEqual(5m, rezultat);
    }

    // TC-18
    // White box metoda: obuhvat puteva, obuhvat petlje
    // Slučaj: dva prolaza kroz petlju za sabiranje (25), oba puta s cjelodnevnom cijenom
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_DvaSataCjelodnevnaCijena_SabiraObaSata()
    {
        // Arrange
        DodajCijenu(5m, null, null);
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(21, 30));

        // Assert
        Assert.AreEqual(10m, rezultat);
    }

    // TC-19
    // White box metoda: obuhvat puteva, obuhvat petlje (dva prolaza po cijenama)
    // Slučaj: cijena sa zadanim satima ima prednost nad cjelodnevnom
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_DnevnaICjelodnevnaCijena_DnevnaImaPrednost()
    {
        // Arrange
        DodajCijenu(5m, null, null);
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(20, 30));

        // Assert
        Assert.AreEqual(3m, rezultat);
    }

    // ---------------------------------------------------------------
    // Obuhvat petlji 
    // ---------------------------------------------------------------

    // TC-20
    // White box metoda: obuhvat petlje (ugniježđene petlje)
    // Slučaj: unutrašnja petlja (14) ima 2 prolaza, vanjska (9) na minimumu od 1 prolaza
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_JednaCijenaDvaSata_SabiraObaSata()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(21, 30));

        // Assert
        Assert.AreEqual(6m, rezultat);
    }

    // TC-21
    // White box metoda: obuhvat petlje (ugniježđene petlje)
    // Slučaj: unutrašnja petlja (14) ima m = 5 prolaza, vanjska (9) na minimumu od 1 prolaza
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_JednaCijenaPetSati_SabiraSvihPetSati()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(22));
        Ticket karta = NovaKarta(Vrijeme(10));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(14, 30));

        // Assert
        Assert.AreEqual(15m, rezultat);
    }

    // TC-22
    // White box metoda: obuhvat petlje (ugniježđene petlje)
    // Slučaj: vanjska petlja (9) ima 0 prolaza, broj sati je na tipičnoj vrijednosti 2
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_NemaCijenaDvaSata_VracaNulu()
    {
        // Arrange
        Ticket karta = NovaKarta(Vrijeme(20));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(21, 30));

        // Assert
        Assert.AreEqual(0m, rezultat);
    }

    // TC-23
    // White box metoda: obuhvat petlje (ugniježđene petlje)
    // Slučaj: vanjska petlja (9) ima m = 3 prolaza, unutrašnja (14) na tipičnoj vrijednosti od 2 prolaza
    [TestMethod]
    [TestCategory("WhiteBox")]
    [TestProperty("Autor", "Tarik")]
    public async Task DetermineCharge_TriCijeneDvaSata_SvakiSatPoSvojojCijeni()
    {
        // Arrange
        DodajCijenu(3m, Vrijeme(6), Vrijeme(14));
        DodajCijenu(4m, Vrijeme(14), Vrijeme(22));
        DodajCijenu(2m, Vrijeme(22), Vrijeme(6));
        Ticket karta = NovaKarta(Vrijeme(21));

        // Act
        decimal rezultat = await _servis.DetermineCharge(karta, _baza, Vrijeme(22, 30));

        // Assert
        Assert.AreEqual(6m, rezultat);
    }
}