using Specter.Models;
using SQLite;

namespace Specter.Services;

public sealed record SaleRecord(Sale Sale, IReadOnlyList<int> TypeIds, IReadOnlyList<int> ConductIds);

public sealed class SalesService(ClientDatabaseService database)
{
    public static bool MigrateLegacy(SQLiteConnection db)
    {
        var saleColumns = db.GetTableInfo("sales");
        bool schemaChanged = false;
        if (saleColumns.Count > 0)
        {
            if (!saleColumns.Any(x => x.Name == nameof(Sale.Name)))
            {
                db.Execute("ALTER TABLE sales ADD COLUMN Name TEXT NOT NULL DEFAULT ''");
                schemaChanged = true;
            }
            if (!saleColumns.Any(x => x.Name == nameof(Sale.StatusCode)))
            {
                db.Execute("ALTER TABLE sales ADD COLUMN StatusCode TEXT NOT NULL DEFAULT 'not_connected'");
                schemaChanged = true;
            }
            if (!saleColumns.Any(x => x.Name == nameof(Sale.ConnectedDate)))
            {
                db.Execute("ALTER TABLE sales ADD COLUMN ConnectedDate TEXT");
                schemaChanged = true;
            }
            if (!saleColumns.Any(x => x.Name == nameof(Sale.FollowUpDate)))
            {
                db.Execute("ALTER TABLE sales ADD COLUMN FollowUpDate TEXT");
                schemaChanged = true;
            }
        }
        db.CreateTable<Sale>();
        db.Execute("UPDATE sales SET StatusCode = 'not_connected' WHERE StatusCode IS NULL OR StatusCode = ''");
        db.Execute("UPDATE sales SET Name = (SELECT Name FROM clients WHERE clients.Id = sales.ArchivedClientId) " +
            "WHERE Name = '' AND ArchivedClientId IS NOT NULL AND EXISTS " +
            "(SELECT 1 FROM clients WHERE clients.Id = sales.ArchivedClientId AND clients.Name <> '')");
        var saleTypeColumns = db.GetTableInfo("sale_types");
        if (saleTypeColumns.Count > 0)
        {
            if (!saleTypeColumns.Any(x => x.Name == nameof(SaleType.CommissionAmount)))
            {
                db.Execute("ALTER TABLE sale_types ADD COLUMN CommissionAmount NUMERIC");
                schemaChanged = true;
            }
            if (!saleTypeColumns.Any(x => x.Name == nameof(SaleType.PaymentBasis)))
            {
                db.Execute("ALTER TABLE sale_types ADD COLUMN PaymentBasis TEXT NOT NULL DEFAULT 'on_connection'");
                schemaChanged = true;
            }
        }
        db.CreateTable<SaleType>();
        db.Execute("UPDATE sale_types SET PaymentBasis = 'on_connection' WHERE PaymentBasis IS NULL OR PaymentBasis = ''");
        db.CreateTable<SaleConduct>();
        db.CreateTable<SaleTypeLink>();
        db.CreateTable<SaleConductLink>();
        db.CreateTable<SaleMigrationState>();
        db.Execute("CREATE INDEX IF NOT EXISTS IX_sales_archive ON sales (ArchivedClientId)");
        db.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_sale_type_link ON sale_type_links (SaleId, TypeId)");
        db.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_sale_conduct_link ON sale_conduct_links (SaleId, ConductId)");
        if (db.Find<SaleMigrationState>(1) != null) return schemaChanged;

        var names = new Dictionary<string, Dictionary<string, SaleConduct>>(StringComparer.Ordinal);
        int conductCount = 0, linked = 0;
        foreach (var client in db.Table<Client>().ToList())
        {
            if (!names.TryGetValue(client.Username, out var userNames))
                names[client.Username] = userNames = new(StringComparer.OrdinalIgnoreCase);
            var selected = new HashSet<int>();
            foreach (string text in (client.SaleConducs ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (text.Length == 0) continue;
                if (!userNames.TryGetValue(text, out var conduct))
                {
                    conduct = new SaleConduct { Username = client.Username, Name = text, SortOrder = userNames.Count };
                    db.Insert(conduct);
                    userNames[text] = conduct;
                    conductCount++;
                }
                selected.Add(conduct.Id);
            }
            if (!client.IsArchived || !AppStrings.IsSoldArchiveOutcome(client.ArchiveOutcome)) continue;
            var sale = new Sale { Username = client.Username,
                Date = client.ArchivedAt ?? client.UpdatedAt,
                ClientNumber = client.PhoneNumber, Name = client.Name, ArchivedClientId = client.Id };
            db.Insert(sale);
            foreach (int id in selected) db.Insert(new SaleConductLink { SaleId = sale.Id, ConductId = id });
            if (selected.Count > 0) linked++;
        }
        db.Insert(new SaleMigrationState { ConductCount = conductCount, LinkedArchiveCount = linked });
        return true;
    }

    public async Task<SaleMigrationState?> TakeMigrationNoticeAsync()
    {
        var conn = await database.GetConnectionAsync();
        SaleMigrationState? state = await conn.FindAsync<SaleMigrationState>(1);
        if (state == null || state.NoticeShown) return null;
        state.NoticeShown = true;
        await conn.UpdateAsync(state);
        return state;
    }

    public async Task<List<SaleType>> GetTypesAsync(string username)
    {
        var conn = await database.GetConnectionAsync();
        return (await conn.Table<SaleType>().Where(x => x.Username == username).ToListAsync())
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToList();
    }

    public async Task<List<SaleConduct>> GetConductsAsync(string username)
    {
        var conn = await database.GetConnectionAsync();
        return (await conn.Table<SaleConduct>().Where(x => x.Username == username).ToListAsync())
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToList();
    }

    public async Task<SaleType> AddTypeAsync(string username, string name,
        decimal? commissionAmount = null, string paymentBasis = SaleTypePaymentBasis.OnConnection)
    {
        var conn = await database.GetConnectionAsync();
        var item = new SaleType { Username = username, Name = name,
            CommissionAmount = commissionAmount, PaymentBasis = paymentBasis,
            SortOrder = (await GetTypesAsync(username)).Select(x => x.SortOrder).DefaultIfEmpty(-1).Max() + 1 };
        await conn.InsertAsync(item);
        return item;
    }

    public async Task UpdateTypeCommissionAsync(SaleType item, decimal? amount, string paymentBasis)
    {
        var conn = await database.GetConnectionAsync();
        await conn.ExecuteAsync("UPDATE sale_types SET CommissionAmount = ?, PaymentBasis = ? WHERE Id = ? AND Username = ?",
            amount, paymentBasis, item.Id, item.Username);
    }

    public async Task<SaleConduct> AddConductAsync(string username, string name)
    {
        var conn = await database.GetConnectionAsync();
        var item = new SaleConduct { Username = username, Name = name,
            SortOrder = (await GetConductsAsync(username)).Select(x => x.SortOrder).DefaultIfEmpty(-1).Max() + 1 };
        await conn.InsertAsync(item);
        return item;
    }

    public async Task RenameTypeAsync(SaleType item, string name)
    {
        var conn = await database.GetConnectionAsync();
        await conn.ExecuteAsync("UPDATE sale_types SET Name = ? WHERE Id = ? AND Username = ?", name, item.Id, item.Username);
    }

    public async Task RenameConductAsync(SaleConduct item, string name)
    {
        var conn = await database.GetConnectionAsync();
        await conn.ExecuteAsync("UPDATE sale_conducts SET Name = ? WHERE Id = ? AND Username = ?", name, item.Id, item.Username);
    }

    public async Task MoveTypeAsync(SaleType item, int direction)
    {
        var items = await GetTypesAsync(item.Username);
        await MoveAsync(items.Select(x => (x.Id, x.SortOrder)).ToList(), item.Id, direction, "sale_types", item.Username);
    }

    public async Task MoveConductAsync(SaleConduct item, int direction)
    {
        var items = await GetConductsAsync(item.Username);
        await MoveAsync(items.Select(x => (x.Id, x.SortOrder)).ToList(), item.Id, direction, "sale_conducts", item.Username);
    }

    private async Task MoveAsync(List<(int Id, int Order)> items, int id, int direction, string table, string username)
    {
        int index = items.FindIndex(x => x.Id == id), target = index + direction;
        if (index < 0 || target < 0 || target >= items.Count) return;
        (items[index], items[target]) = (items[target], items[index]);
        var conn = await database.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            for (int i = 0; i < items.Count; i++)
                db.Execute($"UPDATE {table} SET SortOrder = ? WHERE Id = ? AND Username = ?", i, items[i].Id, username);
        });
    }

    public async Task<int> CountTypeAsync(SaleType item)
    {
        var conn = await database.GetConnectionAsync();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM sale_type_links WHERE TypeId = ?", item.Id);
    }

    public async Task<int> CountConductAsync(SaleConduct item)
    {
        var conn = await database.GetConnectionAsync();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM sale_conduct_links WHERE ConductId = ?", item.Id);
    }

    public async Task DeleteTypeAsync(SaleType item)
    {
        var conn = await database.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            var affectedSales = db.Table<SaleTypeLink>().Where(x => x.TypeId == item.Id)
                .ToList().Select(x => x.SaleId).Distinct().ToList();
            db.Execute("DELETE FROM sale_type_links WHERE TypeId = ?", item.Id);
            db.Execute("DELETE FROM sale_types WHERE Id = ? AND Username = ?", item.Id, item.Username);
            foreach (int saleId in affectedSales)
            {
                var sale = db.Find<Sale>(saleId);
                if (sale == null || sale.Username != item.Username) continue;
                var ids = db.Table<SaleTypeLink>().Where(x => x.SaleId == saleId)
                    .ToList().Select(x => x.TypeId).ToArray();
                database.Points.SyncSaleOccurrences(db, item.Username, saleId, sale, ids);
            }
        });
        database.Points.NotifyPointsChanged(item.Username);
    }

    public async Task DeleteConductAsync(SaleConduct item)
    {
        var conn = await database.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            db.Execute("DELETE FROM sale_conduct_links WHERE ConductId = ?", item.Id);
            db.Execute("DELETE FROM sale_conducts WHERE Id = ? AND Username = ?", item.Id, item.Username);
        });
    }

    public async Task<List<SaleRecord>> GetMonthAsync(string username, DateTime? month)
    {
        var conn = await database.GetConnectionAsync();
        DateTime start = month.HasValue ? new(month.Value.Year, month.Value.Month, 1) : DateTime.MinValue;
        DateTime end = month.HasValue ? start.AddMonths(1) : DateTime.MaxValue;
        var sales = (await conn.Table<Sale>().Where(x => x.Username == username).ToListAsync())
            .Where(x => x.Date >= start && x.Date < end)
            .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).ToList();
        var types = await conn.Table<SaleTypeLink>().ToListAsync();
        var conducts = await conn.Table<SaleConductLink>().ToListAsync();
        return sales.Select(sale => new SaleRecord(sale,
            types.Where(x => x.SaleId == sale.Id).Select(x => x.TypeId).ToList(),
            conducts.Where(x => x.SaleId == sale.Id).Select(x => x.ConductId).ToList())).ToList();
    }

    public async Task<List<SaleRecord>> GetCalendarSalesAsync(string username,
        DateTime firstDate, DateTime lastDate)
    {
        var all = await GetMonthAsync(username, null);
        return all.Where(record => record.Sale.StatusCode == SaleStatusValues.NotConnected &&
            record.Sale.FollowUpDate is { } due && due.Date >= firstDate.Date &&
            due.Date <= lastDate.Date).OrderBy(record => record.Sale.FollowUpDate)
            .ThenBy(record => record.Sale.Name).ToList();
    }

    public async Task<List<SaleRecord>> GetCalendarSalesWithoutDateAsync(string username)
    {
        var all = await GetMonthAsync(username, null);
        return all.Where(record => record.Sale.StatusCode == SaleStatusValues.NotConnected &&
            !record.Sale.FollowUpDate.HasValue).OrderBy(record => record.Sale.Name).ToList();
    }

    public async Task<int> GetCalendarSalesWithDateCountAsync(string username)
    {
        var conn = await database.GetConnectionAsync();
        return await conn.Table<Sale>().CountAsync(sale => sale.Username == username &&
            sale.StatusCode == SaleStatusValues.NotConnected && sale.FollowUpDate != null);
    }

    public async Task<Dictionary<int, Client>> GetLinkedLeadsAsync(
        string username, IReadOnlyCollection<int> archivedClientIds)
    {
        if (archivedClientIds.Count == 0) return new();
        var ids = archivedClientIds.ToHashSet();
        var conn = await database.GetConnectionAsync();
        return (await conn.Table<Client>().Where(x => x.Username == username).ToListAsync())
            .Where(x => ids.Contains(x.Id))
            .ToDictionary(x => x.Id);
    }

    public async Task<SaleRecord?> GetArchivedAsync(string username, int clientId)
    {
        var conn = await database.GetConnectionAsync();
        var sale = (await conn.Table<Sale>().Where(x => x.Username == username).ToListAsync())
            .Where(x => x.ArchivedClientId == clientId)
            .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).FirstOrDefault();
        if (sale == null) return null;
        var types = await conn.Table<SaleTypeLink>().Where(x => x.SaleId == sale.Id).ToListAsync();
        var conducts = await conn.Table<SaleConductLink>().Where(x => x.SaleId == sale.Id).ToListAsync();
        return new(sale, types.Select(x => x.TypeId).ToList(), conducts.Select(x => x.ConductId).ToList());
    }

    public async Task<SaleRecord?> GetByIdAsync(string username, int saleId)
    {
        var conn = await database.GetConnectionAsync();
        var sale = await conn.Table<Sale>()
            .Where(x => x.Username == username && x.Id == saleId).FirstOrDefaultAsync();
        if (sale == null) return null;
        var types = await conn.Table<SaleTypeLink>().Where(x => x.SaleId == saleId).ToListAsync();
        var conducts = await conn.Table<SaleConductLink>().Where(x => x.SaleId == saleId).ToListAsync();
        return new(sale, types.Select(x => x.TypeId).ToList(), conducts.Select(x => x.ConductId).ToList());
    }

    public async Task SetConnectedAsync(string username, int saleId, DateTime date)
    {
        var conn = await database.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            var sale = db.Table<Sale>().FirstOrDefault(x => x.Id == saleId && x.Username == username);
            if (sale == null) return;
            sale.StatusCode = SaleStatusValues.Connected;
            sale.ConnectedDate = date.Date;
            sale.FollowUpDate = null;
            db.Update(sale);
            var ids = db.Table<SaleTypeLink>().Where(x => x.SaleId == saleId)
                .ToList().Select(x => x.TypeId).ToArray();
            database.Points.SyncSaleOccurrences(db, username, saleId, sale, ids);
        });
        database.Points.NotifyPointsChanged(username);
    }

    public async Task SetNotConnectedAsync(string username, int saleId)
    {
        var conn = await database.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            var sale = db.Table<Sale>().FirstOrDefault(x => x.Id == saleId && x.Username == username);
            if (sale == null) return;
            sale.StatusCode = SaleStatusValues.NotConnected;
            sale.ConnectedDate = null;
            db.Update(sale);
            var ids = db.Table<SaleTypeLink>().Where(x => x.SaleId == saleId)
                .ToList().Select(x => x.TypeId).ToArray();
            database.Points.SyncSaleOccurrences(db, username, saleId, sale, ids);
        });
        database.Points.NotifyPointsChanged(username);
    }

    public async Task<string> SetArchivedConductsAsync(Client client, IReadOnlyCollection<int> conductIds)
    {
        var names = await GetConductsAsync(client.Username);
        string text = string.Join(", ", names.Where(x => conductIds.Contains(x.Id)).Select(x => x.Name));
        var conn = await database.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            var sale = db.Table<Sale>().Where(x => x.Username == client.Username && x.ArchivedClientId == client.Id)
                .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).FirstOrDefault();
            if (sale != null)
            {
                db.Execute("DELETE FROM sale_conduct_links WHERE SaleId = ?", sale.Id);
                foreach (int id in conductIds.Distinct())
                    db.Insert(new SaleConductLink { SaleId = sale.Id, ConductId = id });
            }
            db.Execute("UPDATE clients SET SaleConducs = ? WHERE Id = ? AND Username = ?", text, client.Id, client.Username);
        });
        client.SaleConducs = text;
        return text;
    }

    public async Task SaveAsync(Sale sale, IReadOnlyCollection<int> typeIds, IReadOnlyCollection<int> conductIds)
    {
        if (sale.StatusCode == SaleStatusValues.Connected) sale.FollowUpDate = null;
        var conn = await database.GetConnectionAsync();
        await conn.RunInTransactionAsync(db => SaveInTransaction(db, sale, typeIds, conductIds));
        database.Points.NotifyPointsChanged(sale.Username);
    }

    public async Task<BatchSaleSaveResult> SaveBatchAsync(
        IReadOnlyList<SaleEntryDraft> entries, DateTime selectedMonth)
    {
        var errors = entries.Select(entry => SaleEntryValidation.Check(entry, selectedMonth)).ToArray();
        if (errors.Any(error => error != SaleEntryError.None) || entries.Count == 0)
            return new(errors, []);
        var conn = await database.GetConnectionAsync();
        var saleIds = new List<int>();
        await conn.RunInTransactionAsync(db =>
        {
            foreach (var entry in entries)
            {
                var sale = new Sale
                {
                    Username = entry.Username,
                    Name = entry.Name.Trim(),
                    ClientNumber = entry.ClientNumber.Trim(),
                    Date = entry.Date.Date,
                    StatusCode = entry.Connected ? SaleStatusValues.Connected : SaleStatusValues.NotConnected,
                    ConnectedDate = entry.Connected ? (entry.ConnectedDate ?? entry.Date).Date : null,
                    FollowUpDate = entry.Connected ? null : entry.FollowUpDate
                };
                SaveInTransaction(db, sale, entry.TypeIds, entry.ConductIds);
                saleIds.Add(sale.Id);
            }
        });
        database.Points.NotifyPointsChanged(entries[0].Username);
        return new(errors, saleIds);
    }

    private void SaveInTransaction(SQLiteConnection db, Sale sale,
        IReadOnlyCollection<int> typeIds, IReadOnlyCollection<int> conductIds)
    {
        if (sale.StatusCode == SaleStatusValues.Connected) sale.FollowUpDate = null;
        if (sale.Id == 0) db.Insert(sale);
        else db.Update(sale);
        db.Execute("DELETE FROM sale_type_links WHERE SaleId = ?", sale.Id);
        db.Execute("DELETE FROM sale_conduct_links WHERE SaleId = ?", sale.Id);
        foreach (int id in typeIds.Distinct()) db.Insert(new SaleTypeLink { SaleId = sale.Id, TypeId = id });
        foreach (int id in conductIds.Distinct()) db.Insert(new SaleConductLink { SaleId = sale.Id, ConductId = id });
        database.Points.SyncSaleOccurrences(db, sale.Username, sale.Id, sale, typeIds);
    }

    public async Task SetFollowUpDateAsync(string username, int saleId, DateTime? followUpDate)
    {
        var conn = await database.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            var sale = db.Table<Sale>().FirstOrDefault(x => x.Id == saleId && x.Username == username);
            if (sale == null) return;
            sale.FollowUpDate = sale.StatusCode == SaleStatusValues.Connected ? null : followUpDate;
            db.Update(sale);
        });
    }

    public async Task DeleteAsync(Sale sale)
    {
        var conn = await database.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            db.Execute("DELETE FROM sale_type_links WHERE SaleId = ?", sale.Id);
            db.Execute("DELETE FROM sale_conduct_links WHERE SaleId = ?", sale.Id);
            db.Execute("DELETE FROM sales WHERE Id = ? AND Username = ?", sale.Id, sale.Username);
            database.Points.SyncSaleOccurrences(db, sale.Username, sale.Id, null, []);
        });
        database.Points.NotifyPointsChanged(sale.Username);
    }

    internal static void AddArchivedSale(SQLiteConnection db, Client client, DateTime date,
        IReadOnlyList<int>? typeIds, IReadOnlyList<int>? conductIds, PointsService points)
    {
        var sale = new Sale { Username = client.Username, Date = date,
            ClientNumber = client.PhoneNumber, Name = client.Name, ArchivedClientId = client.Id };
        db.Insert(sale);
        foreach (int id in typeIds ?? []) db.Insert(new SaleTypeLink { SaleId = sale.Id, TypeId = id });
        foreach (int id in conductIds ?? []) db.Insert(new SaleConductLink { SaleId = sale.Id, ConductId = id });
        points.SyncSaleOccurrences(db, client.Username, sale.Id, sale, typeIds ?? []);
    }
}
