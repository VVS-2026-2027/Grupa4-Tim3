using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using ParkirajBa.Data;
using ParkirajBa.Models;
using System.Net.Sockets;

namespace ParkirajBa.Services;

public class OverstayChargeService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public OverstayChargeService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await ProcessExpiredTickets();

            await Task.Delay(
                TimeSpan.FromMinutes(1),
                stoppingToken);
        }
    }

    internal async Task ProcessExpiredTickets()
    {
        CachedPricingsByParking.Clear();

        using var scope = _scopeFactory.CreateScope();

        var db =
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var emailSender =
            scope.ServiceProvider.GetRequiredService<IEmailSender>();

        var tickets = await db.Tickets
            .Include(t => t.ApplicationUser)
            .Include(t => t.ParkingObject)
           .Where(t =>
       t.EnteredParking &&
       !t.ExitedParking &&
       !t.IsCancelled &&
       t.ExpiresAt != null &&
       t.ExpiresAt < DateTime.Now)
            .ToListAsync();

        foreach (var ticket in tickets)
        {
            await CalculateAdditionalCharge(
                ticket,
                db,
                emailSender);
        }
    }

    private async Task<List<Pricing>> GetPricingsByParking(int id, ApplicationDbContext db)
    {
        List<Pricing> parkingPricings;

        if (!CachedPricingsByParking.TryGetValue(id, out parkingPricings))
        {
            parkingPricings = await db.Pricing //8
            .Where(p =>
                p.ParkingObjectID == id &&
                p.pricingType == PricingType.Hourly)
            .OrderByDescending(p => p.validFrom)
            .ToListAsync();

            CachedPricingsByParking[id] = parkingPricings;
        }

        return parkingPricings;
    }

    internal class OvertimeHour //[2] Related data items that are used together are not organized into classes
    {
        public TimeSpan Time { get; }
        public decimal? Price { get; set; }   

        public OvertimeHour(TimeSpan time) { Time = time; }
    }

    private static bool IsInPeriod(TimeSpan hour, TimeSpan start, TimeSpan end) //[8] Move a complex boolean expression into a well-named boolean function
    {
        if (start < end)
            return hour >= start && hour < end;

        return hour >= start || hour < end;  
    }

    private int ApplyPrice(Pricing price, List<OvertimeHour> hours, TimeSpan start, TimeSpan end)
    {
        int foundHourPrices = 0; // [3] More sensible naming

        foreach (OvertimeHour hour in hours)
        {
            if (hour.Price != null)
            {
                foundHourPrices++;
                continue;
            }

            if (IsInPeriod(hour.Time, start, end))
            {
                hour.Price = price.price;
                foundHourPrices++;
            }
        }

        return foundHourPrices;
    }

    private const decimal FreeHourPrice = 0m; //[7] Eliminating magic constants
    private const decimal NotChargeable = -1m;   //[7]

    private static decimal SumPrices(List<OvertimeHour> hours, decimal? allDayPrice) //[6]
    {
        decimal total = 0m;

        foreach (OvertimeHour hour in hours)
            total += hour.Price ?? allDayPrice ?? FreeHourPrice;

        return total;
    }

    internal async Task<decimal> DetermineChargeRefactored(Ticket ticket, ApplicationDbContext db, DateTime? currentTime = null)
    {
        DateTime now = currentTime ?? DateTime.Now;

        TimeSpan overtime = now - ticket.ExpiresAt!.Value;
        int overtimeHours = (int)Math.Ceiling(overtime.TotalHours);

        if (overtimeHours <= 0 || ticket.ExitedParking)
            return NotChargeable;

        List<Pricing>? parkingPricings = await GetPricingsByParking(ticket.ParkingObjectId, db);
        //[1] moving query into a separate method

        decimal? allDayPrice = null;

        List<OvertimeHour> hours = new List<OvertimeHour>(); //[2]
        for (int i = 0; i < overtimeHours; i++)
        {
            TimeSpan timeOfDay = ticket.ExpiresAt.Value.AddHours(i).TimeOfDay; //[5] Introduce an intermediate variable
            hours.Add(new OvertimeHour(timeOfDay));
        }

        foreach (Pricing price in parkingPricings)
        {
            if (price.validFrom == null || price.validTo == null)
            {
                if (allDayPrice == null)
                    allDayPrice = price.price;
                continue;
            }

            TimeSpan start = price.validFrom.Value.TimeOfDay;
            TimeSpan end = price.validTo.Value.TimeOfDay;

            int foundHourPrices = ApplyPrice(price, hours, start, end); //[6] Extract a routine

            if (foundHourPrices == overtimeHours)
                break;
        }

        //[4] Saving the pricing for the ticket back into the database is moved back into
        //CalculateAdditionalCharge because it does not belong here

        return SumPrices(hours,allDayPrice); //[6]
    }

    internal async Task<decimal> DetermineCharge3(Ticket ticket, ApplicationDbContext db, DateTime? currentTime = null)
    {
        DateTime now = currentTime ?? DateTime.Now; //1,2,3

        var overtime = now - ticket.ExpiresAt!.Value; //4
        var overtimeHours = (int)Math.Ceiling(overtime.TotalHours);//4

        if (overtimeHours <= 0 || ticket.ExitedParking) //5,6,7
            return -1m;

        var additionalPrice = 0m; //8

        List<Pricing>? parkingPricings;
        if (!CachedPricingsByParking.TryGetValue(ticket.ParkingObjectId, out parkingPricings))
        {
            parkingPricings = await db.Pricing //8
            .Where(p =>
                p.ParkingObjectID == ticket.ParkingObjectId &&
                p.pricingType == PricingType.Hourly)
            .OrderByDescending(p => p.validFrom)
            .ToListAsync();

            CachedPricingsByParking[ticket.ParkingObjectId] = parkingPricings;
        }

        decimal?[] hourPrices = new decimal?[overtimeHours];   // one slot per overtime hour
        decimal? allDayPrice = null;                    // used for hours no other price covers

        TimeSpan[] overtimeHoursArray = new TimeSpan[overtimeHours];
        for (int i = 0; i < overtimeHours; i++)
            overtimeHoursArray[i] = ticket.ExpiresAt.Value.AddHours(i).TimeOfDay;

        foreach (Pricing price in parkingPricings) //9
        {
            if (price.validFrom == null || price.validTo == null) //10,11
            {
                if (allDayPrice == null) //12
                    allDayPrice = price.price; //x
                continue;
            }

            TimeSpan start = price.validFrom.Value.TimeOfDay; //13
            TimeSpan end = price.validTo.Value.TimeOfDay;

            int nonNullVals = 0;

            for (int i = 0; i < overtimeHours; i++) //14
            {
                if (hourPrices[i] != null)
                {
                    nonNullVals++;
                    continue;
                }

                TimeSpan hour = overtimeHoursArray[i];

                bool applies;
                if (start < end) //15
                    applies = hour >= start && hour < end;   // e.g. 06-22 : 16, 17, 18
                else
                    applies = hour >= start || hour < end;   // over midnight, e.g. 22-06 : 19 20 21

                if (applies)
                {//22, 23
                    hourPrices[i] = price.price; //24
                    nonNullVals++;
                }
            }

            if (nonNullVals == overtimeHours)
                break;
        }

        foreach (var hourPrice in hourPrices) //25
            additionalPrice += hourPrice ?? allDayPrice ?? 0m; //26,27,28,29,30

        if (ticket.AdditionalCharge != additionalPrice && !ticket.AdditionalChargePaid) //31,32,33
        {
            ticket.AdditionalCharge = additionalPrice;
            ticket.AdditionalChargePaid = false;
            ticket.QrCodeActive = false;
        }

        await db.SaveChangesAsync(); //34

        return additionalPrice;
    }

    internal async Task<decimal> DetermineCharge2(Ticket ticket, ApplicationDbContext db, DateTime? currentTime = null)
    {
        DateTime now = currentTime ?? DateTime.Now; //1,2,3

        var overtime = now - ticket.ExpiresAt!.Value; //4
        var overtimeHours = (int)Math.Ceiling(overtime.TotalHours);//4

        if (overtimeHours <= 0 || ticket.ExitedParking) //5,6,7
            return -1m;

        var additionalPrice = 0m; //8

        List<Pricing>? parkingPricings;
        if (!CachedPricingsByParking.TryGetValue(ticket.ParkingObjectId, out parkingPricings))
        {
            parkingPricings = await db.Pricing //8
            .Where(p =>
                p.ParkingObjectID == ticket.ParkingObjectId &&
                p.pricingType == PricingType.Hourly)
            .OrderByDescending(p => p.validFrom)
            .ToListAsync();

            CachedPricingsByParking[ticket.ParkingObjectId] = parkingPricings;
        }

        decimal?[] hourPrices = new decimal?[overtimeHours];   // one slot per overtime hour
        decimal? allDayPrice = null;                    // used for hours no other price covers

        TimeSpan[] overtimeHoursArray = new TimeSpan[overtimeHours];
        for(int i=0;i<overtimeHours;i++)
            overtimeHoursArray[i]= ticket.ExpiresAt.Value.AddHours(i).TimeOfDay;

        foreach (Pricing price in parkingPricings) //9
        {
            if (price.validFrom == null || price.validTo == null) //10,11
            {
                if (allDayPrice == null) //12
                    allDayPrice = price.price; //x
                continue;
            }

            TimeSpan start = price.validFrom.Value.TimeOfDay; //13
            TimeSpan end = price.validTo.Value.TimeOfDay;

            for (int i = 0; i < overtimeHours; i++) //14
            {
                TimeSpan hour = overtimeHoursArray[i];

                bool applies;
                if (start < end) //15
                    applies = hour >= start && hour < end;   // e.g. 06-22 : 16, 17, 18
                else
                    applies = hour >= start || hour < end;   // over midnight, e.g. 22-06 : 19 20 21

                if (applies && hourPrices[i] == null) //22, 23
                    hourPrices[i] = price.price; //24
            }
        }

        foreach (var hourPrice in hourPrices) //25
            additionalPrice += hourPrice ?? allDayPrice ?? 0m; //26,27,28,29,30

        if (ticket.AdditionalCharge != additionalPrice && !ticket.AdditionalChargePaid) //31,32,33
        {
            ticket.AdditionalCharge = additionalPrice;
            ticket.AdditionalChargePaid = false;
            ticket.QrCodeActive = false;
        }

        await db.SaveChangesAsync(); //34

        return additionalPrice;
    }

    private readonly Dictionary<int, List<Pricing>> CachedPricingsByParking=new Dictionary<int, List<Pricing>>();
    

    internal async Task<decimal> DetermineCharge1(Ticket ticket, ApplicationDbContext db, DateTime? currentTime = null)
    {
        DateTime now = currentTime ?? DateTime.Now; //1,2,3

        var overtime = now - ticket.ExpiresAt!.Value; //4
        var overtimeHours = (int)Math.Ceiling(overtime.TotalHours);//4

        if (overtimeHours <= 0 || ticket.ExitedParking) //5,6,7
            return -1m;

        var additionalPrice = 0m; //8

        List<Pricing>? parkingPricings;
        if (!CachedPricingsByParking.TryGetValue(ticket.ParkingObjectId, out parkingPricings))
        {
            parkingPricings = await db.Pricing //8
            .Where(p =>
                p.ParkingObjectID == ticket.ParkingObjectId &&
                p.pricingType == PricingType.Hourly)
            .OrderByDescending(p => p.validFrom)
            .ToListAsync();

            CachedPricingsByParking[ticket.ParkingObjectId] = parkingPricings;
        }

        decimal?[] hourPrices = new decimal?[overtimeHours];   // one slot per overtime hour
        decimal? allDayPrice = null;                    // used for hours no other price covers

        foreach (Pricing price in parkingPricings) //9
        {
            if (price.validFrom == null || price.validTo == null) //10,11
            {
                if (allDayPrice == null) //12
                    allDayPrice = price.price; //x
                continue;
            }

            TimeSpan start = price.validFrom.Value.TimeOfDay; //13
            TimeSpan end = price.validTo.Value.TimeOfDay;

            for (int i = 0; i < overtimeHours; i++) //14
            {
                TimeSpan hour = ticket.ExpiresAt.Value.AddHours(i).TimeOfDay;

                bool applies;
                if (start < end) //15
                    applies = hour >= start && hour < end;   // e.g. 06-22 : 16, 17, 18
                else
                    applies = hour >= start || hour < end;   // over midnight, e.g. 22-06 : 19 20 21

                if (applies && hourPrices[i] == null) //22, 23
                    hourPrices[i] = price.price; //24
            }
        }

        foreach (var hourPrice in hourPrices) //25
            additionalPrice += hourPrice ?? allDayPrice ?? 0m; //26,27,28,29,30

        if (ticket.AdditionalCharge != additionalPrice && !ticket.AdditionalChargePaid) //31,32,33
        {
            ticket.AdditionalCharge = additionalPrice;
            ticket.AdditionalChargePaid = false;
            ticket.QrCodeActive = false;
        }

        await db.SaveChangesAsync(); //34

        return additionalPrice;
    }

    internal async Task<decimal> DetermineCharge(Ticket ticket, ApplicationDbContext db, DateTime? currentTime = null)
    {
        DateTime now = currentTime ?? DateTime.Now; //1,2,3

        var overtime = now - ticket.ExpiresAt!.Value; //4
        var overtimeHours = (int)Math.Ceiling(overtime.TotalHours);//4

        if (overtimeHours <= 0 || ticket.ExitedParking) //5,6,7
            return -1m;

        var additionalPrice = 0m; //8

        var parkingPricings = await db.Pricing //8
            .Where(p =>
                p.ParkingObjectID == ticket.ParkingObjectId &&
                p.pricingType == PricingType.Hourly)
            .OrderByDescending(p => p.validFrom)
            .ToListAsync();

        decimal?[] hourPrices = new decimal?[overtimeHours];   // one slot per overtime hour
        decimal? allDayPrice = null;                    // used for hours no other price covers

        foreach (Pricing price in parkingPricings) //9
        {
            if (price.validFrom == null || price.validTo == null) //10,11
            {
                if (allDayPrice == null) //12
                    allDayPrice = price.price; //x
                continue;
            }

            TimeSpan start = price.validFrom.Value.TimeOfDay; //13
            TimeSpan end = price.validTo.Value.TimeOfDay;

            for (int i = 0; i < overtimeHours; i++) //14
            {
                TimeSpan hour = ticket.ExpiresAt!.Value.AddHours(i).TimeOfDay;

                bool applies;
                if (start < end) //15
                    applies = hour >= start && hour < end;   // e.g. 06-22 : 16, 17, 18
                else
                    applies = hour >= start || hour < end;   // over midnight, e.g. 22-06 : 19 20 21

                if (applies && hourPrices[i] == null) //22, 23
                    hourPrices[i] = price.price; //24
            }
        }

        foreach (var hourPrice in hourPrices) //25
            additionalPrice += hourPrice ?? allDayPrice ?? 0m; //26,27,28,29,30

        if (ticket.AdditionalCharge != additionalPrice && !ticket.AdditionalChargePaid) //31,32,33
        {
            ticket.AdditionalCharge = additionalPrice;
            ticket.AdditionalChargePaid = false;
            ticket.QrCodeActive = false;
        }

        await db.SaveChangesAsync(); //34

        return additionalPrice;
    }

    internal async Task CalculateAdditionalCharge(
    Ticket ticket,
    ApplicationDbContext db,
    IEmailSender emailSender)
    {
        decimal additionalPrice = await DetermineChargeRefactored(ticket, db, DateTime.Now);

        if (additionalPrice < 0) return;

        if (ticket.AdditionalCharge != additionalPrice && !ticket.AdditionalChargePaid)
        {
            ticket.AdditionalCharge = additionalPrice;
            ticket.AdditionalChargePaid = false;
            ticket.QrCodeActive = false;
        }

        await db.SaveChangesAsync();

        if (additionalPrice == 0) return;

        if (!ticket.OverstayEmailSent)
        {
            string parkingName = ticket.ParkingObject?.name ?? "ParkirajBa Parking";
            string vrijediDo = ticket.ExpiresAt.HasValue
                ? ticket.ExpiresAt.Value.ToString("dd.MM.yyyy HH:mm")
                : "—";
            string korisnikIme = ticket.ApplicationUser?.FirstName ?? "korisnik";

            await emailSender.SendEmailAsync(
                ticket.ApplicationUser.Email!,
                "⚠️ Dodatna naknada za prekoračenje — ParkirajBa",
                $"""
                <div style="font-family:'Segoe UI',Arial,sans-serif;max-width:560px;margin:0 auto;background:#f9fafb;padding:32px 20px;">
                <div style="background:white;border-radius:16px;padding:32px;box-shadow:0 2px 12px rgba(0,0,0,0.08);">

                    <div style="background:#fff3cd;border:1px solid #ffc107;border-radius:10px;padding:14px 18px;margin-bottom:24px;text-align:center;">
                        <span style="font-size:28px;">⚠️</span>
                        <p style="margin:8px 0 0;font-size:16px;font-weight:700;color:#856404;">Prekoračenje vremena parkinga</p>
                    </div>

                    <p style="color:#444;font-size:15px;margin-bottom:20px;">
                        Poštovani/a <strong>{korisnikIme}</strong>,
                    </p>
                    <p style="color:#555;font-size:14px;line-height:1.6;margin-bottom:20px;">
                        Vaša rezervacija za parking <strong>{parkingName}</strong> je istekla u <strong>{vrijediDo}</strong>,
                        ali vaše vozilo još uvijek nije evidentirano kao izašlo iz parkinga.
                    </p>

                    <div style="background:#f4f7ff;border-radius:12px;padding:18px 20px;margin-bottom:24px;">
                        <div style="display:flex;justify-content:space-between;margin-bottom:8px;font-size:14px;">
                            <span style="color:#888;">Parking </span>
                            <span style="font-weight:600;color:#333;">{parkingName}</span>
                        </div>
                        <div style="display:flex;justify-content:space-between;margin-bottom:8px;font-size:14px;">
                            <span style="color:#888;">Rezervacija istekla</span>
                            <span style="font-weight:600;color:#333;">{vrijediDo}</span>
                        </div>
                        <hr style="border:none;border-top:1px solid #e2e9ff;margin:10px 0;" />
                        <div style="display:flex;justify-content:space-between;font-size:16px;">
                            <span style="color:#333;font-weight:600;">Dodatna naknada</span>
                            <span style="font-weight:700;color:#dc3545;">{additionalPrice:0.00} KM</span>
                        </div>
                    </div>

                    <p style="color:#555;font-size:14px;line-height:1.6;margin-bottom:24px;">
                        Nakon uplate dodatne naknade, vaš QR kod će biti ponovo aktiviran i moći ćete napustiti parking.
                    </p>

                    <div style="border-top:1px solid #f0f0f0;padding-top:16px;text-align:center;">
                        <p style="color:#aaa;font-size:12px;margin:0;">
                            Hvala što koristite <strong>ParkirajBa</strong>
                        </p>
                    </div>
                </div>
                </div>
                """
            );

            ticket.OverstayEmailSent = true;
            await db.SaveChangesAsync();
        }
    }
}