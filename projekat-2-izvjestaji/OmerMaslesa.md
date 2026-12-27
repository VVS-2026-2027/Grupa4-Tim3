# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Omer Masleša
* **Broj indeksa:** 19611 
* **Tim / Grupa:** Grupa 4 – Tim 3
* **Analizirana metoda:** `CardPaymentViewModel.Validate()`

> **Napomena:** Klasu `CardPaymentViewModel` trenutno ne koristi nijedan tok aplikacije, koriste je samo testovi. Tuning varijante su `Validate1`–`Validate3`, refaktorisana varijanta je `Validate4` s pomoćnom metodom `IsValidCardNumber`. Dokazi (slike, logovi) nalaze se u `dodatak_izvjestaju/omer_maslesa`.

---

## 0. Proširenje metode

Prije proširenja `Validate` nije imala petlju i imala je CC 6, što je ispod traženog minimuma od 7. Postojeća pomoćna metoda `PassesLuhnCheck` je spojena u `Validate`: metoda sada ima petlju (od zadnje cifre prema prvoj, svaka druga cifra se udvostručava, ako je rezultat veći od 9 oduzima se 9) i računanje (suma djeljiva sa 10). Uz to broj kartice mora imati 13 do 19 cifara. CC je time porastao sa 6 na 9 (commit `d1c85d7`), a uz to je zadržana provjera isteka roka (`MM/YY`).

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `2a23958` (nakon čega je u `d1c85d7` spojen Luhn)

### 1.1. Poređenje ručnog proračuna i IDE alata

Stanje metode nakon proširenja (`d1c85d7`, `validate CC9-omaslesa1.png`):

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `9` | `9` | Identično: graf 21 − 14 + 2 = 9, odluke 8 + 1 = 9 |
| **Broj linija koda (LOC)** | - | `32` (source), `19` (executable) | - |
| **Indeks održavanja (MI)** | - | `50` | - |
| **Dubina nasljeđivanja / Coupling** | - | `1` (klasa) / `8` (Class Coupling metode) | - |

Ostala stanja metode `Validate`:

| Stanje | Ručni proračun | Code Metrics | MI | Napomena |
| :--- | :---: | :---: | :---: | :--- |
| Prije proširenja (`validate CC6-omaslesa1.png`) | `6` | `6` | `58` | Odluke: `if` sa dva `\|\|` (3), `match.Success`, istek roka (ukupno 5, pa 5 + 1) |
| Bazna `Validate` u `b3ded81` (`validate1-3.png`) | `11` | `11` | `50` | Dodana su dva operatora `??` (`CardNumber ?? string.Empty` i `ExpiryDate ?? string.Empty`). Code Metrics svaki `??` broji kao odluku, pa 10 + 1 = 11 |

Ručni proračun i Code Metrics se slažu u sva tri stanja. Razlika između 9 i 11 ne dolazi od alata, nego od dvije null-zaštite dodane u `b3ded81` (u baznu metodu i sve tuning varijante). Kod `null` ulaza prije je bacan `NullReferenceException`, a sada se vraća greška validacije.

### 1.2. Kontrolni graf i IDE Code Metrics
* **Kontrolni graf (CFG za stanje `d1c85d7`, CC 9):**
  ![McCabe kontrolni graf](./dodatak_izvjestaju/omer_maslesa/mcabe-graf-omaslesa1.jpg)
* **Screenshotovi IDE Code Metrics alata:**
  ![Code Metrics CC6](./dodatak_izvjestaju/omer_maslesa/validate%20CC6-omaslesa1.png)
  ![Code Metrics CC9](./dodatak_izvjestaju/omer_maslesa/validate%20CC9-omaslesa1.png)
  ![Code Metrics Validate1-3](./dodatak_izvjestaju/omer_maslesa/validate1-3.png)
