using System;
using System.Text.Json.Serialization;

public class Batch
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString(); // Cosmos DB requires an "id" field

    [JsonPropertyName("partitionKey")]
    public string PartitionKey { get; set; } = string.Empty; // Partition key for Cosmos DB

    public string BatchId
    {
        get => PartitionKey; // Alias PartitionKey as BatchId
        set => PartitionKey = value;
    }

    public string BatchName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? ExpirationDate { get; set; }

    public int UrlCount { get; set; }

    public int UserId { get; set; } // Foreign key to the user

    public bool IsDeleted { get; set; } = false; // Soft delete flag
}