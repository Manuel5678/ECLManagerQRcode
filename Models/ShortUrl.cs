using System;

public class ShortUrl
{
    public string Id { get; set; } = Guid.NewGuid().ToString(); // Unique identifier for Cosmos DB
    public string BatchId { get; set; } // Foreign key to Batch
    public string Short_url_id { get; set; } // Unique short code
    public string GeneratedShortUrl { get; set; } // Generated short URL (renamed from ShortUrls)
    public string DestinationUrl { get; set; } // Original destination URL
    public DateTime CreatedAt { get; set; } // Creation timestamp
    public string CreatedBy { get; set; } // Creator's username
    public DateTime? ExpirationDate { get; set; } // Expiration date
    public bool Status { get; set; } = true; // Active/inactive status
}