* **Raspisane putanje u kontrolnom grafu:** Petlja (`petlja`) je `2 → 3 → 6 → 2` za neparnu cifru s desna, odnosno `2 → 3 → 4 → 6 → 2` za parnu cifru, ili `2 → 3 → 4 → 5 → 6 → 2` kada je udvostručena cifra veća od 9; ponavlja se za svaku cifru.
  * `P1`: `1 → 2 → 7 → 10 → 11 → 12 → 14` (prazan broj, važeći datum)
  * `P2`: `1 → petlja → 2 → 7 → 10 → 11 → 12 → 14` (broj kraći od 13 cifara, važeći datum)
  * `P3`: `1 → petlja → 2 → 7 → 10 → 11 → 14` (broj kraći od 13 cifara, datum ne prolazi format)
  * `P4`: `1 → petlja → 2 → 7 → 8 → 10 → 11 → 12 → 14` (duži od 19 cifara)
  * `P5`: `1 → petlja → 2 → 7 → 8 → 9 → 10 → 11 → 12 → 14` (suma nije djeljiva sa 10, važeći datum)
  * `P6`: `1 → petlja → 2 → 7 → 8 → 9 → 10 → 11 → 12 → 13 → 14` (neispravan broj i istekla kartica)
  * `P7`: `1 → petlja → 2 → 7 → 8 → 9 → 11 → 12 → 14` (važeći broj, važeći datum)
  * `P8`: `1 → petlja → 2 → 7 → 8 → 9 → 11 → 14` (važeći broj, datum ne prolazi format)
  * `P9`: `1 → petlja → 2 → 7 → 8 → 9 → 11 → 12 → 13 → 14` (važeći broj, istekla kartica)

  Zbog petlje je broj svih puteva neograničen, pa se koristi osnovni skup od 9 nezavisnih puteva (V(G) = 9). Svaki od putova `P2`–`P9` može proći i granom `4 → 5` (udvostručena cifra veća od 9), što je posebno pokriveno u 2.2.

### 1.3. Diskusija kvaliteta koda
**Kratka analiza:** Spajanje Luhn provjere i provjere isteka u jednu metodu podiglo je CC sa 6 na 9, a MI je pao sa 58 na 50. Nakon dodavanja `??` zaštita CC je 11, što znači da metoda ima mnogo grana i zahtijeva ciljane testove petlje i svake odluke. Zato je izdvajanje Luhn logike u zasebnu metodu opravdano (poglavlje 4).

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `4d7d1e0` (ažurirani komentari: `90fb661`)

### 2.1. Primijenjene tehnike i pokrivenost

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Obuhvat iskaza/linija** | `Da` | / | `CardPaymentViewModel_BrojSaCrticama_UklanjaCrtice_BezGreske` |
| **Obuhvat grana/odluka** | `Da` | / | `CardPaymentViewModel_UdvostrucenaCifraVecaOdDeset_OduzimaDevet_BezGreske`, `CardPaymentViewModel_DatumBezKoseCrte_PreskaceProvjeruIsteka`, `CardPaymentViewModel_IstekUTekucemMjesecu_NijeIstekla` |
| **Obuhvat uslova** | `Da` | / | `CardPaymentViewModel_UsloviZaBroj_SvakiUslovImaTrueIFalse` |
| **MCDC** | `Da` | / | `CardPaymentViewModel_MCDC_SvakiUslovSamostalnoMijenjaIshod` |
| **Obuhvat petlji** | `Da` | / | `CardPaymentViewModel_PrazanBroj_PetljaNulaProlaza_VracaGreskuZaBroj`, `..._JednaCifra_PetljaJedanProlaz_...`, `..._DvijeCifre_PetljaDvaProlaza_...`, `..._ŠesnaestCifara_PetljaMManjeOdN_...`, `..._GraniceDuzine_PetljaNMinusJedanNNPlusJedan` |
| **Obuhvat toka podataka** | `Da` | / | `CardPaymentViewModel_SumaNijeDjeljivaSaDeset_TokPodatakaSum_VracaGreskuZaBroj` |
| **Obuhvat puteva** | `Da` | Svih puteva je neograničeno mnogo zbog petlje, pa je pokriven osnovni skup od 9 nezavisnih puteva (`P1`–`P9`) | testovi `TC-01`–`TC-11` iz 2.2 |

### 2.2. Dizajnirani testni slučajevi (pregled)

Svi nazivi počinju sa `CardPaymentViewModel_`. Gdje nije drugačije navedeno, datum isteka je u budućnosti.

