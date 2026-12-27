using Microsoft.AspNetCore.Http;
using ParkirajBa.Models;
using ParkirajBa.Repositories;
using System.Net.Sockets;   

// Lažni repozitorij za mjerenje. Implementirana je samo GetTicketsByParkingIdsAsync,
// jer je to jedini poziv koji BuildParkingStatsAsync koristi. Task se pravi jednom,
// pa poziv repozitorija ne dodaje alokacije u mjerenje.
public sealed class FakeParkingRepository : IParkingRepository
{
    private readonly Task<List<Ticket>> _ticketsTask;

    public FakeParkingRepository(List<Ticket> tickets)
    {
        _ticketsTask = Task.FromResult(tickets);
    }

    public Task<List<Ticket>> GetTicketsByParkingIdsAsync(List<int> parkingIds) => _ticketsTask;

    // ---- Ostalo se ne koristi u mjerenju ----
    public Task<List<ParkingObject>> FilterParkings(string searchText, bool hasGarage, bool hasEVCharger, bool hasCameras, bool isDisabledAccessible, string regime, int maxPrice) => throw new NotImplementedException();
    public Task<List<ParkingObject>> FilterApprovedParkings(string searchText, bool hasGarage, bool hasEVCharger, bool hasCameras, bool isDisabledAccessible, string regime, int maxPrice) => throw new NotImplementedException();
    public Task<ParkingObject> AddParking(ParkingObject newParking) => throw new NotImplementedException();
    public Task<List<ParkingObject>> GetAllAsync() => throw new NotImplementedException();
    public Task<List<ParkingObject>> GetAllApprovedAsync() => throw new NotImplementedException();
    public Task<bool> IncrementAvailableSpotsAsync(int parkingId) => throw new NotImplementedException();
    public Task<List<ParkingObject>> GetAllWithPricingsAsync() => throw new NotImplementedException();
    public Task<List<ParkingObject>> GetAllWithOwnerAsync() => throw new NotImplementedException();
    public Task<List<ParkingObject>> GetByOwnerIdAsync(string ownerId) => throw new NotImplementedException();
    public Task<List<ParkingObject>> GetByOwnerIdWithPricingsAsync(string ownerId) => throw new NotImplementedException();
    public Task<ParkingObject?> GetByIdAsync(int id) => throw new NotImplementedException();
    public Task<ParkingObject?> GetByIdWithPricingsAsync(int id) => throw new NotImplementedException();
    public Task<ParkingObject?> GetByIdWithOwnerAsync(int id) => throw new NotImplementedException();
    public Task<bool> ApproveParkingAsync(int id) => throw new NotImplementedException();
    public Task<ParkingObject?> ModifyParkingAsync(ParkingObject ChangedParking) => throw new NotImplementedException();
    public Task<List<string?>> GetImagePathsByParkingIDAsync(int parkingID) => throw new NotImplementedException();
    public Task<List<ParkingImage?>?> GetImagesByParkingIDAsync(int parkingID) => throw new NotImplementedException();
    public Task<string?> GetPrimaryImagePathByParkingIDAsync(int parkingID) => throw new NotImplementedException();
    public Task<ParkingImage?> GetPrimaryImageByParkingIDAsync(int parkingID) => throw new NotImplementedException();
    public Task<string> SaveParkingImageByIDAsync(IFormFile Image, int Position, int ParkingID) => throw new NotImplementedException();
    public Task<List<string>> SaveAllParkingImagesByIDAsync(List<IFormFile> Images, List<int> Positions, int ParkingID) => throw new NotImplementedException();
    public Task<List<Pricing>> GetPricingsByParkingIdAsync(int parkingObjectId) => throw new NotImplementedException();
    public Task<Pricing?> GetActivePricingAsync(int parkingObjectId, PricingType type) => throw new NotImplementedException();
    public Task<Pricing?> AddPricingAsync(Pricing pricing) => throw new NotImplementedException();
    public Task<List<Pricing?>?> AddAllPricingsAsync(List<Pricing> Pricings) => throw new NotImplementedException();
    public Task<decimal> GetMaxPricingForRegimeAsync(PricingType type) => throw new NotImplementedException();
    public Task<List<Ticket>> GetTicketsByUserIdAsync(string userId) => throw new NotImplementedException();
    public Task<Ticket?> GetTicketByIdAsync(int id, string userId) => throw new NotImplementedException();
}
