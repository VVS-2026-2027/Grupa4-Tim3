# Checklista za refaktoring (VVS - Predavanje 8-1)

Ova checklista je prepisana iz materijala s predavanja **Poboljšanje strukture koda (refaktoring)**. 
---

## 1. CHECKLIST: Reasons to Refactor (Razlozi za refaktoring / Code Smells)

* \[ \] A routine is too long *(Rutina/metoda je preduga)*
* \[ \] A loop is too long or too deeply nested *(Predugačka ili preduboko ugniježđena petlja)*
* \[ \] A class has poor cohesion *(Klasa nije dovoljno kohezivna)*
* \[ \] Code is duplicated *(Kod je ponovljen)*
* \[ \] A class interface does not provide a consistent level of abstraction *(Interfejs klase ne obezbjeđuje konzistentan nivo apstrakcije)*
* \[ \] A parameter list has too many parameters *(Preduga lista parametara)*
* \[ \] Changes within a class tend to be compartmentalized *(Promjene unutar klase odvijaju se u zasebnim dijelovima)*
* \[ \] Changes require parallel modifications to multiple classes *(Promjene zahtijevaju istovremene modifikacije više klasa)*
* \[ \] Inheritance hierarchies have to be modified in parallel *(Istovremene modifikacije hijerarhije naslijeđenih klasa)*
* \[ \] `case` statements have to be modified in parallel *(`case` iskazi se mijenjaju istovremeno)*
* \[ \] Related data items that are used together are not organized into classes *(Povezani podaci koji se koriste zajedno nisu organizovani u klase)*
* \[ \] A routine uses more features of another class than of its own class *(Metoda koristi više funkcionalnosti druge klase nego vlastite)*
* \[ \] A primitive data type is overloaded *(Primitivni / elementarni podaci su preopterećeni)*
* \[ \] A class doesn't do very much *(Klasa nema dovoljno odgovornosti)*
* \[ \] A chain of routines passes tramp data *(Lanac rutina prosljeđuje tramp podatke)*
* \[ \] A middle man object isn't doing anything *(Posrednički objekat ne radi ništa)*
* \[ \] One class is overly intimate with another *(Jedna klasa je previše zavisna od druge)*
* \[ \] A routine has a poor name *(Naziv metode nije opisni)*
* \[ \] Data members are public *(Podaci - članovi klase su javni)*
* \[ \] A subclass uses only a small percentage of its parents' routines *(Izvedena klasa koristi samo mali dio metoda bazne klase)*
* \[ \] Comments are used to explain difficult code *(Komentari se koriste za objašnjenje složenog koda)*
* \[ \] Global variables are used *(Koriste se globalne varijable)*
* \[ \] A routine uses setup code before a routine call or takedown code after a routine call *(Metode sadrže pripremni ili završni kod prije i nakon poziva)*
* \[ \] A program contains code that seems like it might be needed someday *(Program sadrži kod koji izgleda kao da bi mogao biti potreban u budućnosti)*

---

## 2. CHECKLIST: Summary of Refactorings (Specifični refaktorinzi)

### A. Data Level Refactorings (Refaktoring na nivou podataka)

* \[ \] Replace a magic number with a named constant *(Zamijeniti magične brojeve imenovanom konstantom)*
* \[ \] Rename a variable with a clearer or more informative name *(Preimenovati varijablu u jasniji ili opisniji naziv)*
* \[ \] Move an expression inline *(Umetnuti izraz direktno - inline)*
* \[ \] Replace an expression with a routine *(Zamijeniti izraz sa metodom)*
* \[ \] Introduce an intermediate variable *(Uvesti posrednu varijablu)*
* \[ \] Convert a multi-use variable to multiple single-use variables *(Razdvojiti višenamjensku varijablu na više zasebnih varijabli)*
* \[ \] Use a local variable for local purposes rather than a parameter *(Koristiti lokalnu varijablu za lokalnu namjenu umjesto parametra)*
* \[ \] Convert a data primitive to a class *(Pretvoriti primitivni tip podataka u klasu)*
* \[ \] Convert a set of type codes to a class *(Pretvoriti skup kodova tipova u klasu / enum)*
* \[ \] Convert a set of type codes to a class with subclasses *(Pretvoriti skup kodova nekog tipa u klasu s izvedenim klasama)*
* \[ \] Change an array to an object *(Promijeniti niz u objekat)*
* \[ \] Encapsulate a collection *(Enkapsulirati kolekciju)*
* \[ \] Replace a traditional record with a data class *(Zamijeniti tradicionalni slog sa klasom)*

### B. Statement Level Refactorings (Refaktoring na nivou iskaza)