| ID testa | Naziv unit test metode | Ulazni parametri | Očekivani izlaz | Putanja |
| :--- | :--- | :--- | :--- | :---: |
| **TC-01** | `PrazanBroj_PetljaNulaProlaza_VracaGreskuZaBroj` | `""` | Greška za `CardNumber` | `P1` |
| **TC-02** | `JednaCifra_PetljaJedanProlaz_VracaGreskuZaBroj` | `"5"` | Greška za `CardNumber` | `P2` |
| **TC-03** | `DvijeCifre_PetljaDvaProlaza_VracaGreskuZaBroj` | `"18"` | Greška za `CardNumber` | `P2` (sa `4`) |
| **TC-04** | `NeispravanBrojINeispravanFormatDatuma_SamoGreskaZaBroj` | `"123"`, `"1229"` | Samo greška za `CardNumber` | `P3` |
| **TC-05** | `GraniceDuzine_PetljaNMinusJedanNNPlusJedan` (red sa 20 cifara) | `"00004111111111111111"` | Greška za `CardNumber` | `P4` |
| **TC-06** | `SumaNijeDjeljivaSaDeset_TokPodatakaSum_VracaGreskuZaBroj` | `"4012888888881882"` | Greška za `CardNumber` | `P5` (sa `5`) |
| **TC-07** | `NeispravanBrojIIstekla_VracaObjeGreskeRedom` | `"4111111111111112"`, istekao datum | 2 greške (`CardNumber`, pa `ExpiryDate`) | `P6` |
| **TC-08** | `ŠesnaestCifara_PetljaMManjeOdN_BezGreske` | `"4111111111111111"` | Bez grešaka | `P7` |
| **TC-09** | `DatumBezKoseCrte_PreskaceProvjeruIsteka` | `"4111111111111111"`, `"1229"` | Bez grešaka | `P8` |
| **TC-10** | `IsteklaKartica_VracaGreskuZaIstek` (postojeći test) | `"4111111111111111"`, istekao datum | Greška za `ExpiryDate` | `P9` |
| **TC-11** | `UdvostrucenaCifraVecaOdDeset_OduzimaDevet_BezGreske` | `"5555555555554444"` | Bez grešaka | `P7` sa granom `4 → 5` |

### 2.3. Dokaz izvršavanja
`dotnet test` rezime (finalno stanje, uključujući test ekvivalentnosti verzija): `total: 439, failed: 0, succeeded: 436, skipped: 3, duration: 6.6s`; `Build succeeded` (bez grešaka, 5 upozorenja koja nisu vezana za ovu metodu).

Pokrivenost klase `CardPaymentViewModel` (Fine Code Coverage): linije `98.8%` (165 pokriveno, 2 nepokrivene), grane `91.5%` (108 od 118). Po metodama (Visual Studio Code Coverage): `Validate` i `Validate1`–`Validate4` imaju `100%` linija, a `IsValidCardNumber` `93.5%`.

![Code Coverage](./dodatak_izvjestaju/omer_maslesa/coverage.png)
![Code Coverage po metodama](./dodatak_izvjestaju/omer_maslesa/coverage_po_metodama.png)
![Test Runner](./dodatak_izvjestaju/omer_maslesa/testovi.png)

---

## 3. Code Tuning (optimizacija performansi)

**Alat korišten za mjerenje:** zajednička klasa `Mjerenje` (zajednički projekat `Mjerenje-Kerim`, moj dio je `MjerenjeOmer.cs`), `Release`, medijan 7 serija po 5000 iteracija. Ulaz u mjerenju: `CardNumber = "4111-1111-1111-1111"`, `ExpiryDate = "12/29"`. Svaka verzija se izvršava do kraja (`.ToList()`), jer su `Validate` metode iteratori; isti fiksni trošak `ToList()` je u svim verzijama, pa su razlike uporedive.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git commit hash | Opis izmjene | Vrijeme ($\mu s$) | Memorija (B) | McCabe | MI |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (`Validate`)** | `b3ded81` | Bazna metoda: Luhn u petlji, `Replace`, `int.Parse`, `Regex.Match`, null-zaštite `??`. | `0.94` | `1080` | `11` | `50` |
| **1. `Validate1`** | `b3ded81` | `int.Parse(c.ToString())` zamijenjen sa `c - '0'`. | `0.71` | `696` | `11` | `50` |
| **2. `Validate2`** | `b3ded81` | Razmaci i crtice se preskaču u petlji umjesto poziva `Replace`. | `0.69` | `640` | `13` | `48` |
| **3. `Validate3`** | `b3ded81` | Regex je `static` polje, mjesec i godina se čitaju direktno iz teksta. | `0.32` | `72` | `14` | `47` |

