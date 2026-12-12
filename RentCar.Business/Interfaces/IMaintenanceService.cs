namespace RentCar.Business.Interfaces;

public interface IMaintenanceService
{
    List<MaintenanceListItem> Search(string? keyword, bool? completed);
    MaintenanceRecord? GetById(int id);
    MaintenanceRecord Save(MaintenanceRecord record);
    void Complete(int id);
    void Delete(int id);
}
