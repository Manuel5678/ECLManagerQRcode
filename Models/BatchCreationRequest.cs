using System.ComponentModel.DataAnnotations;

public class BatchCreationRequest
{
    [Required]
    public string BatchName { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Range(1, 5000, ErrorMessage = "URL count must be between 1 and 5000.")]
    public int UrlCount { get; set; }

    public DateTime? ExpirationDate { get; set; }
}