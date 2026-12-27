# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Tarik Beganović  
* **Broj indeksa:** 19847  
* **Tim / Grupa:** Grupa4-Tim3  
* **Analizirana metoda:** OverstayChargeService.`DetermineCharge()`

---

## 0\. Proširenje metode

Odabrana metoda CalculateAdditionalCharge je imala kompleksnost 13, ali nije imala nijednu petlju s obzirom da je samo množila broj sati sa jednom cijenom. Zbog toga sam računanje naknade izdvojio u novu metodu DetermineCharge i dodao petlje koje za svaki sat prekoračenja traže cijenu koja važi u to doba dana, pa se npr. noću može naplatiti drugačije nego danju. Kompleksnost nove metode je 20 i metoda se kompajlira. 

## 1\. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `c5682b2`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :---- | :---: | :---: | :---- |
| **Ciklomatska kompleksnost (\$V(G)\$)** | `21` | `20` | U grafu su oba uslova u svakoj `applies = ...` liniji zasebne odluke, a alat broji samo operator (graf \+2). Alat broji i `&&` unutar `Where` upita, kojeg u grafu nema (alat \+1).  |
| **Broj linija koda (LOC)** | \- | `63` | 28 izvršivih |
| **Indeks održavanja (MI)** | \- | `44` | \- |
| **Dubina nasljeđivanja / Coupling** | \- | `20` | \- |

### 1.2. Kontrolni graf i IDE Code Metrics

![Kontrolni graf metode DetermineCharge](dodatak_izvjestaju/tarik_beganovic/CFGVVS.jpeg)  
![Code Metrics početne metode](dodatak_izvjestaju/tarik_beganovic/CodeMetricsBaseline.png)

* **Raspisane putanje u kontrolom grafu:** 

Putevi su numerisani u tabeli ispod, a testni slučajevi u 2.2 se pozivaju na te brojeve.

| Broj puta | Put |
| :---- | :---- |
| 1 | 1-3-4-5-7-8-9-10-11-13-14-15-16-17-18-22-23-24-14-9-25-26-30-25-31-32-33-34-KRAJ |
| 2 | 1-3-4-5-6-KRAJ |
| 3 | 1-3-4-5-7-6-KRAJ |
| 4 | 1-2-4-5-7-8-9-10-11-13-14-15-16-17-18-22-23-24-14-9-25-26-30-25-31-32-33-34-KRAJ |
| 5 | 1-3-4-5-7-8-9-10-11-13-14-15-16-17-18-22-23-24-14-9-25-26-30-25-31-34-KRAJ |
| 6 | 1-3-4-5-7-8-9-10-11-13-14-15-16-17-18-22-23-24-14-9-25-26-30-25-31-32-34-KRAJ |
| 7 | 1-3-4-5-7-8-9-25-26-27-28-25-31-34-KRAJ |
| 8 | 1-3-4-5-7-8-9-10-11-13-14-15-16-22-14-9-25-26-27-28-25-31-34-KRAJ |
| 9 | 1-3-4-5-7-8-9-10-11-13-14-15-16-17-22-14-9-25-26-27-28-25-31-34-KRAJ |
| 10 | 1-3-4-5-7-8-9-10-11-13-14-15-19-21-22-23-24-14-9-25-26-30-25-31-32-33-34-KRAJ |
| 11 | 1-3-4-5-7-8-9-10-11-13-14-15-19-20-21-22-23-24-14-9-25-26-30-25-31-32-33-34-KRAJ |
| 12 | 1-3-4-5-7-8-9-10-11-13-14-15-19-20-22-14-9-25-26-27-28-25-31-34-KRAJ |
| 13 | 1-3-4-5-7-8-9-10-12-X-9-25-26-27-29-25-31-32-33-34-KRAJ |
| 14 | 1-3-4-5-7-8-9-10-11-12-X-9-25-26-27-29-25-31-32-33-34-KRAJ |
| 15 | 1-3-4-5-7-8-9-10-11-12-X-9-10-11-12-9-25-26-27-29-25-31-32-33-34-KRAJ |
| 16 | 1-3-4-5-7-8-9-10-11-13-14-15-16-17-18-22-23-24-14-9-10-11-13-14-15-16-17-18-22-23-14-9-25-26-30-25-31-32-33-34-KRAJ |
| 17 | 1-3-4-5-7-8-9-10-11-13-14-15-19-20-22-14-15-19-21-22-23-24-14-9-10-11-13-14-15-16-17-18-22-23-24-14-15-16-17-22-14-9-25-26-30-25-26-30-25-31-32-33-34-KRAJ |
| 18 | 1-3-4-5-7-8-9-10-12-X-9-25-26-27-29-25-26-27-29-25-31-32-33-34-KRAJ |
| 19 | 1-3-4-5-7-8-9-10-11-13-14-15-16-17-18-22-23-24-14-9-10-12-X-9-25-26-30-25-31-32-33-34-KRAJ |
| 20 | 1-3-4-5-7-8-9-10-11-13-(14-15-16-17-18-22-23-24)\*2-14-9-(25-26-30)\*2-25-31-32-33-34-KRAJ |
| 21 | 1-3-4-5-7-8-9-10-11-13-(14-15-16-17-18-22-23-24)\*5-14-9-(25-26-30)\*5-25-31-32-33-34-KRAJ |
| 22 | 1-3-4-5-7-8-9-(25-26-27-28)\*2-25-31-34-KRAJ |
| 23 | 1-3-4-5-7-8-9-10-11-13-14-15-19-20-22-14-15-19-21-22-23-24-14-9-10-11-13-14-15-16-17-18-22-23-24-14-15-16-17-22-14-9-10-11-13-14-15-16-17-22-14-15-16-17-22-14-9-(25-26-30)\*2-25-31-32-33-34-KRAJ |

