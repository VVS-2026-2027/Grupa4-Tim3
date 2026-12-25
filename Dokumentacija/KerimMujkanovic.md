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
| **Dubina nasljeđivanja / Coupling** | - | `Depth of Inheritance: 3; Class Coupling: 49` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):** 

  ![CFG](dodatak_izvjestaju/ime_studenta/cfg.jpg)

  Graf ima 24 čvora i 36 grana, pa je V(G) = 36 − 24 + 2 = 14. Svaki atomski uslov (`&&`, `||`) predstavljen je zasebnim čvorom, a `continue` je grana nazad na čvor N4.

  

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

 **Git commit hash sa implementiranim testovima:** `[unijeti hash]`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) |Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | `[Da/Ne]` | `[npr. /]` |  
| **Branch (Decision) coverage** | `[Da/Ne]` | `[npr. /]` |  |
| **Condition coverage** | `[Da/Ne]` | `[npr. Nema složenih uslova ili primijenjeno]` | |
| **MCDC coverage** | `[Da/Ne]` | `[npr. Nema složenih uslova ili primijenjeno]` | |
| **Loop coverage** | `[Da/Ne]` | `[npr. Nema petlji]` | |
| **Data flow coverage** | `[Da/Ne]` | `[npr. Nema složenih uslova ili primijenjeno]` | |
| **Path coverage** | `[Da/Ne]` | `[npr. Beskonačan broj puteva zbog petlje]` |  |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `NazivTesta_1` | `[ulaz]` | `[izlaz]` | `[npr. 1 -> 2 -> 4 -> 8]` |
| **TC-02** | `NazivTesta_2` | `[ulaz]` | `[izlaz]` | `[npr. 1 -> 2 -> 3 -> 5 -> 8]` |
| **TC-03** | `[...]` | `[...]` | `[...]` | `[...]` |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  `(slika)`

---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `[npr. BenchmarkDotNet / Stopwatch (navesti broj iteracija)]`


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `[hash]` | Početno stanje metode | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **1. [Naziv tehnike 1]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **2. [Naziv tehnike 2]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **3. [Naziv tehnike 3]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `[unijeti hash]`
 **Kratka analiza (maksimalno 4 rečenice):** `[Prokomentarisati utjecaj tuninga na brzinu/memoriju i objasniti zašto je došlo do promjene McCabe metrike i Indeksa održavanja.]`

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `[unijeti hash]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `[npr. Extract Method]` | `[npr. Stavka 4 - Preduga metoda]` | `[Izdvojen blok za validaciju u zasebnu metodu]` |
| **2.** | `[npr. Replace Magic Number]` | `[npr. Stavka 12 - Magični brojevi]` | `[Uvedene konstante za koeficijente]` |
| **3.** | `[...]` | `[...]` | `[...]` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `[broj]` | `[broj]` | `[npr. -4]` |
| **Broj linija koda (LOC)** | `[broj]` | `[broj]` | `[npr. -12]` |
| **Indeks održavanja (MI)** | `[broj]` | `[broj]` | `[npr. +15]` |

 **Screenshot finalnog stanja Code Metrics alata:**
  `(slika)`

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** `[Kako je refaktoring utjecao na čitljivost i metrike?]`