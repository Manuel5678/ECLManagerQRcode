using EclQrCodeManagerAPI.Data;

public class BatchService : IBatchService
{
    private readonly AppDbContext _db;

    public BatchService(AppDbContext db)
    {
        _db = db;
    }

    public async Task CreateBatchAsync(Batch batch, List<string> codes)
    {
        try
        {
            // Save batch
            await _db.Batches.AddAsync(batch);
            await _db.SaveChangesAsync();

            // Save short URLs
            var shortUrls = codes.Select(code => new ShortUrl
            {
                BatchId = batch.Id,
                Short_url_id = ExtractShortUrlId(code),
                GeneratedShortUrl = code,
                DestinationUrl = GenerateDestinationUrl(code), // Replace with actual logic
                CreatedAt = DateTime.UtcNow,
                CreatedBy = batch.CreatedBy,
                ExpirationDate = batch.ExpirationDate,
                Status = true
            });

            await _db.ShortUrls.AddRangeAsync(shortUrls);
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to create batch and short URLs.", ex);
        }
    }

    private string ExtractShortUrlId(string code)
    {
        // Extract the short URL ID from the code
        var lastSlashIndex = code.LastIndexOf('/');
        return lastSlashIndex >= 0 ? code.Substring(lastSlashIndex + 1) : code;
    }

    private string GenerateDestinationUrl(string code)
    {
        // Placeholder logic for generating the destination URL
        // Replace with actual implementation if needed
        return $"https://ecolab.com/{ExtractShortUrlId(code)}";
    }
}