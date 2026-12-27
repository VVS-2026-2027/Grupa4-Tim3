# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Kerim Mujkanović
* **Broj indeksa:** 19848
* **Tim / Grupa:** Grupa4-Tim3
* **Analizirana metoda:** `BuildParkingStatsAsync (Controllers/ReportController.cs)` 


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode 240c38f

Metoda za izračun statistike parkinga je proširena dopunom uslova za preskakanje karata, tako da se osim otkazanih sada izuzimaju i neplaćene karte. Ovim je ispravljen bug u obračunu prihoda te je osigurano da u ukupan broj karata, aktivne karte, zauzetost, ukupne i mjesečne prihode, kao i trend prihoda, ulaze isključivo važeće i plaćene karte. Time je logika obračuna prihoda usklađena sa Admin dashboardom, koji koristi ekvivalentan filter. Dodavanje novog uslova povećalo je ciklomatsku složenost metode.

## 1. McCabe metrika i kontrolni graf 

**Početni Git commit hash (baseline):** `240c38f`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `14` | `14` | `Identično. Ručno: 13 odluka + 1 = 14 (E − N + 2 = 36 − 24 + 2 = 14), a alat broji svaki && i ||, petlje, if i ternarni operator na isti način.` |
| **Broj linija koda (LOC)** | - | `55 (source), 20 (executable)` | - |
| **Indeks održavanja (MI)** | - | `48` | - |
| **Dubina nasljeđivanja / Coupling** | - | `Depth of Inheritance: 3; Class Coupling: 13` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):** 

  ![CFG](dodatak_izvjestaju/ime_studenta/cfg.jpg)

  Graf ima 24 čvora i 36 grana, pa je V(G) = 36 − 24 + 2 = 14. Svaki uslov (`&&`, `||`) predstavljen je zasebnim čvorom, a `continue` je grana nazad na čvor N4.

  

* **Screenshot IDE Code Metrics alata:**

  ![Code Metrics](dodatak_izvjestaju/ime_studenta/code_metrics.png)

* **Raspisane putanje u kontrolom grafu:**

| Putanja | Scenarij | Čvorovi |
| :--- | :--- | :--- |
| P1 | Nema parkinga | 1-2-24 |
| P2 | Parking bez karata, `totalSpots` ≤ 0 | 1-2-3-4-18-20-22-23-2-24 |
| P3 | Parking bez karata, `totalSpots` > 0 | 1-2-3-4-18-20-21-23-2-24 |
| P4 | Otkazana karta | 1-2-3-4-5-4-18-20-22-23-2-24 |
| P5 | Neplaćena karta | 1-2-3-4-5-6-4-18-20-22-23-2-24 |
| P6 | Važeća karta, `IssuedAt` > `now`, nije ovaj ni prošli mjesec | 1-2-3-4-5-6-7-8-12-15-4-18-20-22-23-2-24 |
| P7 | Važeća, bez `ExpiresAt`, ovaj mjesec | 1-2-3-4-5-6-7-8-9-11-12-13-14-4-18-20-22-23-2-24 |
| P8 | Važeća, `ExpiresAt` ≥ `now`, isti mjesec, druga godina | 1-2-3-4-5-6-7-8-9-10-11-12-13-15-4-18-20-22-23-2-24 |
| P9 | Važeća, istekla, prošli mjesec iste godine | 1-2-3-4-5-6-7-8-9-10-12-15-16-17-4-18-19-20-21-23-2-24 |
| P10 | Prošli mjesec, ali druga godina | 1-2-3-4-5-6-7-8-9-10-12-15-16-4-18-20-22-23-2-24 |
| P11 | Prošli mjesec > 0, računa se trend | vidi P9 (čvor 19) |
| P12 | Dva parkinga (povratna grana vanjske petlje) | 1-2-3-4-18-20-22-23-2-3-4-18-20-22-23-2-24 |
### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** CC od 14 je iznad uobičajene granice od 10, jer metoda u jednom prolazu učitava karte, filtrira ih, računa sume i trend te gradi model, a uslovi su ugniježđeni u dvije petlje. MI od 48 je u zelenoj zoni (iznad 20), ali ne visoko, pa je metoda još održiva, a Class Coupling od 13 pokazuje veliku zavisnost od drugih tipova. Metoda je testabilna jer ima samo jednu vanjsku zavisnost (`IParkingRepository`) koja se mocka, ali visok CC znači da je za pokrivenost svih grana potreban velik broj testova.

