# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Damir Muharem
* **Broj indeksa:** 20138
* **Tim / Grupa:** Grupa4 - Tim3
* **Analizirana metoda:** `ReservationController.IzracunajCijenu()`


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

Originalna logika obračuna cijene nalazila se unutar `[HttpPost] Create(...)` metode u `Controllers/ReservationController.cs` (ciklomatska kompleksnost 15 u Code Metrics, bez petlji i bez dnevnog/mjesečnog raščlanjivanja cijene). Obračun je izdvojen u samostalnu metodu `IzracunajCijenu(DateTime pocetak, DateTime kraj, PricingType tip, decimal jedinicnaCijena)` koja vraća ukupnu cijenu i listu stavki `StavkaCijene`: dnevne rezervacije obračunavaju se dan po dan uz 20% popusta za subotu i nedjelju, mjesečne mjesec po mjesec, godišnje godinu po godinu, a satne (i podrazumijevani slučaj) sat po sat. Izdvajanje omogućava izolovano testiranje i mjerenje performansi bez ovisnosti o bazi podataka ili mockovima, a metoda se uredno kompajlira i poziva direktno iz `Create` akcije.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `e7aa698`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 14 | 14 | `IzracunajCijenu`: $E - N + 2 = 41 - 29 + 2 = 14$ ($P + 1 = 13 + 1 = 14$). Poređenje za originalnu `Create`: ručno 28, Code Metrics 15 (alat ne broji grane `switch` izraza). |
| **Broj linija koda (LOC)** | - | 65 (32 izvršne) | - |
| **Indeks održavanja (MI)** | - | 44 | - |
| **Dubina nasljeđivanja / Coupling** | - | 3 (klasa) / 10 (metoda) | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):**
  ![Kontrolni graf metode IzracunajCijenu](dodatak_izvjestaju/damir_muharem/cfg_izracunaj_cijenu.png)
* **Screenshot IDE Code Metrics alata:**
  ![Code Metrics originalne Create metode](dodatak_izvjestaju/damir_muharem/code_metrics_original_create.png)
  ![Code Metrics metode IzracunajCijenu - baseline](dodatak_izvjestaju/damir_muharem/code_metrics_baseline.png)
