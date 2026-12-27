using System;
using System.Text;
using ParkirajBa.Controllers;
using ParkirajBa.Models;

partial class Program
{
    private static class MjerenjeDamir
    {
        public static void Pokreni()
        {
            Console.OutputEncoding = Encoding.UTF8;

            var pocetak = new DateTime(2027, 6, 7, 10, 0, 0);
            var kraj = pocetak.AddDays(14);

            const int zagrijavanje = 1_000;
            const int iteracije = 50_000;
            const int serija = 7;

            decimal sinkCijena = 0m;
            int sinkStavke = 0;

            Console.WriteLine($"{"Metoda",-28} {"Vrijeme",15} {"Memorija",16}");
            Console.WriteLine(new string('-', 62));

            Mjerenje.Ispisi("0. Baseline", () =>
            {
                var r = ReservationController.IzracunajCijenu(pocetak, kraj, PricingType.Daily, 10m);
                sinkCijena += r.UkupnaCijena;
                sinkStavke += r.Stavke.Count;
            }, zagrijavanje, iteracije, serija);

            Mjerenje.Ispisi("1. Tuning 1 (vikend)", () =>
            {
                var r = ReservationController.IzracunajCijenu1(pocetak, kraj, PricingType.Daily, 10m);
                sinkCijena += r.UkupnaCijena;
                sinkStavke += r.Stavke.Count;
            }, zagrijavanje, iteracije, serija);

            Mjerenje.Ispisi("2. Tuning 2 (DayOfWeek)", () =>
            {
                var r = ReservationController.IzracunajCijenu2(pocetak, kraj, PricingType.Daily, 10m);
                sinkCijena += r.UkupnaCijena;
                sinkStavke += r.Stavke.Count;
            }, zagrijavanje, iteracije, serija);

            Mjerenje.Ispisi("3. Tuning 3 (kapacitet)", () =>
            {
                var r = ReservationController.IzracunajCijenu3(pocetak, kraj, PricingType.Daily, 10m);
                sinkCijena += r.UkupnaCijena;
                sinkStavke += r.Stavke.Count;
            }, zagrijavanje, iteracije, serija);

            Console.WriteLine($"\nKontrolni zbir: {sinkCijena} / {sinkStavke}");
        }
    }
}
