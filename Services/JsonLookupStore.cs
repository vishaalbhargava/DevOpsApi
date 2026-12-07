using System.Text.Json;
using MasterLookup.Api.Models;

namespace MasterLookup.Api.Services;

public sealed record StoreResult<T>(bool Success, T? Data = default, string? Error = null, bool NotFound = false)
{
    public static StoreResult<T> Ok(T data) => new(true, data);
    public static StoreResult<T> Fail(string error) => new(false, default, error);
    public static StoreResult<T> Missing(string error) => new(false, default, error, NotFound: true);
}

public sealed class JsonLookupStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _mastersPath;
    private readonly string _detailsPath;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public JsonLookupStore(IWebHostEnvironment env)
    {
        var dataDir = Path.Combine(env.ContentRootPath, "Data");
        Directory.CreateDirectory(dataDir);
        _mastersPath = Path.Combine(dataDir, "masters.json");
        _detailsPath = Path.Combine(dataDir, "master-details.json");

        EnsureSeededAsync().GetAwaiter().GetResult();
    }

    public async Task<IReadOnlyList<MasterItem>> GetMastersAsync(string? search, bool? activeOnly)
    {
        await _lock.WaitAsync();
        try
        {
            var masters = await ReadListAsync<MasterItem>(_mastersPath);
            IEnumerable<MasterItem> query = masters;

            if (activeOnly == true)
                query = query.Where(m => m.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(m =>
                    m.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    m.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (m.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            return query.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<MasterItem?> GetMasterByIdAsync(int id)
    {
        await _lock.WaitAsync();
        try
        {
            var masters = await ReadListAsync<MasterItem>(_mastersPath);
            return masters.FirstOrDefault(m => m.Id == id);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoreResult<MasterItem>> CreateMasterAsync(CreateMasterRequest request)
    {
        await _lock.WaitAsync();
        try
        {
            var masters = await ReadListAsync<MasterItem>(_mastersPath);
            var normalizedCode = request.Code.Trim().ToUpperInvariant();

            if (masters.Any(m => string.Equals(m.Code, normalizedCode, StringComparison.OrdinalIgnoreCase)))
                return StoreResult<MasterItem>.Fail($"Master code '{normalizedCode}' already exists.");

            var nextId = masters.Count == 0 ? 1 : masters.Max(m => m.Id) + 1;
            var item = new MasterItem
            {
                Id = nextId,
                Code = normalizedCode,
                Name = request.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                IsActive = request.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            masters.Add(item);
            await WriteListAsync(_mastersPath, masters);
            return StoreResult<MasterItem>.Ok(item);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoreResult<MasterItem>> UpdateMasterAsync(int id, UpdateMasterRequest request)
    {
        await _lock.WaitAsync();
        try
        {
            var masters = await ReadListAsync<MasterItem>(_mastersPath);
            var existing = masters.FirstOrDefault(m => m.Id == id);
            if (existing is null)
                return StoreResult<MasterItem>.Missing($"Master with id {id} was not found.");

            var normalizedCode = request.Code.Trim().ToUpperInvariant();
            if (masters.Any(m => m.Id != id && string.Equals(m.Code, normalizedCode, StringComparison.OrdinalIgnoreCase)))
                return StoreResult<MasterItem>.Fail($"Master code '{normalizedCode}' already exists.");

            existing.Code = normalizedCode;
            existing.Name = request.Name.Trim();
            existing.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            existing.IsActive = request.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;

            await WriteListAsync(_mastersPath, masters);
            return StoreResult<MasterItem>.Ok(existing);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoreResult<bool>> DeleteMasterAsync(int id)
    {
        await _lock.WaitAsync();
        try
        {
            var masters = await ReadListAsync<MasterItem>(_mastersPath);
            var removed = masters.RemoveAll(m => m.Id == id);
            if (removed == 0)
                return StoreResult<bool>.Missing($"Master with id {id} was not found.");

            var details = await ReadListAsync<MasterDetailItem>(_detailsPath);
            details.RemoveAll(d => d.MasterId == id);

            await WriteListAsync(_mastersPath, masters);
            await WriteListAsync(_detailsPath, details);
            return StoreResult<bool>.Ok(true);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoreResult<IReadOnlyList<MasterDetailItem>>> GetDetailsByMasterAsync(
        int masterId, string? search, bool? activeOnly)
    {
        await _lock.WaitAsync();
        try
        {
            var masters = await ReadListAsync<MasterItem>(_mastersPath);
            if (!masters.Any(m => m.Id == masterId))
                return StoreResult<IReadOnlyList<MasterDetailItem>>.Missing($"Master with id {masterId} was not found.");

            var details = await ReadListAsync<MasterDetailItem>(_detailsPath);
            IEnumerable<MasterDetailItem> query = details.Where(d => d.MasterId == masterId);

            if (activeOnly == true)
                query = query.Where(d => d.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(d =>
                    d.Key.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    d.Value.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (d.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            var ordered = query
                .OrderBy(d => d.SortOrder)
                .ThenBy(d => d.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return StoreResult<IReadOnlyList<MasterDetailItem>>.Ok(ordered);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<MasterDetailItem?> GetDetailByIdAsync(int id)
    {
        await _lock.WaitAsync();
        try
        {
            var details = await ReadListAsync<MasterDetailItem>(_detailsPath);
            return details.FirstOrDefault(d => d.Id == id);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoreResult<MasterDetailItem>> CreateDetailAsync(CreateMasterDetailRequest request)
    {
        await _lock.WaitAsync();
        try
        {
            var masters = await ReadListAsync<MasterItem>(_mastersPath);
            if (!masters.Any(m => m.Id == request.MasterId))
                return StoreResult<MasterDetailItem>.Missing($"Master with id {request.MasterId} was not found.");

            var details = await ReadListAsync<MasterDetailItem>(_detailsPath);
            var normalizedKey = request.Key.Trim();

            if (details.Any(d =>
                d.MasterId == request.MasterId &&
                string.Equals(d.Key, normalizedKey, StringComparison.OrdinalIgnoreCase)))
            {
                return StoreResult<MasterDetailItem>.Fail(
                    $"Key '{normalizedKey}' already exists in this master.");
            }

            var nextId = details.Count == 0 ? 1 : details.Max(d => d.Id) + 1;
            var item = new MasterDetailItem
            {
                Id = nextId,
                MasterId = request.MasterId,
                Key = normalizedKey,
                Value = request.Value.Trim(),
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                SortOrder = request.SortOrder,
                IsActive = request.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            details.Add(item);
            await WriteListAsync(_detailsPath, details);
            return StoreResult<MasterDetailItem>.Ok(item);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoreResult<MasterDetailItem>> UpdateDetailAsync(int id, UpdateMasterDetailRequest request)
    {
        await _lock.WaitAsync();
        try
        {
            var details = await ReadListAsync<MasterDetailItem>(_detailsPath);
            var existing = details.FirstOrDefault(d => d.Id == id);
            if (existing is null)
                return StoreResult<MasterDetailItem>.Missing($"Detail item with id {id} was not found.");

            var normalizedKey = request.Key.Trim();
            if (details.Any(d =>
                d.Id != id &&
                d.MasterId == existing.MasterId &&
                string.Equals(d.Key, normalizedKey, StringComparison.OrdinalIgnoreCase)))
            {
                return StoreResult<MasterDetailItem>.Fail(
                    $"Key '{normalizedKey}' already exists in this master.");
            }

            existing.Key = normalizedKey;
            existing.Value = request.Value.Trim();
            existing.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            existing.SortOrder = request.SortOrder;
            existing.IsActive = request.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;

            await WriteListAsync(_detailsPath, details);
            return StoreResult<MasterDetailItem>.Ok(existing);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoreResult<bool>> DeleteDetailAsync(int id)
    {
        await _lock.WaitAsync();
        try
        {
            var details = await ReadListAsync<MasterDetailItem>(_detailsPath);
            var removed = details.RemoveAll(d => d.Id == id);
            if (removed == 0)
                return StoreResult<bool>.Missing($"Detail item with id {id} was not found.");

            await WriteListAsync(_detailsPath, details);
            return StoreResult<bool>.Ok(true);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoreResult<LookupResponseDto>> GetLookupByMasterCodeAsync(string masterCode)
    {
        await _lock.WaitAsync();
        try
        {
            var masters = await ReadListAsync<MasterItem>(_mastersPath);
            var master = masters.FirstOrDefault(m =>
                m.IsActive &&
                string.Equals(m.Code, masterCode.Trim(), StringComparison.OrdinalIgnoreCase));

            if (master is null)
                return StoreResult<LookupResponseDto>.Missing($"Active master '{masterCode}' was not found.");

            var details = await ReadListAsync<MasterDetailItem>(_detailsPath);
            var pairs = details
                .Where(d => d.MasterId == master.Id && d.IsActive)
                .OrderBy(d => d.SortOrder)
                .ThenBy(d => d.Key, StringComparer.OrdinalIgnoreCase)
                .Select(d => new LookupPairDto(d.Key, d.Value))
                .ToList();

            return StoreResult<LookupResponseDto>.Ok(new LookupResponseDto(master.Code, master.Name, pairs));
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task EnsureSeededAsync()
    {
        var now = DateTime.UtcNow;
        if (!File.Exists(_mastersPath))
        {
            var seedMasters = new List<MasterItem>
            {
                new() { Id = 1, Code = "COUNTRY", Name = "Countries", Description = "ISO country code to name lookup", IsActive = true, CreatedAt = now },
                new() { Id = 2, Code = "CURRENCY", Name = "Currencies", Description = "Supported billing currencies", IsActive = true, CreatedAt = now },
                new() { Id = 3, Code = "DEPARTMENT", Name = "Departments", Description = "Internal organization departments", IsActive = true, CreatedAt = now },
                new() { Id = 4, Code = "PRIORITY", Name = "Ticket Priorities", Description = "Support ticket severity levels", IsActive = true, CreatedAt = now }
            };
            await WriteListAsync(_mastersPath, seedMasters);
        }

        if (!File.Exists(_detailsPath))
        {
            var seedDetails = new List<MasterDetailItem>
            {
                new() { Id = 1, MasterId = 1, Key = "US", Value = "United States", Description = "North America", SortOrder = 1, IsActive = true, CreatedAt = now },
                new() { Id = 2, MasterId = 1, Key = "IN", Value = "India", Description = "Asia Pacific", SortOrder = 2, IsActive = true, CreatedAt = now },
                new() { Id = 3, MasterId = 1, Key = "GB", Value = "United Kingdom", Description = "Europe", SortOrder = 3, IsActive = true, CreatedAt = now },
                new() { Id = 4, MasterId = 1, Key = "DE", Value = "Germany", Description = "Europe", SortOrder = 4, IsActive = true, CreatedAt = now },

                new() { Id = 5, MasterId = 2, Key = "USD", Value = "US Dollar ($)", SortOrder = 1, IsActive = true, CreatedAt = now },
                new() { Id = 6, MasterId = 2, Key = "INR", Value = "Indian Rupee (₹)", SortOrder = 2, IsActive = true, CreatedAt = now },
                new() { Id = 7, MasterId = 2, Key = "EUR", Value = "Euro (€)", SortOrder = 3, IsActive = true, CreatedAt = now },

                new() { Id = 8, MasterId = 3, Key = "ENG", Value = "Engineering", Description = "Product & Platform", SortOrder = 1, IsActive = true, CreatedAt = now },
                new() { Id = 9, MasterId = 3, Key = "OPS", Value = "DevOps & SRE", Description = "Infrastructure", SortOrder = 2, IsActive = true, CreatedAt = now },
                new() { Id = 10, MasterId = 3, Key = "FIN", Value = "Finance", SortOrder = 3, IsActive = true, CreatedAt = now },

                new() { Id = 11, MasterId = 4, Key = "P1", Value = "Critical", Description = "Immediate response", SortOrder = 1, IsActive = true, CreatedAt = now },
                new() { Id = 12, MasterId = 4, Key = "P2", Value = "High", SortOrder = 2, IsActive = true, CreatedAt = now },
                new() { Id = 13, MasterId = 4, Key = "P3", Value = "Normal", SortOrder = 3, IsActive = true, CreatedAt = now },
                new() { Id = 14, MasterId = 4, Key = "P4", Value = "Low", SortOrder = 4, IsActive = false, CreatedAt = now }
            };
            await WriteListAsync(_detailsPath, seedDetails);
        }
    }

    private static async Task<List<T>> ReadListAsync<T>(string path)
    {
        if (!File.Exists(path))
            return [];

        await using var stream = File.OpenRead(path);
        var items = await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions);
        return items ?? [];
    }

    private static async Task WriteListAsync<T>(string path, List<T> items)
    {
        var tempPath = $"{path}.tmp";
        await using (var stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, items, JsonOptions);
        }
        File.Move(tempPath, path, overwrite: true);
    }
}
