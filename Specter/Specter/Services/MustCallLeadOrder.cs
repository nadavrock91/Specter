using Specter.Models;

namespace Specter.Services;

public static class MustCallLeadOrder
{
    public static int? FlaggedDays(Client client, DateTime? localToday = null) =>
        client.MustCallSetAt.HasValue
            ? ClientDatabaseService.GetLocalCalendarDaysSince(client.MustCallSetAt.Value, localToday)
            : null;

    public static int? LastCallDays(Client client, DateTime? localToday = null) =>
        client.LastCalledDate.HasValue
            ? ClientDatabaseService.GetLocalCalendarDaysSince(client.LastCalledDate.Value, localToday)
            : null;

    public static List<Client> Sort(IEnumerable<Client> clients, DateTime? localToday = null)
    {
        DateTime today = (localToday ?? DateTime.Today).Date;
        return clients.OrderBy(client => client.LastCalledDate.HasValue ? 1 : 0)
            .ThenByDescending(client => LastCallDays(client, today) ?? int.MaxValue)
            .ThenByDescending(client => FlaggedDays(client, today) ?? int.MaxValue)
            .ThenBy(client => client.Id)
            .ToList();
    }
}
