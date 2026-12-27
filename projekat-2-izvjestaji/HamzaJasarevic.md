# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Hamza Jašarević
* **Broj indeksa:** 20073
* **Tim / Grupa:** Tim 3 / Grupa 4
* **Analizirana metoda:** `ParkingRepository.RangirajParkinge()`


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

U slučaju da je kompleksnost odabrane metode manja od 7, potrebno je proširiti i obrazložiti na koji je način to urađeno. Metoda mora da se kompajlira. 

## 1. McCabe metrika i kontrolni graf 

**Početni Git commit hash (baseline):** `e3a5fc1`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 16 | 19 | Razlika zbog toga što Visual Studio Code Metrics drugačije broji složene logičke uslove (`&&`, `\|\|`), null-coalescing (`??`) i LINQ lambda izraze. |
| **Broj linija koda (LOC)** | - | `69` | - |
| **Indeks održavanja (MI)** | - | `45` | - |
| **Dubina nasljeđivanja / Coupling** | - | `10` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):** 
  *(slika)* - ![Kontrolni graf CFG](/dodatak_izvjestaju/hjasarevic1/Scan_NacrtaniGrafVVS.jpg)
* **Screenshot IDE Code Metrics alata:**
  *(slika)* - ![IDE Code Metrics Baseline](/dodatak_izvjestaju/hjasarevic1/CodeMetricsPrvi.png)