* **Raspisane putanje u kontrolom grafu:**
  * **P1:** `1 -> 2 -> 29` (`kraj <= pocetak`)
  * **P2:** `1 -> 2 -> 3 -> 29` (`jedinicnaCijena <= 0m`)
  * **P3:** `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 9 -> 11 -> 6 -> 29` (`Daily`, radni dan)
  * **P4:** `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 10 -> 11 -> 6 -> 29` (`Daily`, subota)
  * **P5:** `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 9 -> 10 -> 11 -> 6 -> 29` (`Daily`, nedjelja)
  * **P6:** `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 29` (`Daily`, 0 prolaza petlje — teorijski/nedostupno jer `kraj > pocetak` i `Math.Ceiling` daju `dani >= 1`)
  * **P7:** `1 -> 2 -> 3 -> 4 -> 12 -> 13 -> 14 -> 15 -> 16 -> 17 -> 18 -> 17 -> 29` (`Monthly`, `mjeseci < 1`)
  * **P8:** `1 -> 2 -> 3 -> 4 -> 12 -> 13 -> 14 -> 16 -> 17 -> 18 -> 17 -> 29` (`Monthly`, `mjeseci >= 1`)
  * **P9:** `1 -> 2 -> 3 -> 4 -> 12 -> 13 -> 14 -> 16 -> 17 -> 29` (`Monthly`, 0 prolaza petlje — nedostupno jer `mjeseci >= 1`)
  * **P10:** `1 -> 2 -> 3 -> 4 -> 12 -> 19 -> 20 -> 21 -> 22 -> 23 -> 24 -> 25 -> 24 -> 29` (`Yearly`, `godine < 1`)
  * **P11:** `1 -> 2 -> 3 -> 4 -> 12 -> 19 -> 20 -> 21 -> 23 -> 24 -> 25 -> 24 -> 29` (`Yearly`, `godine >= 1`)
  * **P12:** `1 -> 2 -> 3 -> 4 -> 12 -> 19 -> 20 -> 21 -> 23 -> 24 -> 29` (`Yearly`, 0 prolaza petlje — nedostupno jer `godine >= 1`)
  * **P13:** `1 -> 2 -> 3 -> 4 -> 12 -> 19 -> 26 -> 27 -> 28 -> 27 -> 29` (`Hourly` / `default`, 1 sat)
  * **P14:** `1 -> 2 -> 3 -> 4 -> 12 -> 19 -> 26 -> 27 -> 29` (`Hourly` / `default`, 0 prolaza petlje — nedostupno jer `sati >= 1`)

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** Ciklomatska kompleksnost od 14 ukazuje na umjereno visok rizik održavanja i zahtijeva najmanje 10 dostupnih nezavisnih putanja za potpunu pokrivenost grana u testovima (od 14 teorijskih baznih putanja). Metoda kombinuje validaciju ulaza, dispečiranje po tipu tarife i četiri odvojene petlje unutar jednog bloka, što otežava čitljivost i povećava mogućnost regresije pri izmjenama cjenovnika. Dobijeni indeks održavanja treba poboljšati izdvajanjem logike u manje kohezivne pomoćne metode tokom refaktoringa.

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `c33cb6d`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) |Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | Da | / | `IzracunajCijenu_CijenaNula_VracaNuluIPraznuListu`, `IzracunajCijenu_DailyJedanRadniDan_NaplacujePunuCijenu`, `IzracunajCijenu_DailySubota_PrimjenjujeVikendPopust`, `IzracunajCijenu_MonthlyIstiMjesec_NaplacujeJedanMjesec`, `IzracunajCijenu_YearlyIstaGodina_NaplacujeJednuGodinu`, `IzracunajCijenu_HourlyPolaSata_ZaokruzujeNaJedanSat` |
| **Branch (Decision) coverage** | Da | / | Svi testovi iznad + `IzracunajCijenu_DailyNedjelja_PrimjenjujeVikendPopust`, `IzracunajCijenu_MonthlyJedanMjesec_JedanProlazPetlje`, `IzracunajCijenu_YearlyJednaGodina_JedanProlazPetlje`, `IzracunajCijenu_NepoznatTip_KoristiSatniObracun` |
| **Condition coverage** | Da | / | `IzracunajCijenu_KrajJednakPocetku_VracaNuluIPraznuListu`, `IzracunajCijenu_CijenaNula_VracaNuluIPraznuListu`, `IzracunajCijenu_DailyJedanRadniDan_NaplacujePunuCijenu`, `IzracunajCijenu_DailySubota_PrimjenjujeVikendPopust`, `IzracunajCijenu_DailyNedjelja_PrimjenjujeVikendPopust` |
| **MCDC coverage** | Da | / | Isti skup kao za Condition coverage (svaki atomski uslov u oba složena `||` izraza nezavisno mijenja ishod odluke) |
| **Loop coverage** | Da | / | `IzracunajCijenu_DailyJedanRadniDan_NaplacujePunuCijenu`, `IzracunajCijenu_DailyDvaRadnaDana_DvaProlazaPetlje`, `IzracunajCijenu_DailyPetakDoPonedjeljka_Vraca26KM`, `IzracunajCijenu_DailyGranicePetlje_TacanObracun`, `IzracunajCijenu_MonthlyTriMjeseca_TriProlazaPetlje`, `IzracunajCijenu_YearlyDvijeGodine_DvaProlazaPetlje`, `IzracunajCijenu_HourlyViseSati_TacanBrojProlaza` (slučaj 0 prolaza pokriven ranim izlazom jer je unutar petlji brojač uvijek `>= 1`) |
| **Data flow coverage** | Da | / | `IzracunajCijenu_KrajJednakPocetku_VracaNuluIPraznuListu`, `IzracunajCijenu_DailyJedanRadniDan_NaplacujePunuCijenu`, `IzracunajCijenu_DailySubota_PrimjenjujeVikendPopust`, `IzracunajCijenu_DailyNedjelja_PrimjenjujeVikendPopust`, `IzracunajCijenu_MonthlyIstiMjesec_NaplacujeJedanMjesec`, `IzracunajCijenu_MonthlyJedanMjesec_JedanProlazPetlje`, `IzracunajCijenu_YearlyIstaGodina_NaplacujeJednuGodinu`, `IzracunajCijenu_YearlyJednaGodina_JedanProlazPetlje` |
| **Path coverage** | Da (djelimično) | Petlje imaju varijabilan broj iteracija; pokrivene su sve dostupne nezavisne bazne putanje (10/14), dok su P6, P9, P12 i P14 strukturno nedostupne. | `IzracunajCijenu_KrajJednakPocetku_VracaNuluIPraznuListu` do `IzracunajCijenu_HourlyPolaSata_ZaokruzujeNaJedanSat` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `IzracunajCijenu_KrajJednakPocetku_VracaNuluIPraznuListu` | `2027-06-07 10:00`, `2027-06-07 10:00`, `Daily`, `10` | `0 KM`, `0` stavki | P1: `1 -> 2 -> 29` |
| **TC-02** | `IzracunajCijenu_CijenaNula_VracaNuluIPraznuListu` | `2027-06-07`, `+1 dan`, `Daily`, `0` | `0 KM`, `0` stavki | P2: `1 -> 2 -> 3 -> 29` |
| **TC-03** | `IzracunajCijenu_DailyJedanRadniDan_NaplacujePunuCijenu` | pon `2027-06-07`, `+1 dan`, `Daily`, `10` | `10 KM`, `1` stavka (`"Dan"`) | P3: `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 9 -> 11 -> 6 -> 29` |
| **TC-04** | `IzracunajCijenu_DailySubota_PrimjenjujeVikendPopust` | sub `2026-12-19`, `+1 dan`, `Daily`, `10` | `8 KM`, `1` stavka (`"Dan (vikend -20%)"`) | P4: `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 10 -> 11 -> 6 -> 29` |
| **TC-05** | `IzracunajCijenu_DailyNedjelja_PrimjenjujeVikendPopust` | ned `2026-12-20`, `+1 dan`, `Daily`, `10` | `8 KM`, `1` stavka (`"Dan (vikend -20%)"`) | P5: `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 9 -> 10 -> 11 -> 6 -> 29` |
| **TC-06** | `IzracunajCijenu_DailyDvaRadnaDana_DvaProlazaPetlje` | pon `2027-06-07`, `+2 dana`, `Daily`, `10` | `20 KM`, `2` stavke | Loop Daily (2 prolaza) |
| **TC-07** | `IzracunajCijenu_DailyPetakDoPonedjeljka_Vraca26KM` | pet `2026-12-18`, pon `2026-12-21`, `Daily`, `10` | `26 KM`, `3` stavke | Loop Daily (3 prolaza, mix radni + vikend) |
| **TC-08** | `IzracunajCijenu_DailyGranicePetlje_TacanObracun` | pon `2027-06-07`, `+7/14/15/16 dana`, `Daily`, `10` | `66 / 132 / 142 / 152 KM` | Loop Daily ($m < n, n-1, n, n+1$) |
| **TC-09** | `IzracunajCijenu_MonthlyIstiMjesec_NaplacujeJedanMjesec` | `2027-06-07`, `2027-06-20`, `Monthly`, `50` | `50 KM`, `1` stavka | P7: `1 -> 2 -> 3 -> 4 -> 12 -> 13 -> 14 -> 15 -> 16 -> 17 -> 18 -> 17 -> 29` |
| **TC-10** | `IzracunajCijenu_MonthlyJedanMjesec_JedanProlazPetlje` | `2027-06-07`, `2027-07-07`, `Monthly`, `50` | `50 KM`, `1` stavka | P8: `1 -> 2 -> 3 -> 4 -> 12 -> 13 -> 14 -> 16 -> 17 -> 18 -> 17 -> 29` |
| **TC-11** | `IzracunajCijenu_MonthlyTriMjeseca_TriProlazaPetlje` | `2027-06-07`, `2027-09-07`, `Monthly`, `50` | `150 KM`, `3` stavke | Loop Monthly (3 prolaza) |
| **TC-12** | `IzracunajCijenu_YearlyIstaGodina_NaplacujeJednuGodinu` | `2027-01-10`, `2027-06-10`, `Yearly`, `200` | `200 KM`, `1` stavka | P10: `1 -> 2 -> 3 -> 4 -> 12 -> 19 -> 20 -> 21 -> 22 -> 23 -> 24 -> 25 -> 24 -> 29` |
| **TC-13** | `IzracunajCijenu_YearlyJednaGodina_JedanProlazPetlje` | `2027-06-07`, `2028-06-07`, `Yearly`, `200` | `200 KM`, `1` stavka | P11: `1 -> 2 -> 3 -> 4 -> 12 -> 19 -> 20 -> 21 -> 23 -> 24 -> 25 -> 24 -> 29` |
| **TC-14** | `IzracunajCijenu_YearlyDvijeGodine_DvaProlazaPetlje` | `2027-06-07`, `2029-06-07`, `Yearly`, `200` | `400 KM`, `2` stavke | Loop Yearly (2 prolaza) |
| **TC-15** | `IzracunajCijenu_HourlyPolaSata_ZaokruzujeNaJedanSat` | `2027-06-07 10:00`, `+30 min`, `Hourly`, `2` | `2 KM`, `1` stavka | P13: `1 -> 2 -> 3 -> 4 -> 12 -> 19 -> 26 -> 27 -> 28 -> 27 -> 29` |
| **TC-16** | `IzracunajCijenu_HourlyViseSati_TacanBrojProlaza` | `2027-06-07 10:00`, `+120/255/1440 min`, `Hourly`, `2` | `4 / 10 / 48 KM` | Loop Hourly ($2, m < n, n$) |
| **TC-17** | `IzracunajCijenu_NepoznatTip_KoristiSatniObracun` | `2027-06-07 10:00`, `+2 h`, `(PricingType)99`, `3` | `6 KM`, `2` stavke | Default `else` grana (čvor `19 -> 26`) |
| **TC-18** | `CreatePost_NemaCijeneZaDaily_ObracunavaPoSatnojTarifi` | `Daily` bez cjenovnika, satna `2 KM`, 2 dana | `Price = 96` u sesiji | Regresioni test za ispravljen fallback u `Create` |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
![Test Explorer](dodatak_izvjestaju/damir_muharem/test_runner_coverage.png)
![Code Coverage po metodama](dodatak_izvjestaju/damir_muharem/code_coverage.png)
![Fine Code Coverage - linije i grane](dodatak_izvjestaju/damir_muharem/fine_code_coverage.png)


