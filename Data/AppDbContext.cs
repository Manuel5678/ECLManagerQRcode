using EclQrCodeManagerAPI.Entities;
using Microsoft.EntityFrameworkCore;

namespace EclQrCodeManagerAPI.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<GenericDocument> GenericDocuments { get; set; } = null!;
        public DbSet<Batch> Batches { get; set; } // Existing Batch table
        public DbSet<ShortUrl> ShortUrls { get; set; } // Existing ShortUrl table
        public DbSet<Sequence> Sequences { get; set; } // Add this for Sequence table

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Batch entity
            modelBuilder.Entity<Batch>(entity =>
            {
                entity.ToContainer("Batches"); // Cosmos container name
                entity.HasPartitionKey(b => b.BatchId); // Partition key
                entity.HasKey(b => b.Id); // Primary key
                entity.HasNoDiscriminator();

                //// Map properties to Cosmos DB columns
                //entity.Property(b => b.BatchId).ToJsonProperty("BatchId");
                //entity.Property(b => b.UserId).ToJsonProperty("UserID");
                //entity.Property(b => b.BatchName).ToJsonProperty("BatchName");
                //entity.Property(b => b.Description).ToJsonProperty("Description");
                //entity.Property(b => b.UrlCount).ToJsonProperty("UrlCount");
                //entity.Property(b => b.QrGenerationStatus).ToJsonProperty("QrGenerationStatus");
                //entity.Property(b => b.CsvBlobUrl).ToJsonProperty("CsvBlobUrl");
                //entity.Property(b => b.ExpirationDate).ToJsonProperty("ExpirationDate");
                //entity.Property(b => b.CreatedAt).ToJsonProperty("CreatedAt");
                //entity.Property(b => b.CreatedBy).ToJsonProperty("CreatedBy");
                //entity.Property(b => b.ModifiedAt).ToJsonProperty("ModifiedAt");
                //entity.Property(b => b.ModifiedBy).ToJsonProperty("ModifiedBy");
                //entity.Property(b => b.IsDeleted).ToJsonProperty("IsDeleted");
            });

            // Configure ShortUrl entity
            modelBuilder.Entity<ShortUrl>(entity =>
            {
                entity.ToContainer("Short_urls"); // Cosmos container name
                entity.HasPartitionKey(s => s.Short_url_id); // Partition key
                entity.HasKey(s => s.Id); // Primary key
                entity.HasNoDiscriminator();

                //// Map properties to Cosmos DB columns
                //entity.Property(s => s.ShortUrlId).ToJsonProperty("Short_url_id");
                //entity.Property(s => s.UserId).ToJsonProperty("User_id");
                //entity.Property(s => s.BatchId).ToJsonProperty("Batch_id");
                //entity.Property(s => s.Code).ToJsonProperty("Code");
                //entity.Property(s => s.ShortUrl).ToJsonProperty("Short_url");
                //entity.Property(s => s.DestinationUrl).ToJsonProperty("Destination_url");
                //entity.Property(s => s.QrCodeBlobUrl).ToJsonProperty("Qr_code_blob_url");
                //entity.Property(s => s.ClickCount).ToJsonProperty("Click_count");
                //entity.Property(s => s.Status).ToJsonProperty("Status");
                //entity.Property(s => s.ExpirationDate).ToJsonProperty("Expiration_date");
                //entity.Property(s => s.CreatedAt).ToJsonProperty("Created_at");
                //entity.Property(s => s.CreatedBy).ToJsonProperty("Created_by");
                //entity.Property(s => s.ModifiedAt).ToJsonProperty("Modified_at");
                //entity.Property(s => s.ModifiedBy).ToJsonProperty("Modified_by");
            });

            // Configure Sequence entity
            modelBuilder.Entity<Sequence>(entity =>
            {
                entity.HasKey(s => s.Id);
            });

            // Configure User entity
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToContainer("Users"); // Cosmos container name
                entity.HasPartitionKey(u => u.PartitionKey); // Partition key
                entity.HasKey(u => u.Id); // Primary key

                // Configure additional Cosmos DB fields
                entity.Property(u => u.VerificationToken).HasMaxLength(100);
                entity.Property(u => u.ResetToken).HasMaxLength(100);
            });
        }
    }
}


