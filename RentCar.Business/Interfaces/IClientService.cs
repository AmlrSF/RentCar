namespace RentCar.Business.Interfaces;

public interface IClientService
{
    List<ClientListItem> Search(string? keyword, bool blacklistedOnly = false);
    Client? GetById(int id);
    int? GetClientIdForUser(int userId);
    Client Save(Client client);
    void SetBlacklisted(int clientId, bool value);
    void Delete(int clientId);
}
