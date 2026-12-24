using Microsoft.EntityFrameworkCore;
using Sany3y.Api.Models;

namespace Sany3y.Api.Data;

public class Sany3yDbContext(DbContextOptions<Sany3yDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<SubCategory> SubCategories => Set<SubCategory>();
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.UserId);
            entity.Property(u => u.UserId).ValueGeneratedOnAdd();
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(16);
            entity.Property(u => u.FullName).HasMaxLength(150);
            entity.Property(u => u.PhoneNumber).HasMaxLength(20);
            entity.Property(u => u.Email).HasMaxLength(256);
            entity.Property(u => u.PasswordHash).HasMaxLength(256);

            entity.HasIndex(u => u.PhoneNumber).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<ServiceCategory>(entity =>
        {
            entity.HasKey(c => c.Code);
            entity.Property(c => c.Code).HasMaxLength(64);
            entity.Property(c => c.Name).HasMaxLength(100);

            entity.HasData(ServiceCatalog.SeedCategories());
        });

        modelBuilder.Entity<SubCategory>(entity =>
        {
            entity.HasKey(s => s.Code);
            entity.Property(s => s.Code).HasMaxLength(64);
            entity.Property(s => s.CategoryCode).HasMaxLength(64);
            entity.Property(s => s.Name).HasMaxLength(100);
            // Enforces that a subcategory belongs to its category (composite FK from Requests).
            entity.HasIndex(s => new { s.CategoryCode, s.Code }).IsUnique();

            entity.HasOne(s => s.Category)
                .WithMany(c => c.SubCategories)
                .HasForeignKey(s => s.CategoryCode)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasData(ServiceCatalog.SeedSubCategories());
        });

        modelBuilder.Entity<Technician>(entity =>
        {
            entity.HasKey(t => t.TechnicianId);
            entity.Property(t => t.VerificationStatus).HasConversion<string>().HasMaxLength(16);
            entity.Property(t => t.AverageRating).HasPrecision(3, 2);

            entity.HasOne(t => t.User)
                .WithOne(u => u.Technician)
                .HasForeignKey<Technician>(t => t.TechnicianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(t => t.Category)
                .WithMany(c => c.Technicians)
                .HasForeignKey(t => t.CategoryCode)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.ActiveRequest)
                .WithMany()
                .HasForeignKey(t => t.ActiveRequestId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(t => t.CategoryCode);
            entity.HasIndex(t => t.ActiveRequestId).IsUnique().HasFilter("\"ActiveRequestId\" IS NOT NULL");

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Technicians_AverageRating", "\"AverageRating\" >= 0 AND \"AverageRating\" <= 5");
                t.HasCheckConstraint("CK_Technicians_Latitude",
                    "\"LastKnownLatitude\" IS NULL OR (\"LastKnownLatitude\" >= -90 AND \"LastKnownLatitude\" <= 90)");
                t.HasCheckConstraint("CK_Technicians_Longitude",
                    "\"LastKnownLongitude\" IS NULL OR (\"LastKnownLongitude\" >= -180 AND \"LastKnownLongitude\" <= 180)");
            });
        });

        modelBuilder.Entity<Request>(entity =>
        {
            entity.HasKey(r => r.RequestId);
            entity.Property(r => r.RequestId).ValueGeneratedOnAdd();
            entity.Property(r => r.CategoryCode).HasMaxLength(64);
            entity.Property(r => r.SubCategoryCode).HasMaxLength(64);
            entity.Property(r => r.ZoneClass).HasMaxLength(16);
            entity.Property(r => r.Description).HasMaxLength(1000);
            entity.Property(r => r.BenchmarkPrice).HasPrecision(10, 2);
            entity.Property(r => r.PriceRangeMin).HasPrecision(10, 2);
            entity.Property(r => r.PriceRangeMax).HasPrecision(10, 2);
            entity.Property(r => r.CustomerOfferPrice).HasPrecision(10, 2);
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
            entity.Property(r => r.ModelVersion).HasMaxLength(40);

            entity.HasOne(r => r.Customer)
                .WithMany(u => u.ServiceRequests)
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Category)
                .WithMany(c => c.ServiceRequests)
                .HasForeignKey(r => r.CategoryCode)
                .OnDelete(DeleteBehavior.Restrict);

            // Composite FK guarantees SubCategoryCode belongs to CategoryCode.
            entity.HasOne(r => r.SubCategory)
                .WithMany(s => s.ServiceRequests)
                .HasForeignKey(r => new { r.CategoryCode, r.SubCategoryCode })
                .HasPrincipalKey(s => new { s.CategoryCode, s.Code })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.AssignedTechnician)
                .WithMany(t => t.AssignedRequests)
                .HasForeignKey(r => r.AssignedTechnicianId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.AcceptedBid)
                .WithOne()
                .HasForeignKey<Request>(r => r.AcceptedBidId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => r.CustomerId);
            entity.HasIndex(r => new { r.Status, r.CategoryCode });
            entity.HasIndex(r => r.AssignedTechnicianId);

            entity.ToTable(r =>
            {
                r.HasCheckConstraint("CK_Requests_Benchmark", "\"BenchmarkPrice\" >= 0");
                r.HasCheckConstraint("CK_Requests_PriceRange", "\"PriceRangeMin\" <= \"PriceRangeMax\"");
                r.HasCheckConstraint("CK_Requests_Distance", "\"DistanceKm\" >= 0 AND \"DistanceKm\" <= 50");
                r.HasCheckConstraint("CK_Requests_Location",
                    "\"Latitude\" >= -90 AND \"Latitude\" <= 90 AND \"Longitude\" >= -180 AND \"Longitude\" <= 180");
                r.HasCheckConstraint("CK_Requests_Offer",
                    "\"CustomerOfferPrice\" IS NULL OR (\"CustomerOfferPrice\" >= \"PriceRangeMin\" AND \"CustomerOfferPrice\" <= \"PriceRangeMax\")");
            });
        });

        modelBuilder.Entity<Bid>(entity =>
        {
            entity.HasKey(b => b.BidId);
            entity.Property(b => b.BidId).ValueGeneratedOnAdd();
            entity.Property(b => b.Price).HasPrecision(10, 2);
            entity.Property(b => b.Status).HasConversion<string>().HasMaxLength(16);

            entity.HasOne(b => b.Request)
                .WithMany(r => r.Bids)
                .HasForeignKey(b => b.RequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(b => b.Technician)
                .WithMany(t => t.Bids)
                .HasForeignKey(b => b.TechnicianId)
                .OnDelete(DeleteBehavior.Restrict);

            // Many technicians may place pending bids on one request,
            // but a technician has at most one active bid per request and
            // at most one bid can be accepted per request.
            entity.HasIndex(b => new { b.RequestId, b.TechnicianId })
                .IsUnique()
                .HasFilter("\"Status\" IN ('Pending', 'Accepted')");

            entity.HasIndex(b => b.RequestId)
                .IsUnique()
                .HasFilter("\"Status\" = 'Accepted'");

            entity.ToTable(b =>
            {
                b.HasCheckConstraint("CK_Bids_Price", "\"Price\" > 0");
                b.HasCheckConstraint("CK_Bids_Eta", "\"EtaMinutes\" > 0");
            });
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasKey(r => r.ReviewId);
            entity.Property(r => r.ReviewId).ValueGeneratedOnAdd();
            entity.Property(r => r.ReviewText).HasMaxLength(1000);

            entity.HasOne(r => r.Request)
                .WithOne(req => req.Review)
                .HasForeignKey<Review>(r => r.RequestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Customer)
                .WithMany(u => u.ReviewsWritten)
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Technician)
                .WithMany(t => t.Reviews)
                .HasForeignKey(r => r.TechnicianId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => r.RequestId).IsUnique();

            entity.ToTable(r => r.HasCheckConstraint("CK_Reviews_Rating", "\"Rating\" >= 1 AND \"Rating\" <= 5"));
        });
    }
}