---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `Mjerenje.cs (Stopwatch + GC.GetAllocatedBytesForCurrentThread(), medijan od 7 serija x 50000 iteracija, zagrijavanje 1000, Release mod, 14 dana Daily)`


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `c33cb6d` | Početno stanje metode | 0,75 µs | 1000 B | 14 | 44 |
| **1. Izmještanje nepromjenjivog izraza iz petlje** | `035a32b` | Vikend cijena (`jedinicnaCijena * 0.8m`) računa se jednom prije `for` petlje umjesto pri svakom vikend danu. | 0,53 µs | 1000 B | 14 | 43 |
| **2. Keširanje ponovljenog pristupa svojstvu** | `2de6c7f` | Svojstvo `dan.DayOfWeek` očitava se jednom po iteraciji u lokalnu varijablu `danUSedmici` umjesto dvaput u uslovu. | 0,51 µs | 1000 B | 14 | 43 |
| **3. Prealokacija kapaciteta kolekcije** | `1eb53cd` | Lista `List<StavkaCijene>` inicijalizuje se s unaprijed poznatim kapacitetom kako bi se izbjegle višestruke realokacije internog niza. | 0,48 µs | 840 B | 14 | 41 |

*(Screenshotovi mjerenja i metrika:)*
![Rezultati mjerenja u Release modu](dodatak_izvjestaju/damir_muharem/tuning_rezultati.png)
![Code Metrics nakon code tuninga](dodatak_izvjestaju/damir_muharem/code_metrics_nakon_tuninga.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `1eb53cd`
 **Kratka analiza (maksimalno 4 rečenice):** Vrijeme izvršavanja smanjeno je sa 0,75 µs na 0,48 µs (−36%, najveći pad u koraku 1 na 0,53 µs), dok je alocirana memorija u koraku 3 pala sa 1000 B na 840 B (−160 B, odnosno −16%). Prve dvije izmjene prvenstveno eliminišu suvišne ponovljene operacije unutar petlje, dok prealokacija kapaciteta liste direktno uklanja međualokacije internog niza pri dodavanju stavki. Ciklomatska kompleksnost ostala je nepromijenjena (14) jer nijedna primijenjena tehnika nije uvodila nova grananja. Indeks održavanja ostao je na približno istom nivou uz minimalnu promjenu broja linija koda.

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `c8215a0`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Replace a magic number with a named constant | Sekcija 2.A – *Replace a magic number with a named constant* | Brojevi `0.8m`, `12`, `1` i tekstualne oznake stavki zamijenjeni su imenovanim konstantama (`VikendFaktor`, `MjeseciUGodini`, `MinimalniBrojPerioda`, `Oznaka*`). |
| **2.** | Move a complex boolean expression into a well-named boolean function | Sekcija 2.B – *Move a complex boolean expression into a well-named boolean function* | Uslov provjere subote i nedjelje izdvojen je u metodu `JeVikend(DayOfWeek dan)`. |
| **3.** | Extract a routine | Sekcija 2.C – *Extract a routine* (Razlog: *A routine is too long*) | Obračun dnevnih rezervacija izdvojen je u `IzracunajDnevneStavke`, uz očuvanje svih tuning optimizacija. |
| **4.** | Combine similar routines by parameterizing them | Sekcija 2.C – *Combine similar routines by parameterizing them* (Razlog: *Code is duplicated*) | Tri slične petlje (`Monthly`, `Yearly`, `Hourly`/`default`) objedinjene su u parametrizovanu metodu `IzracunajUniformneStavke` sa `static` lambda izrazima. |
| **5.** | Substitute a simple algorithm for a complex algorithm | Sekcija 2.C – *Substitute a simple algorithm for a complex algorithm* | Uslovi `if (mjeseci < 1)` / `if (godine < 1)` zamijenjeni su sa `Math.Max`, a `if-else if` lanac tipova `switch` izrazom. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 14 | 3 | -11 |
| **Broj linija koda (LOC)** | 77 (40 izvršnih) | 30 (6 izvršnih) | -47 (-34 izvršnih) |
| **Indeks održavanja (MI)** | 41 | 64 | +23 |

 **Screenshot finalnog stanja Code Metrics alata:**
  ![Code Metrics finalno stanje](dodatak_izvjestaju/damir_muharem/code_metrics_final.png)

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** Refaktoring je značajno smanjio ciklomatsku kompleksnost glavne metode `IzracunajCijenu` (na 3 po mjerenju IDE alata, odnosno 6 uz ručno brojanje grana `switch` izraza) i razdvojio odgovornosti u manje, lako čitljive pomoćne metode. Uklanjanje dupliciranih petlji i magičnih brojeva podiglo je indeks održavanja i olakšalo buduće dodavanje novih tarifa bez izmjene postojeće logike. Sva tri poboljšanja performansi iz faze tuninga zadržana su bez utjecaja na funkcionalnost, što potvrđuje prolazak svih unit testova i testa ekvivalencije.