---
## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `2e4a055`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | / | `BuildParkingStats_NemaParkinga_VracaPrazanRezultat`, `BuildParkingStats_ViseKarataSaMjesavinom_ZbrajaSamoVazece`, `BuildParkingStats_PrihodRaste_TrendPedesetPosto` |
| **Branch (Decision) coverage** | Da | / | `BuildParkingStats_ParkingBezKarataSaMjestima_PopunjenostNula`, `BuildParkingStats_ParkingBezKarataIBezMjesta_PopunjenostNula`, `BuildParkingStats_OtkazanaKarta_JePreskocena`, `BuildParkingStats_KartaBezIstekaOvajMjesec_AktivnaBezTrenda`, `BuildParkingStats_PrihodRaste_TrendPedesetPosto`, `BuildParkingStats_VecaPopunjenostOdSto_OgranicenaNaSto` |
| **Condition coverage** | Da | / | `BuildParkingStats_OtkazanaKarta_JePreskocena`, `BuildParkingStats_NeplacenaKarta_JePreskocena`, `BuildParkingStats_KartaUBuducnosti_NijeAktivnaINijeUMjesecnomPrihodu`, `BuildParkingStats_KartaSaIstekomUBuducnosti_JeAktivna`, `BuildParkingStats_IstekaKarta_NijeAktivnaAliUlaziUPrihod`, `BuildParkingStats_IstiMjesecProslaGodina_NijeUMjesecnomPrihodu`, `BuildParkingStats_ProsliMjesecProslaGodina_NijeUPrihoduProslogMjeseca`, `BuildParkingStats_DrugiMjesecIstaGodina_UlaziSamoUUkupniPrihod` |
| **MCDC coverage** | Da | / | Uslov `IsCancelled \|\| !IsPaid`: `BuildParkingStats_OtkazanaKarta_JePreskocena`, `BuildParkingStats_NeplacenaKarta_JePreskocena`, `BuildParkingStats_KartaBezIstekaOvajMjesec_AktivnaBezTrenda`. Uslov `IssuedAt <= now && (!ExpiresAt.HasValue \|\| ExpiresAt >= now)`: `BuildParkingStats_KartaUBuducnosti_NijeAktivnaINijeUMjesecnomPrihodu`, `BuildParkingStats_KartaBezIstekaOvajMjesec_AktivnaBezTrenda`, `BuildParkingStats_KartaSaIstekomUBuducnosti_JeAktivna`, `BuildParkingStats_IstekaKarta_NijeAktivnaAliUlaziUPrihod`. Uslovi mjesec/godina: `BuildParkingStats_KartaBezIstekaOvajMjesec_AktivnaBezTrenda`, `BuildParkingStats_IstiMjesecProslaGodina_NijeUMjesecnomPrihodu`, `BuildParkingStats_DrugiMjesecIstaGodina_UlaziSamoUUkupniPrihod`, `BuildParkingStats_KartaProsliMjesec_RacunaTrendMinusStotinu`, `BuildParkingStats_ProsliMjesecProslaGodina_NijeUPrihoduProslogMjeseca` |
| **Loop coverage** | Da | Obje petlje iteriraju po kolekciji bez fiksne gornje granice, pa se testiraju scenariji 0, 1, 2 i više prolaza (granični slučajevi n−1, n, n+1 nisu primjenjivi) | Vanjska petlja: `BuildParkingStats_NemaParkinga_VracaPrazanRezultat` (0), `BuildParkingStats_KartaBezIstekaOvajMjesec_AktivnaBezTrenda` (1), `BuildParkingStats_ViseParkinga_RacunaNezavisnoPoParkingu` (3). Unutrašnja petlja: `BuildParkingStats_ParkingBezKarataSaMjestima_PopunjenostNula` (0), `BuildParkingStats_KartaBezIstekaOvajMjesec_AktivnaBezTrenda` (1), `BuildParkingStats_PrihodRaste_TrendPedesetPosto` (2), `BuildParkingStats_ViseKarataSaMjesavinom_ZbrajaSamoVazece` (5) |
| **Data flow coverage** | Da | / | Varijable `trendPercent` i `revenueLastMonth`: `BuildParkingStats_KartaBezIstekaOvajMjesec_AktivnaBezTrenda` (def `null` → upotreba), `BuildParkingStats_PrihodRaste_TrendPedesetPosto`, `BuildParkingStats_PrihodPada_TrendNegativan`, `BuildParkingStats_KartaProsliMjesec_RacunaTrendMinusStotinu` (redefinicija → upotreba). Varijabla `active` i `OccupancyPercent`: `BuildParkingStats_VecaPopunjenostOdSto_OgranicenaNaSto` |
| **Path coverage** | Da (djelimično) | Svi mogući putevi se ne mogu pokriti jer dvije ugniježđene petlje daju neograničen broj kombinacija, pa je pokriven skup putanja P1–P12 | `BuildParkingStats_ViseParkinga_RacunaNezavisnoPoParkingu`, `BuildParkingStats_ViseKarataSaMjesavinom_ZbrajaSamoVazece` i svi testovi iz tabele 2.2 |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `BuildParkingStats_NemaParkinga_VracaPrazanRezultat` | prazna lista parkinga | prazna lista | 1-2-24 (P1) |
| **TC-02** | `BuildParkingStats_ParkingBezKarataIBezMjesta_PopunjenostNula` | 1 parking, `totalSpots = 0`, nema karata | sve vrijednosti 0, `TrendPercent = null` | 1-2-3-4-18-20-22-23-2-24 (P2) |
| **TC-03** | `BuildParkingStats_ParkingBezKarataSaMjestima_PopunjenostNula` | 1 parking, `totalSpots = 10`, nema karata | popunjenost 0, aktivnih 0 | 1-2-3-4-18-20-21-23-2-24 (P3) |
| **TC-04** | `BuildParkingStats_OtkazanaKarta_JePreskocena` | otkazana plaćena karta | `TotalTickets = 0`, prihod 0 | 1-2-3-4-5-4-18-20-21-23-2-24 (P4) |
| **TC-05** | `BuildParkingStats_NeplacenaKarta_JePreskocena` | neplaćena karta | `TotalTickets = 0`, prihod 0 | ...4-5-6-4-18... (P5) |
| **TC-06** | `BuildParkingStats_KartaUBuducnosti_NijeAktivnaINijeUMjesecnomPrihodu` | važeća karta izdana sljedeći mjesec | `Active = 0`, mjesečni prihodi 0, ukupni 10 | ...7-8-12-15-4... (P6) |
| **TC-07** | `BuildParkingStats_KartaBezIstekaOvajMjesec_AktivnaBezTrenda` | karta bez isteka, izdana sada, 10 KM | `Active = 1`, prihod ovaj mjesec 10, `Trend = null`, popunjenost 10% | ...8-9-11-12-13-14-4... (P7) |
| **TC-08** | `BuildParkingStats_KartaSaIstekomUBuducnosti_JeAktivna` | `ExpiresAt` +1 h | `Active = 1` | ...8-9-10-11-12... |
| **TC-09** | `BuildParkingStats_IstekaKarta_NijeAktivnaAliUlaziUPrihod` | `ExpiresAt` u prošlosti | `Active = 0`, prihod ovaj mjesec 10 | ...8-9-10-12... |
| **TC-10** | `BuildParkingStats_IstiMjesecProslaGodina_NijeUMjesecnomPrihodu` | karta izdana prije godinu dana | `RevenueThisMonth = 0`, `TotalRevenue = 10` | ...12-13-15-4... (P8) |
| **TC-11** | `BuildParkingStats_KartaProsliMjesec_RacunaTrendMinusStotinu` | karta iz prošlog mjeseca, 10 KM | `RevenueLastMonth = 10`, `Trend = -100` | ...12-15-16-17-4-18-19-20... (P9) |
| **TC-12** | `BuildParkingStats_ProsliMjesecProslaGodina_NijeUPrihoduProslogMjeseca` | karta iz prošlog mjeseca prije godinu dana | `RevenueLastMonth = 0`, `Trend = null` | ...15-16-4... (P10) |
| **TC-13** | `BuildParkingStats_DrugiMjesecIstaGodina_UlaziSamoUUkupniPrihod` | karta iz drugog mjeseca iste godine | samo `TotalRevenue = 10` | ...12-15-4... |
| **TC-14** | `BuildParkingStats_PrihodRaste_TrendPedesetPosto` | 150 KM ovaj, 100 KM prošli mjesec | `Trend = +50`, `TotalRevenue = 250` | ...17-4-18-19-20... (P11) |
| **TC-15** | `BuildParkingStats_PrihodPada_TrendNegativan` | 50 KM ovaj, 100 KM prošli mjesec | `Trend = -50` | ...18-19-20... |
| **TC-16** | `BuildParkingStats_ViseParkinga_RacunaNezavisnoPoParkingu` | 3 parkinga, karte za dva | prihodi 10, 50 i 0 | povratna grana 23-2 (P12) |
| **TC-17** | `BuildParkingStats_ViseKarataSaMjesavinom_ZbrajaSamoVazece` | 5 karata (3 važeće, 1 otkazana, 1 neplaćena) | `Total = 3`, prihod 70, `Trend = -25` | više prolaza unutrašnje petlje |
| **TC-18** | `BuildParkingStats_VecaPopunjenostOdSto_OgranicenaNaSto` | 1 mjesto, 2 aktivne karte | popunjenost 100% | ...20-21-23... |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**

  ![Test Runner](dodatak_izvjestaju/ime_studenta/test_runner.png)

  ![Code Coverage](dodatak_izvjestaju/ime_studenta/coverage.png)
   ![Code Coverage](dodatak_izvjestaju/ime_studenta/coverage1.png)


## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread` (klasa `Mjerenje`, projekat `Mjerenje.Kerim`), Release mod bez debuggera, 100 iteracija zagrijavanja, 7 serija po 1000 iteracija, medijan serija; 200 parkinga i 20.000 karata (fiksni seed); sve verzije mjerene u jednom pokretanju.
 

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `240c38f` | Početno stanje metode `BuildParkingStatsAsync` | 22037.13 µs (22,04 ms) | 229264 B (223,9 KB) | 14 | 48 |
| **1. Izbacivanje ToList()** | `c7c841a` | Izbačen `ToList()` koji je za svaki parking pravio novu listu karata, `Where` se iterira direktno (`BuildParkingStats1`). | 34664.91 µs (34,66 ms) | 58064 B (56,7 KB) | 14 | 48 |
| **2. Rječnik umjesto prolaska kroz sve karte** | `3ac941c` | Karte se jednim prolazom grupišu po parkingu u `Dictionary`, pa se za svaki parking koristi pretraga po ključu (`BuildParkingStats2`). | 2050.26 µs (2,05 ms) | 488848 B (477,4 KB) | 17 | 45 |
| **3. Granice mjeseci računate jednom** | `1a74d3c` | Početak ovog, sljedećeg i prošlog mjeseca računa se jednom prije petlji, pa se datum karte poredi s tim granicama umjesto `Month`/`Year` i `AddMonths(-1)` po karti (`BuildParkingStats3`). | 1620.37 µs (1,62 ms) | 488848 B (477,4 KB) | 17 | 44 |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `1a74d3c`
 **Kratka analiza (maksimalno 4 rečenice):** Izbacivanje `ToList()` smanjilo je memoriju za oko 75% (229264 → 58064 B), ali je vrijeme poraslo za oko 57%, vjerovatno jer je iteracija preko `Where` iteratora po svih 20.000 karata za svaki od 200 parkinga skuplja po koraku od `ToList()`. Rječnik smanjuje broj koraka s 200 × 20.000 na oko 20.000, pa je vrijeme palo za oko 91% u odnosu na baseline, ali je memorija porasla za oko 113% zbog rječnika i lista po parkingu. Granice mjeseci su dodatno ubrzale metodu za oko 21% u odnosu na verziju 2 uz istu memoriju, jer se `now.AddMonths(-1)` više ne računa po karti. McCabe je ostao 14 u verziji 1 (nijedna odluka nije dodana), a porastao na 17 u verzijama 2 i 3 zbog novog `foreach`, `if` i ternarnog operatora, dok je MI pao s 48 na 45 i 44 zbog više linija koda i grananja.

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `645fd32`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Rename Variable | Data Level: Rename a variable with a clearer or more informative name | Skraćena imena (`p`, `pt`, `t`, `total`, `active`) zamijenjena opisnim (`parking`, `parkingTickets`, `ticket`, `totalTickets`, `activeTickets`). |
| **2.** | Extract Method | Routine Level: Extract a routine; razlog: A routine is too long | Grupisanje karata po parkingu izdvojeno u `GroupTicketsByParking`. |
| **3.** | Move Boolean Expression Into Function | Statement Level: Move a complex boolean expression into a well-named boolean function | Uslovi sa `&&` i `\|\|` izdvojeni u `IsCountable` i `IsActive`. |
| **4.** | Extract Method + Early Return | Routine Level: Extract a routine; Statement Level: Return as soon as you know the answer instead of assigning a return value within nested if-then-else statements | Izračun trenda izdvojen u `CalculateTrend`, koja vraća `null` čim je prošli mjesec 0. |
| **5.** | Extract Method | Routine Level: Extract a routine; Data Level: Replace an expression with a routine | Ternarni izraz za popunjenost izdvojen u `CalculateOccupancy`. |
| **6.** | Replace Magic Number | Data Level: Replace a magic number with a named constant | Broj 100 zamijenjen konstantama `PercentMultiplier` i `MaxOccupancyPercent`. |
| **7.** | Group Related Data Into a Class | Razlog: Related data items that are used together are not organized into classes; Data Level: Replace a traditional record with a data class | Tri granice mjeseci grupisane u `MonthBoundaries` s metodama `IsThisMonth` i `IsLastMonth`. |
| **8.** | Extract Method | Routine Level: Extract a routine; razlog: A loop is too long or too deeply nested | Obračun za jedan parking izdvojen u `BuildStat`, pa glavna metoda samo učitava podatke i sklapa rezultat. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