Oznaka (…)\*2 znači da se taj dio puta ponavlja dva puta.

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** `Indeks održivosti (MI) od 44 je po Visual Studiju još u zelenoj zoni, ali je dosta lošiji od ostalih metoda u klasi koje imaju 60 i više. Ciklomatska kompleksnost od 20 je već alarmantno i ukazuje na prilično kompleksan kod koji je dobar kandidat za refaktorisanje.`

---

## 2\. White-box testiranje

**Git commit hash sa implementiranim testovima:** `4cd2894`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :---- | :---: | :---- | :---: |
| **Statement coverage** | `Da` | `Obuhvaćeno unutar MCDC (jer je i Branch coverage pokriven)` | TC01-TC16 |
| **Branch (Decision) coverage** | `Da` | `Obuhvaćeno unutar MCDC` | TC01-TC16 |
| **Condition coverage** | `Da` | `Obuhvaćeno unutar MCDC (osnovna vrsta cond. coverage - ne multiple cond. coverage)` | Iste metode kao MCDC |
| **MCDC coverage** | `Da` | MCDC je pokriven sa path coverage jer sam svaku odluku sastavljenu iz vise dijelova podijelio na vise grana | TC01-TC16 |
| **Loop coverage** | `Da` |  | TC01, TC17, TC20-TC23 |
| **Data flow coverage** | `Ne` | `Previše varijabli za praćenje` |  |
| **Path coverage** | `Da` | `Gledati ćemo samo nezavisne puteve zbog petlji` | TC01-TC16 |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :---- | :---- | :---- | :---- | :---- |
| **TC-01** | `DetermineCharge_JedanSatDnevnaCijena_VracaCijenuIUpisujeNaknadu` | istek 20:00, sada 20:30; cijena 3 KM (06-22) | vraća 3; naknada 3 upisana u kartu; QR kod ugašen | Put 1 |
| **TC-02** | `DetermineCharge_KartaNijeIstekla_VracaMinusJedan` | istek 20:00, sada 19:30; cijena 3 KM (06-22) | vraća \-1 | Put 2 |
| **TC-03** | `DetermineCharge_VoziloIzaslo_VracaMinusJedan` | istek 20:00, sada 20:30; cijena 3 KM (06-22); ExitedParking \= true | vraća \-1 | Put 3 |
| **TC-04** | `DetermineCharge_VrijemeNijeProslijedjeno_KoristiTrenutnoVrijeme` | istek prije 30 min, vrijeme nije proslijeđeno; cijena 3 KM (cijeli dan) | vraća 3 | Put 4 |
| **TC-05** | `DetermineCharge_IznosVecUpisan_NeGasiQrKod` | istek 20:00, sada 20:30; cijena 3 KM (06-22); AdditionalCharge \= 3 | vraća 3; QR kod ostaje aktivan | Put 5 |
| **TC-06** | `DetermineCharge_NaknadaPlacena_NeUpisujeNaknadu` | istek 20:00, sada 20:30; cijena 3 KM (06-22); AdditionalChargePaid \= true | vraća 3; naknada nije upisana; QR kod ostaje aktivan | Put 6 |
| **TC-07** | `DetermineCharge_NemaCijena_VracaNulu` | istek 20:00, sada 20:30; nema cijena | vraća 0 | Put 7 |
| **TC-08** | `DetermineCharge_SatPrijePocetkaPerioda_VracaNulu` | istek 05:00, sada 05:30; cijena 3 KM (06-22) | vraća 0 | Put 8 |
| **TC-09** | `DetermineCharge_SatNaKrajuPerioda_VracaNulu` | istek 22:00, sada 22:30; cijena 3 KM (06-22) | vraća 0 | Put 9 |
| **TC-10** | `DetermineCharge_NocnaCijenaPrijePonoci_VracaNocnuCijenu` | istek 23:00, sada 23:30; cijena 2 KM (22-06) | vraća 2 | Put 10 |
| **TC-11** | `DetermineCharge_NocnaCijenaPoslijePonoci_VracaNocnuCijenu` | istek 02:00, sada 02:30; cijena 2 KM (22-06) | vraća 2 | Put 11 |
| **TC-12** | `DetermineCharge_NocnaCijenaIzvanPerioda_VracaNulu` | istek 20:00, sada 20:30; cijena 2 KM (22-06) | vraća 0 | Put 12 |
| **TC-13** | `DetermineCharge_CijenaBezPocetka_VaziCijeliDan` | istek 20:00, sada 20:30; cijena 5 KM bez validFrom | vraća 5 | Put 13 |
| **TC-14** | `DetermineCharge_CijenaBezKraja_VaziCijeliDan` | istek 20:00, sada 20:30; cijena 5 KM bez validTo | vraća 5 | Put 14 |
| **TC-15** | `DetermineCharge_DvijeCjelodnevneCijene_KoristiPrvuIzSortiraneListe` | istek 20:00, sada 20:30; cijene 5 KM (od 06\) i 4 KM (od 05), obje bez validTo | vraća 5 | Put 15 |
| **TC-16** | `DetermineCharge_CijeneSePreklapaju_SatSeNaplacujeJednom` | istek 20:00, sada 20:30; cijene 3 KM (08-22) i 4 KM (06-22) | vraća 3 | Put 16 |
| **TC-17** | `DetermineCharge_PrekoracenjeOd21Do23_SabiraDnevnuINocnuCijenu` | istek 21:00, sada 22:30; cijene 3 KM (06-22) i 2 KM (22-06) | vraća 5 (3 \+ 2\) | Put 17 |
| **TC-18** | `DetermineCharge_DvaSataCjelodnevnaCijena_SabiraObaSata` | istek 20:00, sada 21:30; cijena 5 KM bez sati | vraća 10 (5 \+ 5\) | Put 18 |
| **TC-19** | `DetermineCharge_DnevnaICjelodnevnaCijena_DnevnaImaPrednost` | istek 20:00, sada 20:30; cijene 3 KM (06-22) i 5 KM bez sati | vraća 3 | Put 19 |
| **TC-20** | `DetermineCharge_JednaCijenaDvaSata_SabiraObaSata` | istek 20:00, sada 21:30; cijena 3 KM (06-22) | vraća 6 (3 \+ 3\) | Put 20 |
| **TC-21** | `DetermineCharge_JednaCijenaPetSati_SabiraSvihPetSati` | istek 10:00, sada 14:30; cijena 3 KM (06-22) | vraća 15 (5 \* 3\) | Put 21 |
| **TC-22** | `DetermineCharge_NemaCijenaDvaSata_VracaNulu` | istek 20:00, sada 21:30; nema cijena | vraća 0 | Put 22 |
| **TC-23** | `DetermineCharge_TriCijeneDvaSata_SvakiSatPoSvojojCijeni` | istek 21:00, sada 22:30; cijene 3 KM (06-14), 4 KM (14-22) i 2 KM (22-06) | vraća 6 (4 \+ 2\) | Put 23 |

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:**   
![Test Explorer](dodatak_izvjestaju/tarik_beganovic/TestRunner.png)  
![Code Coverage metode DetermineCharge](dodatak_izvjestaju/tarik_beganovic/CodeCoverageDetermineCharge.png)