* **Raspisane putanje u kontrolom grafu:**
  * **P1 (Prazna lista parkinga — 0 prolaza vanjske petlje):** `1 → 2(F) → 28 → KRAJ`
  * **P2 (Osnovna putanja bez cijene, `totalSpots = null`, bez pogodnosti):** `1 → 2(T) → 3 → 4(F) → 9(F) → 13(F) → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P3 (Unutrašnja petlja `foreach cijena` — ID se ne podudara):** `1 → 2(T) → 3 → 4(T) → 5(F) → 4(F) → 9(F) → 13(F) → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P4 (Unutrašnja petlja — ID se podudara, prva cijena `!imaCijenu` = T):** `1 → 2(T) → 3 → 4(T) → 5(T) → 6(T) → 8 → 4(F) → 9(F) → 13(F) → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P5 (Unutrašnja petlja — ID se podudara, već ima cijenu, nova cijena nije niža):** `1 → 2(T) → 3 → 4(T) → 5(T) → 6(F) → 7(F) → 4(F) → 9(F) → 13(F) → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P6 (Unutrašnja petlja — ID se podudara, već ima cijenu, nova cijena je niža):** `1 → 2(T) → 3 → 4(T) → 5(T) → 6(F) → 7(T) → 8 → 4(F) → 9(F) → 13(F) → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P7 (Bodovanje cijene — `imaCijenu` = T, `maksimalnaCijena > 0` = F):** `1 → 2(T) → 3 → 4(T) → 5(T) → 6(T) → 8 → 4(F) → 9(T) → 10(F) → 13(F) → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P8 (Bodovanje cijene — `imaCijenu` = T, `maksimalnaCijena > 0` = T, `najnizaCijena < maksimalnaCijena` = F):** `1 → 2(T) → 3 → 4(T) → 5(T) → 6(T) → 8 → 4(F) → 9(T) → 10(T) → 11(F) → 13(F) → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P9 (Bodovanje cijene — svi uslovi za cijenu = T, dodaju se bodovi za cijenu):** `1 → 2(T) → 3 → 4(T) → 5(T) → 6(T) → 8 → 4(F) → 9(T) → 10(T) → 11(T) → 12 → 13(F) → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P10 (Bodovanje mjesta — `totalSpots.HasValue` = T, `totalSpots > 0` = F):** `1 → 2(T) → 3 → 4(F) → 9(F) → 13(T) → 14(F) → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P11 (Bodovanje mjesta — `totalSpots > 0` = T, `slobodnaMjesta` u opsegu):** `1 → 2(T) → 3 → 4(F) → 9(F) → 13(T) → 14(T) → 15 → 16(F) → 18(F) → 20 → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P12 (Bodovanje mjesta — `slobodnaMjesta < 0` = T):** `1 → 2(T) → 3 → 4(F) → 9(F) → 13(T) → 14(T) → 15 → 16(T) → 17 → 18(F) → 20 → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P13 (Bodovanje mjesta — `slobodnaMjesta > totalSpots` = T):** `1 → 2(T) → 3 → 4(F) → 9(F) → 13(T) → 14(T) → 15 → 16(F) → 18(T) → 19 → 20 → 21(F) → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P14 (Dodatna pogodnost — `hasEVCharger` = T):** `1 → 2(T) → 3 → 4(F) → 9(F) → 13(F) → 21(T) → 22 → 23(F) → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P15 (Dodatna pogodnost — `hasCameras` = T):** `1 → 2(T) → 3 → 4(F) → 9(F) → 13(F) → 21(F) → 23(T) → 24 → 25(F) → 27 → 2 → 28 → KRAJ`
  * **P16 (Dodatna pogodnost — `isDisabledAccessible` = T):** `1 → 2(T) → 3 → 4(F) → 9(F) → 13(F) → 21(F) → 23(F) → 25(T) → 26 → 27 → 2 → 28 → KRAJ`

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** Visoka ciklomatska kompleksnost (`V(G) = 19` prema IDE alatu) i umjeren indeks održavanja (`MI = 45`) ukazuju na povećan broj grana i ugniježđenih uslova unutar jedne metode. To otežava čitljivost, održavanje i ručno praćenje svih nezavisnih puteva tokom testiranja. Zbog toga metoda zahtijeva detaljno white-box testiranje, optimizaciju petlji i refaktoring radi smanjenja kompleksnosti.

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `a5be5f0`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) |Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | `Da` | `/` | `TC01`–`TC16` (100% linija u `RangirajParkinge`) | 
| **Branch (Decision) coverage** | `Da` | `/` | `TC01`–`TC16` |
| **Condition coverage** | `Da` | `/` | `TC01`–`TC16` |
| **MCDC coverage** | `Da` | `/` | `TC01`–`TC16` |
| **Loop coverage** | `Da` | `/` | `TC01`–`TC16` |
| **Data flow coverage** | `Da` | `/` | `TC01`–`TC16` |
| **Path coverage** | `Ne` | Beskonačan broj puteva zbog ugniježđenih foreach petlji nad listama parkinga i cijena. | `/` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `RangirajParkinge_TC01_PraznaLista_VracaPraznuListu` | `parkingi = []`, `cijene = []`, `maksimalnaCijena = 10` | Vraća praznu listu. | Prazna lista; vanjska `foreach` petlja ima nula prolaza. |
| **TC-02** | `RangirajParkinge_TC02_CijenaSlobodnaMjestaIKamere_ParkingBJePrvi` | Parking A: ID 1, 100 mjesta, 30 slobodnih, cijena 4. Parking B: ID 2, 100 mjesta, 90 slobodnih, cijena 6, `hasCameras = true`, `maksimalnaCijena = 10`. | Rezultat je `[2, 1]`. | Izračun bodova za cijenu, slobodna mjesta i kameru; Parking B ima više bodova. |
| **TC-03** | `RangirajParkinge_TC03_BezCijeneIPogodnosti_VracaParkingSaNulaBodova` | Parking ID 3: `totalSpots = 0`, 0 slobodnih mjesta, bez cijene i pogodnosti. Referentni parking ID 30: 10/10 slobodnih mjesta. | Rezultat je `[30, 3]`; parking ID 3 ima nula bodova. | Parking bez cijene i pogodnosti; `totalSpots = 0`. |
| **TC-04** | `RangirajParkinge_TC04_MaksimalnaCijenaNula_NeDodajeBodoveZaCijenu` | Parking ID 4: 10 mjesta, 5 slobodnih, cijena 1. Referentni parking ID 40: 10/10 slobodnih mjesta. `maksimalnaCijena = 0`. | Rezultat je `[40, 4]`; cjenovni bodovi se ne dodjeljuju. | Uslov `maksimalnaCijena > 0` je netačan. |
| **TC-05** | `RangirajParkinge_TC05_CijenaJednakaMaksimalnoj_NeDodajeCjenovneBodove` | Parking ID 5: cijena 10, 10 mjesta i 5 slobodnih. Referentni parking ID 50: 10/10 slobodnih mjesta. `maksimalnaCijena = 10`. | Rezultat je `[50, 5]`; cijena jednaka maksimalnoj daje nula cjenovnih bodova. | Uslov `najnizaCijena < maksimalnaCijena` je netačan zbog jednakosti. |
| **TC-06** | `RangirajParkinge_TC06_DrugaCijenaJeNiza_KoristiNajnizuCijenu` | Parking ID 6 ima cijene 8 i 2, 10 mjesta i 0 slobodnih. Referentni parking ID 60 ima 10 mjesta i 0 slobodnih. | Rezultat je `[6, 60]`; koristi se cijena 2. | Unutrašnja petlja prolazi kroz više cijena i pronalazi nižu cijenu. |
| **TC-07** | `RangirajParkinge_TC07_TotalSpotsNull_NeDodajeBodoveZaMjesta` | Parking ID 7: `totalSpots = null`, 5 slobodnih mjesta, bez cijene. Referentni parking ID 70: 10/1 slobodno mjesto. | Rezultat je `[70, 7]`; parking ID 7 ne dobija bodove za mjesta. | `totalSpots.HasValue` je netačan. |
| **TC-08** | `RangirajParkinge_TC08_TotalSpotsNula_NeDodajeBodoveZaMjesta` | Parking ID 8: `totalSpots = 0`, 5 slobodnih mjesta. Referentni parking ID 80: 10/1 slobodno mjesto. | Rezultat je `[80, 8]`; parking ID 8 ne dobija bodove za mjesta. | `totalSpots.Value > 0` je netačan. |
| **TC-09** | `RangirajParkinge_TC09_NegativnaSlobodnaMjesta_OgranicavaNaNulu` | Parking ID 9: 100 ukupnih mjesta, `availableSpots = -5`. Referentni parking ID 90: 10/1 slobodno mjesto. | Rezultat je `[90, 9]`; negativna vrijednost se postavlja na 0. | Uslov `slobodnaMjesta < 0`. |
| **TC-10** | `RangirajParkinge_TC10_PrevelikBrojSlobodnihMjesta_OgranicavaNaTotalSpots` | Parking ID 10: 100 ukupnih mjesta, `availableSpots = 150`. Referentni parking ID 100: 100/0 slobodnih mjesta. | Rezultat je `[10, 100]`; slobodna mjesta se ograničavaju na 100. | Uslov `slobodnaMjesta > totalSpots`. |
| **TC-11** | `RangirajParkinge_TC11_PojedinacnePogodnosti_DodajePoPetBodova` | Parking ID 11 ima `hasEVCharger = true`, ID 12 ima `hasCameras = true`, ID 13 ima `isDisabledAccessible = true`. Svi imaju 100 mjesta i 0 slobodnih. | Sva tri imaju po 5 bodova; rezultat je `[11, 12, 13]`. | Pojedinačne grane za EV punjač, kamere i pristupačnost. |
| **TC-12** | `RangirajParkinge_TC12_SvePogodnostiZajedno_DodajePetnaestBodova` | Parking ID 14: 100 mjesta, 0 slobodnih, uključene sve tri pogodnosti. Referentni parking ID 140: bez pogodnosti. | Rezultat je `[14, 140]`; parking ID 14 dobija 15 dodatnih bodova. | Aktivne su sve tri grane dodatnih pogodnosti. |
| **TC-13** | `RangirajParkinge_TC13_IstiBrojBodova_SortiraPoIDU` | Parking ID 20 i ID 15 imaju 100 mjesta, 50 slobodnih, bez cijena i pogodnosti. | Rezultat je `[15, 20]`. | Jednaki bodovi; koristi se sekundarno sortiranje po ID-u. |
| **TC-14** | `RangirajParkinge_TC14_ViseParkingaiCijena_ObjePetljeImajuViseProlaza` | Parking ID 21: 10/5 slobodnih, cijene 9 i 8. Parking ID 22: 10/6 slobodnih, cijene 7 i 6. `maksimalnaCijena = 10`. | Rezultat sadrži dva parkinga, a ID 22 je prvi. | Više prolaza vanjske i unutrašnje petlje; pronalazak najniže cijene. |
| **TC-15** | `RangirajParkinge_TC15_NegativnaMaksimalnaCijena_NeDodajeCjenovneBodove` | Parking ID 23: 10 mjesta, 0 slobodnih, cijena -5, `hasCameras = true`. Referentni parking ID 230: bez pogodnosti. `maksimalnaCijena = -1`. | Rezultat je `[23, 230]`; parking ID 23 dobija samo 5 bodova za kamere. | Negativna `maksimalnaCijena`; cjenovni bodovi se ne računaju. |
| **TC-16** | `RangirajParkinge_TC16_SviBodoviZajedno_VracaNajboljiParkingPrvi` | Parking ID 24: 100/100 slobodnih mjesta, cijena 0, uključene sve tri pogodnosti. `maksimalnaCijena = 10`. | Parking ID 24 je prvi i dobija 100 bodova: 50 za cijenu, 35 za mjesta i 15 za pogodnosti. | Aktivne su grane za najnižu cijenu, slobodna mjesta i sve pogodnosti. |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  `(slika)` - ![Test Runner](/dodatak_izvjestaju/hjasarevic1/TestRunner2.3.png)
![Fine Code Coverage Tabela](/dodatak_izvjestaju/hjasarevic1/CodeCoverage2.3#1.png)
![Fine Code Coverage Kod](/dodatak_izvjestaju/hjasarevic1/CodeCoverage2.3#2.png)

---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `Mjerenje.Kerim` (Release mod, 200 parkinga, 2000 cijena, 5 serija x 10 iteracija)


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `e3a5fc19` | Početno stanje metode | `538.04 µs` | `24188 B` | 19 | 45 |
| **1. Dictionary umjesto ugniježđene petlje** | `43d22914` | Najniže cijene se računaju jednim prolazom kroz listu cijena u `Dictionary<int, decimal>`. | `181.93 µs` | `52748 B` | 18 | 48 |
| **2. Prealokacija kapaciteta kolekcija** | `43d22914` | Rječniku najnižih cijena i listi bodova zadat je početni kapacitet (`cijene.Count` i `parkingi.Count`). | `171.05 µs` | `100772 B` | 18 | 48 |
| **3. In-place Sort umjesto LINQ-a** | `a6a9a8a9` | Zamijenjen LINQ (`OrderByDescending`/`ThenBy`/`Select`) direktnim pozivom `Sort` nad postojećom listom. | `183.07 µs` | `90636 B` | 20 | 47 |

![Dokaz mjerenja](/dodatak_izvjestaju/hjasarevic1/dokazZaMjerenja.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `a6a9a8a9`
 **Kratka analiza (maksimalno 4 rečenice):** Uvođenje `Dictionary`-ja smanjilo je vrijeme izvršavanja za oko 3 puta (sa `538.04 µs` na `171.05–183.07 µs`), ali je povećalo alociranu memoriju sa `24188 B` na `52748 B`. U drugoj fazi je memorija dodatno porasla na `100772 B` jer je rječniku zadat kapacitet `cijene.Count` (2000) umjesto broja parkinga (200), dok je zamjena LINQ-a sa `Sort` u trećoj fazi smanjila memoriju na `90636 B`. Indeks održavanja je u verzijama 1 i 2 porastao sa 45 na 48 uz manji LOC zbog uklanjanja ugniježđene petlje. U verziji 3 je McCabe kompleksnost blago porasla na 20 zbog lambde i ternarnog operatora unutar `Sort` metode, iako je `Class Coupling` pao na 8.

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `4fa8210`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Replace a magic number with a named constant | Zamijeniti magične brojeve imenovanim konstantama | Brojevi `50`, `35` i `5` izdvojeni su u konstante `MaksBodoviCijena`, `MaksBodoviMjesta` i `BodoviDodatnaPogodnost`. |
| **2.** | Return as soon as you know the answer | Napustiti metodu čim je poznat rezultat | Na početku metode dodan je early return koji vraća praznu listu ako je lista parkinga `null` ili prazna. |
| **3.** | Extract a routine | Izdvojiti metodu | Logika za izgradnju rječnika najnižih cijena izdvojena je u `IzgradiNajnizeCijene`, a izračun bodova u `IzracunajBodoveZaParking`. |
| **4.** | Rename a variable with a clearer or more informative name | Preimenovati varijablu u jasniji naziv | Varijable poput `bodovi` preimenovane su u `ukupniBodovi`, a `trenutnaNajvisaCijena` u precizniji naziv `trenutnaNajnizaCijena`. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 20 | 6 | -14 |
| **Broj linija koda (LOC)** | 37 | 29 | -8 |
| **Indeks održavanja (MI)** | 47 | 57 | +10 |

 **Screenshot finalnog stanja Code Metrics alata:**
  `(slika)` - ![IDE Code Metrics Final](/dodatak_izvjestaju/hjasarevic1/CodeMetricsFinal.png)

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** Refaktoring je značajno poboljšao čitljivost i strukturu koda izdvajanjem logike u zasebne statičke helper metode (`IzgradiNajnizeCijene` i `IzracunajBodoveZaParking`) te uvođenjem imenovanih konstanti. Ciklomatska kompleksnost glavne metode pala je sa 20 na 6, dok je indeks održavanja porastao sa 47 na 57 (helper metode postižu MI 70 i 56). Ponašanje metode je ostalo potpuno nepromijenjeno, što potvrđuje prolazak svih white-box testova.
