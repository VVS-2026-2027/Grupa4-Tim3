# Spisak white-box metoda testiranja (VVS - Predavanje 8)

Ovaj spisak je prepisan iz prezentacije **White-Box testiranje softvera (Predavanje 8)**.

---

## Tehnike white-box testiranja

1. **Obuhvat iskaza/linija (Statement/Line coverage)**\
   Planiranje testnih slučajeva tako da se svaki iskaz, odnosno svaka linija u programskom kodu, izvrši barem jednom.

2. **Obuhvat grana/odluka (Branch/Decision coverage)**\
   Planiranje testnih slučajeva tako da se svi mogući ishodi odluka (grana) u kodu (`if`, `while`, `do-while`, `for`, `switch`...) izvrše barem jednom.

3. **Obuhvat uslova (Condition coverage)**\
   Provjeravanje svakog pojedinačnog logičkog uslova unutar složenih izraza tako da svaki barem jednom bude procijenjen kao tačan (`true`) i barem jednom kao netačan (`false`) (u višestrukoj varijanti testiraju se sve kombinacije stanja).

4. **Modifikovani obuhvat uslova/odluka (Modified Condition/Decision Coverage - MCDC)**\
   Kombinovanje obuhvata odluka i uslova na način da se testiraju samo ključne kombinacije u kojima promjena jednog uslova samostalno mijenja ishod cijele odluke.

5. **Obuhvat petlji (Loop coverage)**\
   Sistematično testiranje petlji kroz scenarije bez ijednog prolaza (0), s jednim (1), s dva (2), sa slučajnim brojem prolaza ($m < n$) te u graničnim slučajevima ($n-1$, $n$, $n+1$).

6. **Obuhvat toka podataka (Data flow coverage)**\
   Dizajniranje testnih slučajeva tako da pokrivaju putanje od definicije do upotrebe varijable (definition-use / DU putanje) radi otkrivanja grešaka poput neinicijaliziranih ili neiskorištenih varijabli.

7. **Obuhvat puteva (Path coverage)**\
   Testiranje svih mogućih logičkih putanja izvršavanja od ulaza do izlaza u programskom kodu (odnosno baznog skupa nezavisnih puteva određenih McCabeovom metrikom).

---

## Primjer korištenja u komentarima iznad testova

Prema uputi projekta, iznad svakog testa treba stajati komentar u sljedećem formatu:

```csharp
// White box metoda: obuhvat petlje
// Slučaj: petlja se izvrši tačno jednom (prekoračenje 0,5 h = 1 započeti sat)
```