* \[ \] Decompose a boolean expression *(Razložiti logički izraz)*
* \[ \] Move a complex boolean expression into a well-named boolean function *(Pomjeriti kompleksni logički izraz u dobro imenovanu logičku funkciju)*
* \[ \] Consolidate fragments that are duplicated within different parts of a conditional *(Konsolidovati fragmente koji se ponavljaju unutar različitih dijelova uslovnih iskaza)*
* \[ \] Use `break` or `return` instead of a loop control variable *(Koristiti `break` ili `return` umjesto kontrolne varijable petlje)*
* \[ \] Return as soon as you know the answer instead of assigning a return value within nested `if-then-else` statements *(Napustiti metodu čim je poznat rezultat umjesto dodjeljivanja povratne vrijednosti unutar ugniježđenih `if-then-else` iskaza)*
* \[ \] Replace conditionals with polymorphism (especially repeated `case` statements) *(Zamijeniti uslove sa polimorfizmom, posebno ponovljene `case` iskaze)*
* \[ \] Create and use null objects instead of testing for null values *(Kreirati i koristiti null objekte umjesto provjere null vrijednosti)*

### C. Routine Level Refactorings (Refaktoring na nivou metode)

* \[ \] Extract a routine *(Izdvojiti metodu)*
* \[ \] Move a routine's code inline *(Umetnuti kod rutine direktno na mjesto poziva)*
* \[ \] Convert a long routine to a class *(Pretvoriti dugu metodu u klasu)*
* \[ \] Substitute a simple algorithm for a complex algorithm *(Zamijeniti kompleksni algoritam jednostavnim)*
* \[ \] Add a parameter *(Dodati parametar)*
* \[ \] Remove a parameter *(Ukloniti parametar)*
* \[ \] Separate query operations from modification operations *(Odvojiti operacije upita od operacija izmjene)*
* \[ \] Combine similar routines by parameterizing them *(Parametarizacijom objediniti slične metode)*
* \[ \] Separate routines whose behavior depends on parameters passed in *(Odvojiti metode čije ponašanje zavisi o primljenim parametrima)*
* \[ \] Pass a whole object rather than specific fields *(Proslijediti cijeli objekat umjesto pojedinačnih polja)*
* \[ \] Pass specific fields rather than a whole object *(Proslijediti specifična polja umjesto cijelog objekta)*
* \[ \] Encapsulate downcasting *(Enkapsulirati downcasting)*

### D. Class Implementation Refactorings (Refaktoring implementacije klase)

* \[ \] Change value objects to reference objects *(Promijeniti vrijednosne objekte u referentne objekte)*
* \[ \] Change reference objects to value objects *(Promijeniti referentne objekte u vrijednosne objekte)*
* \[ \] Replace virtual routines with data initialization *(Zamijeniti virtualne metode inicijalizacijom podataka)*
* \[ \] Change member routine or data placement *(Promijeniti smještaj metoda članica ili podataka)*
* \[ \] Extract specialized code into a subclass *(Izdvojiti specijalizirani kod u izvedenu klasu)*
* \[ \] Combine similar code into a superclass *(Objediniti sličan kod u baznu klasu)*

### E. Class Interface Refactorings (Refaktoring interfejsa klase)

* \[ \] Move a routine to another class *(Premjestiti metodu u drugu klasu)*
* \[ \] Convert one class to two *(Razdvojiti jednu klasu na dvije)*
* \[ \] Eliminate a class *(Ukloniti klasu)*
* \[ \] Hide a delegate *(Sakriti delegata)*
* \[ \] Replace inheritance with delegation *(Zamijeniti nasljeđivanje delegacijom)*
* \[ \] Replace delegation with inheritance *(Zamijeniti delegaciju nasljeđivanjem)*
* \[ \] Remove a middle man *(Ukloniti posrednika)*
* \[ \] Introduce a foreign routine *(Uvesti vanjsku/stranu metodu)*
* \[ \] Introduce a class extension *(Uvesti proširenje klase)*
* \[ \] Encapsulate an exposed member variable *(Enkapsulirati izloženu člansku varijablu)*
* \[ \] Remove `Set()` routines for fields that cannot be changed *(Ukloniti `Set()` metode za polja koja se ne mogu mijenjati)*
* \[ \] Hide routines that are not intended to be used outside the class *(Sakriti metode koje nisu namijenjene za korištenje izvan klase)*
* \[ \] Encapsulate unused routines *(Enkapsulirati nekorištene metode)*
* \[ \] Collapse a superclass and subclass if their implementations are very similar *(Spojiti baznu i izvedenu klasu ako su njihove implementacije veoma slične)*

### F. System Level Refactorings (Refaktoring na nivou sistema)

* \[ \] Duplicate data you can't control *(Duplicirati podatke koje ne možete kontrolisati)*
* \[ \] Change unidirectional class association to bidirectional class association *(Promijeniti jednosmjernu asocijaciju klasa u dvosmjernu)*
* \[ \] Change bidirectional class association to unidirectional class association *(Promijeniti dvosmjernu asocijaciju klasa u jednosmjernu)*
* \[ \] Provide a factory routine rather than a simple constructor *(Obezbijediti factory metodu umjesto jednostavnog konstruktora)*
* \[ \] Replace error codes with exceptions or vice versa *(Zamijeniti kodove grešaka izuzecima ili obrnuto)*