Metrike glavne metode `BuildParkingStats3`:

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 17 | 3 | -14 |
| **Broj linija koda (LOC), source / executable** | 67 / 28 | 17 / 10 | -50 / -18 |
| **Indeks održavanja (MI)** | 44 | 61 | +17 |

Metrike metoda nastalih refaktoringom:

| Metoda | CC | MI | LOC (source / executable) |
| :--- | :---: | :---: | :---: |
| `BuildStat` | 6 | 59 | 38 / 10 |
| `GroupTicketsByParking` | 3 | 67 | 15 / 7 |
| `IsCountable` | 2 | 91 | 3 / 1 |
| `IsActive` | 3 | 87 | 2 / 1 |
| `CalculateTrend` | 2 | 81 | 9 / 2 |
| `CalculateOccupancy` | 2 | 76 | 8 / 3 |
| `MonthBoundaries` (struktura) | 6 | 90 | 12 / 4 |

 **Screenshot finalnog stanja Code Metrics alata:**

  ![Code Metrics nakon refaktoringa](dodatak_izvjestaju/ime_studenta/metrics_finalno.png)

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** Refaktoring je glavnu metodu sveo s CC 17 na 3 i s 67 na 17 linija, a MI je porastao s 44 na 61, jer je logika raspoređena u male metode s opisnim imenima (`IsActive`, `CalculateTrend`, `BuildStat`). Broj odluka u kodu je ostao isti (16, računato iz vrijednosti CC), ali nijedna metoda nema CC veći od 6, pa se svaki dio može čitati i testirati zasebno. Cijena je veći broj metoda i više ukupno linija koda (38 izvršnih naspram 28), što je uobičajeno za ovakvu raspodjelu.