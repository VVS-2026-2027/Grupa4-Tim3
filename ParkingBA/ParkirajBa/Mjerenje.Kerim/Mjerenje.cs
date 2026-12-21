using System;
using System.Diagnostics;
using System.Linq;

public static class Mjerenje
{
    /// Mjeri prosječno vrijeme (µs) i alociranu memoriju (B) po jednom pozivu.
    /// Radi 'serija' serija po 'iteracije' poziva i vraća medijan serija.
    public static (double mikrosekunde, double bajti) Izmjeri(
        Action akcija, int zagrijavanje = 100, int iteracije = 1000, int serija = 7)
    {
        // Zagrijavanje: JIT kompajlira kod prije mjerenja
        for (int i = 0; i < zagrijavanje; i++) akcija();

        var vremena = new double[serija];
        var memorije = new double[serija];

        for (int s = 0; s < serija; s++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long memPrije = GC.GetAllocatedBytesForCurrentThread();
            var sw = Stopwatch.StartNew();

            for (int i = 0; i < iteracije; i++) akcija();

            sw.Stop();
            long memPoslije = GC.GetAllocatedBytesForCurrentThread();

            vremena[s] = sw.Elapsed.TotalMilliseconds * 1000.0 / iteracije; // µs
            memorije[s] = (memPoslije - memPrije) / (double)iteracije;       // B
        }

        return (Medijan(vremena), Medijan(memorije));
    }

    public static void Ispisi(string naziv, Action akcija,
        int zagrijavanje = 100, int iteracije = 1000, int serija = 7)
    {
        var (us, b) = Izmjeri(akcija, zagrijavanje, iteracije, serija);
        Console.WriteLine($"{naziv,-28} {us,12:F2} µs {b,14:F0} B   " +
                          $"({serija} serija x {iteracije} iteracija)");
    }

    private static double Medijan(double[] v)
    {
        var s = v.OrderBy(x => x).ToArray();
        return s[s.Length / 2];
    }
}