---

## 3\. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Vlastiti kod za mjerenje - Mjerenje.Kerim (Release, 7 serija po 5000 poziva)`

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja (\$\\mu s\$ / \$ms\$) | Alocirana memorija (B / KB) | McCabe (\$V(G)\$) | Indeks održavanja (MI) |
| :---- | :---: | :---- | :---: | ----- | :---: | :---: |
| **0\. Baseline (prije tuninga)** | `c5682b2` | Početno stanje metode | 53.73µs  | 39274B | `20` | `44` |
| **1\. DetermineCharge1/ Keširanje** | `e7a9481` | `Keširanje cijena parkinga` | `11.78µs`  | `17112B` | `21` | `43` |
| **2\. DetermineCharge2/ Minimiziranje rada unutar petlje** | `618403a` | `Premješteno računanje sata izvan ugniježdenih petlji` | `9.99µs`  | `17712B` | `22` | `42` |
| **3\.  DetermineCharge3/ Prekid provjere u petlji** | `2713b58` | `Prekid traženja cijena kada su svi sati dobili cijenu` | `9.22µs`  | `17712B` | `23` | `40` |

![Rezultati mjerenja u Release modu](dodatak_izvjestaju/tarik_beganovic/PerformanceTest.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `2713b58` **Kratka analiza (maksimalno 4 rečenice):** `Izmjene su ubrzale metodu sa 53,73 na 9,22 µs i smanjile alociranu memoriju sa 39274 na 17712 B, a najviše je pomoglo keširanje cijena. Kompleksnost je porasla sa 20 na 23 jer je svaka izmjena dodala novu odluku: if za provjeru keša, petlju koja računa sate i if-ove za raniji prekid. Indeks održavanja je pao sa 44 na 40 jer metoda sada ima više koda i više odluka. Druga i treća izmjena su dale mnogo manje ubrzanje od prve, pa je upitno da li se isplate.` 

---

## 4\. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `2b4c884`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :---- | :---- | :---- |
| **1\.** | `Izdvajanje metode` | `Extract a routine` | `Dohvatanje cijena iz keša ili baze izdvojeno u metodu GetPricingsByParking` |
| **2\.** | `Povezivanje podataka u klasu` | `Related data items that are used together are not organized into classes` | `Nizovi sa satima i cijenama zamijenjeni jednom listom objekata klase OvertimeHour` |
| **3\.** | `Preimenovanje varijable` | `Rename a variable with a clearer or more informative name` | `Varijabla nonNullVals preimenovana u foundHourPrices` |
| **4\.** | `Odvajanje upita od izmjene` | `Separate query operations from modification operations` | `Upis naknade u kartu i spremanje u bazu vraćeni u CalculateAdditionalCharge, pa metoda samo računa naknadu` |
| **5\.** | `Uvođenje posredne varijable` | `Introduce an intermediate variable` | `Vrijeme u danu za svaki sat se prvo sprema u varijablu timeOfDay` |
| **6\.** | `Izdvajanje metode` | `Extract a routine` | `Unutrašnja petlja izdvojena u metodu ApplyPrice, a sabiranje cijena u SumPrices` |
| **7\.** | `Zamjena magičnih brojeva konstantama` | `Replace a magic number with a named constant` | `Brojevi -1 i 0 zamijenjeni konstantama NotChargeable i FreeHourPrice` |
| **8\.** | `Izdvajanje logičkog izraza u metodu` | `Move a complex boolean expression into a well-named boolean function` | `Provjera da li cijena važi u datom satu izdvojena u metodu IsInPeriod` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3\) | Poslije Refaktoringa (Faza 4\) | Promjena (\$\\Delta\$) |
| :---- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost (\$V(G)\$)** | `23` | `10` | `-13` |
| **Broj linija koda (LOC)** | `87` | `45` | `-42` |
| **Indeks održavanja (MI)** | `40` | `50` | `+10` |

**Screenshot finalnog stanja Code Metrics alata:**   
![Code Metrics poslije refaktoringa](dodatak_izvjestaju/tarik_beganovic/CodeMetricsAfterRefactor.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** `Refaktoring je smanjio kompleksnost metode sa 23 na 10 i broj linija sa 87 na 45, a indeks održavanja podigao sa 40 na 50, što je bolje i od početne metode. Kompleksnost nije nestala nego je raspoređena na manje metode, pa su CalculateAdditionalCharge i ukupan broj linija porasli, ali nijedna izdvojena metoda nema kompleksnost veću od 4. Kod je čitljiviji jer svaka metoda radi jednu stvar, a iz naziva kao što su IsInPeriod i SumPrices se odmah vidi šta radi.`