Sve četiri verzije dodane su u jednom commitu (`b3ded81`), pa je hash isti u svim redovima. Brojke vremena i memorije su iz drugog mjerenja (`mjerenje2.novo.png`), a CC i MI iz Code Metrics (`validation4.png`).

![Mjerenje, drugo pokretanje](./dodatak_izvjestaju/omer_maslesa/mjerenje2.novo.png)
![Code Metrics Validate – Validate4](./dodatak_izvjestaju/omer_maslesa/validation4.png)

### 3.2. Diskusija (performanse i kvalitet koda)
**Git commit hash sa implementiranim promjenama:** `b3ded81`

**Kratka analiza:** Vrijeme je palo sa `0.94 µs` na `0.32 µs` (za oko 66%), a alokacija sa `1080 B` na `72 B` (za oko 93%). Prva tehnika (`c - '0'`) uklanja string po cifri (`-384 B`, vrijeme oko `-24%`), druga štedi samo `56 B` i gotovo ne mijenja vrijeme (`0.71` i `0.69 µs`) jer ulaz ima samo crtice, pa `Replace(" ", "")` vraća isti string, a treća daje najveći dobitak (`-568 B`, vrijeme oko `-54%`) jer se izbjegava `Regex.Match` sa objektom i grupama. Cijena je rast CC sa 11 na 14 i pad MI sa 50 na 47. `Validate2` ima CC 13 jer preskakanje razmaka dodaje dvije odluke (`if` i `||`), a `Validate3` ima još jednu (provjera dužine datuma prije regexa).

**Napomena (ponovljivost mjerenja):** Mjerenje je pokrenuto četiri puta. Prvo (prije dodavanja `Validate4`) dalo je `2.98`, `1.53`, `1.54` i `0.51 µs` za bazu, `Validate1`, `Validate2` i `Validate3`. Preostala tri pokretanja uključuju i `Validate4`, a bazna je u njima imala `1.01`, `0.94` i `1.32 µs`. Memorija je u svim pokretanjima identična (`1080`, `696`, `640`, `72`, `72 B`) i redoslijed verzija je isti, a apsolutna vremena se razlikuju zbog stanja računara. U tabelama su zato brojke iz jednog pokretanja (`mjerenje2.novo.png`), jer sve verzije moraju biti iz iste sesije.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `cfa66af` (mjerenje i prilagođena putanja za merge: `c52cc30`)

Refaktoring polazi od `Validate3` (zadnja verzija iz tuninga), a rezultat je nova metoda `Validate4`. `Validate3` je ostala netaknuta da bi se mogla mjeriti i testirati. U ranijem commitu `a28b8ea` refaktoring je prvo urađen unutar `Validate3`; to je ispravljeno u `cfa66af` jer zadatak traži da svaka izmjena ide u novu metodu.

Spajanje `PassesLuhnCheck` u `Validate` (poglavlje 0) bilo je proširenje da metoda ispuni uslove zadatka (petlja, računanje, CC najmanje 7), a izdvajanje u `IsValidCardNumber` je refaktoring.

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu | Uticaj na metrike |
| :---: | :--- | :--- | :--- | :--- |
| **1.** | Extract Method (izdvajanje rutine) | *Extract a routine* (razlog: *A routine is too long*), C. Routine Level | Luhn petlja iz `Validate3` izdvojena u `private static bool IsValidCardNumber(string? cardNumber)`. | `Validate`: petlja (5 odluka) i `??` nad brojem kartice (1) odlaze iz metode, `-6`; pomoćna metoda dobija petlju (`+5`) |
| **2.** | Složeni logički izraz u imenovanu funkciju | *Move a complex boolean expression into a well-named boolean function*, B. Statement Level | Uslov (13–19 cifara i suma djeljiva sa 10) premješten u povratnu vrijednost metode `IsValidCardNumber`. | `Validate`: `if` sa dva `\|\|` (3 odluke) postaje `if (!IsValidCardNumber(...))` (1 odluka), `-2`; pomoćna metoda dobija dva `&&`, `+2` |
| **3.** | Rani povratak (guard clause) | *Return as soon as you know the answer instead of assigning a return value within nested if-then-else statements*, B. Statement Level | U `IsValidCardNumber` rani `return false` za prazan broj i za znak koji nije cifra. | `Validate`: bez promjene; pomoćna metoda `+2` (dvije nove odluke) |

