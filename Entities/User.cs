using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace EclQrCodeManagerAPI.Entities
{
    public class User
    {
        // Internal DB key - do not serialize to JSON/Cosmos
        [Key]
        [System.Text.Json.Serialization.JsonIgnore]   // fully-qualified to avoid ambiguity
        [Newtonsoft.Json.JsonIgnore]
        public int UserID { get; set; }

        // Cosmos id (string) used by EF/Cosmos
        [JsonPropertyName("id")]
        [Newtonsoft.Json.JsonProperty("id")]
        public string? Id { get; set; } = Guid.NewGuid().ToString();

        // Partition key for Cosmos (kept in sync with Email when needed)
        [JsonPropertyName("partitionKey")]
        [Newtonsoft.Json.JsonProperty("partitionKey")]
        public string? PartitionKey { get; set; }

        // Email (application required field)
        [Required]
        [JsonPropertyName("email")]
        [Newtonsoft.Json.JsonProperty("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("username")]
        [Newtonsoft.Json.JsonProperty("username")]
        public string? Username { get; set; }

        [JsonPropertyName("passwordHash")]
        [Newtonsoft.Json.JsonProperty("passwordHash")]
        public string? PasswordHash { get; set; }

        [JsonPropertyName("role")]
        [Newtonsoft.Json.JsonProperty("role")]
        public string? Role { get; set; }

        [JsonPropertyName("createdAt")]
        [Newtonsoft.Json.JsonProperty("createdAt")]
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [JsonPropertyName("lastLoginDate")]
        [Newtonsoft.Json.JsonProperty("lastLoginDate")]
        public DateTime? LastLoginDate { get; set; }

        // Stored as 'emailVerified' in JSON/Cosmos
        [JsonPropertyName("emailVerified")]
        [Newtonsoft.Json.JsonProperty("emailVerified")]
        public bool Status { get; set; }

        [JsonPropertyName("division")]
        [Newtonsoft.Json.JsonProperty("division")]
        public string? Division { get; set; }

        [JsonPropertyName("businessUnit")]
        [Newtonsoft.Json.JsonProperty("businessUnit")]
        public string? BusinessUnit { get; set; }

        [JsonPropertyName("ssoProviderId")]
        [Newtonsoft.Json.JsonProperty("ssoProviderId")]
        public string? SSO_Provider_ID { get; set; }

        [JsonPropertyName("ssoProvider")]
        [Newtonsoft.Json.JsonProperty("ssoProvider")]
        public string? SSO_Provider { get; set; }

        [JsonPropertyName("verificationToken")]
        [Newtonsoft.Json.JsonProperty("verificationToken")]
        public string? VerificationToken { get; set; }

        [JsonPropertyName("verificationTokenExpiry")]
        [Newtonsoft.Json.JsonProperty("verificationTokenExpiry")]
        public DateTime? VerificationTokenExpiry { get; set; }

        [JsonPropertyName("resetToken")]
        [Newtonsoft.Json.JsonProperty("resetToken")]
        public string? ResetToken { get; set; }

        [JsonPropertyName("resetTokenExpiry")]
        [Newtonsoft.Json.JsonProperty("resetTokenExpiry")]
        public DateTime? ResetTokenExpiry { get; set; }

        [JsonPropertyName("failedLoginAttempts")]
        [Newtonsoft.Json.JsonProperty("failedLoginAttempts")]
        public int FailedLoginAttempts { get; set; }

        [JsonPropertyName("lockoutEndTime")]
        [Newtonsoft.Json.JsonProperty("lockoutEndTime")]
        public DateTime? LockoutEndTime { get; set; }
    }
}