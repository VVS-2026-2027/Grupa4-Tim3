using System.ComponentModel.DataAnnotations;
using ParkirajBa.Models;

public static class MjerenjeOmer
{
    public static void Pokreni()
    {
        var model = new CardPaymentViewModel
        {
            TicketId = 1,
            CardName = "Amina Hadzic",
            CardNumber = "4111-1111-1111-1111",
            ExpiryDate = "12/29",
            CVV = "123"
        };

        var context = new ValidationContext(model);

        Console.WriteLine("--- Omer: CardPaymentViewModel.Validate ---");
        Console.WriteLine($"{"Verzija",-28} {"Vrijeme",15} {"Memorija",16}");
        Console.WriteLine(new string('-', 76));

        Mjerenje.Ispisi("Validate (bazna)", () => { _ = model.Validate(context).ToList(); }, zagrijavanje: 200, iteracije: 5000, serija: 7);
        Mjerenje.Ispisi("Validate1 (tuning 1)", () => { _ = model.Validate1(context).ToList(); }, zagrijavanje: 200, iteracije: 5000, serija: 7);
        Mjerenje.Ispisi("Validate2 (tuning 2)", () => { _ = model.Validate2(context).ToList(); }, zagrijavanje: 200, iteracije: 5000, serija: 7);
        Mjerenje.Ispisi("Validate3 (tuning 3)", () => { _ = model.Validate3(context).ToList(); }, zagrijavanje: 200, iteracije: 5000, serija: 7);
        Mjerenje.Ispisi("Validate4 (refaktoring)", () => { _ = model.Validate4(context).ToList(); }, zagrijavanje: 200, iteracije: 5000, serija: 7);
    }
}