Zbir promjena: `Validate` `14 - 6 - 2 = 6`, a `IsValidCardNumber` `1 + 5 + 2 + 2 = 10`, što se slaže sa Code Metrics. Razlaganje po koracima je analitičko (Code Metrics je mjeren samo prije i poslije cijelog refaktoringa).

Treća izmjena mijenja ponašanje: znak koji nije cifra sada daje grešku za `CardNumber`, a ranije je bacao izuzetak ili davao pogrešnu sumu.

### 4.2. Poređenje metrika (poslije tuninga i poslije refaktoringa)

| Metrika (Code Metrics) | Poslije tuninga (`Validate3`) | Poslije refaktoringa (`Validate4`) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost** | `14` | `6` (`Validate4`), `10` (`IsValidCardNumber`) | `-8` na glavnoj metodi |
| **Linije koda (Source / Executable)** | `41` / `23` | `23` / `9` (`Validate4`), `42` / `20` (`IsValidCardNumber`) | `-18` / `-14` na glavnoj metodi |
| **Indeks održavanja** | `47` | `59` (`Validate4`), `52` (`IsValidCardNumber`) | `+12` na glavnoj metodi |

**Screenshot finalnog stanja Code Metrics alata:**
![Code Metrics poslije refaktoringa](./dodatak_izvjestaju/omer_maslesa/validation4.png)

**Mjerenje poslije refaktoringa** (isti uslovi i isto pokretanje kao u poglavlju 3, `mjerenje2.novo.png`): `Validate4`: `0.33 µs`, `72 B`, a `Validate3`: `0.32 µs`, `72 B`. U tri pokretanja `Validate4` je bila `0.01`–`0.05 µs` sporija od `Validate3` (`0.33`, `0.33` i `0.37` prema `0.32 µs`), što odgovara cijeni dodatnog poziva metode i dvije dodatne provjere u `IsValidCardNumber`; memorija je ista (`72 B`). Refaktoring zato praktično nije promijenio performanse.

### 4.3. Zaključak o refaktoringu
**Kratka analiza:** CC glavne metode pao je sa 14 na 6, a MI porastao sa 47 na 59. Zbir CC obje metode je 16, jer pomoćna metoda ima CC 10 zbog dva dodana rana povratka i dvije `&&` odluke u povratnoj vrijednosti, pa cilj od 6 + 6 nije postignut. Glavna metoda je znatno čitljivija, a Luhn logika se sada može testirati i mijenjati odvojeno.

---

## Dodatak: pregled commitova (grana `projekat-2-omaslesa1`)

| Hash | Poruka commita | Dio zadatka |
| :---: | :--- | :--- |
| `2a23958` | Spisak white box metoda | Polazna tačka (iz `projekat-2`) |
| `d1c85d7` | validate: spojen Luhn | Proširenje metode, CC 9 |
| `4d7d1e0` | white box testovi | White box testovi |
| `80219a1` | mcabe graf za validate | Kontrolni graf |
| `aa4202c` | dodano cc6 i cc9 za validate | Screenshotovi Code Metrics |
| `b3ded81` | tuning: dodane Validate1-Validate3 i Release mjerenja | Code tuning |
| `90fb661` | Poboljsani komentari za whitebox testove | White box testovi (komentari) |
| `a28b8ea` | refactor: izdvojen IsValidCardNumber, uskladjeni testovi | Prvi refaktoring (unutar `Validate3`, kasnije ispravljen) |
| `cfa66af` | ispravljeno: refaktoring u Validate4 (IsValidCardNumber) i test ekvivalentnosti verzija | Refaktoring u novoj metodi `Validate4` |
| `c52cc30` | mjerenje: prepravljena putanja za merge (Mjerenje-Kerim), dodan MjerenjeOmer sa Validate4 | Mjerenje poslije refaktoringa |
| `99654c6` | ociscen komentar Validate4 i test ekvivalentnosti | Čišćenje komentara (bez promjene ponašanja) |