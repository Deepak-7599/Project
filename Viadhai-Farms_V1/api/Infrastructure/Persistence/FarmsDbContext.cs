using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain.Entities;

namespace ViadhaiFarms.Api.Infrastructure.Persistence;

public sealed class FarmsDbContext(
    DbContextOptions<FarmsDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>(options)
{
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<AboutContent> AboutContent => Set<AboutContent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName).HasMaxLength(120).IsRequired();
            entity.Property(user => user.CreatedAt).IsRequired();
            entity.Property(user => user.IsActive).IsRequired();
            entity.HasIndex(user => user.NormalizedEmail)
                .HasDatabaseName("EmailIndex")
                .IsUnique()
                .HasFilter("[NormalizedEmail] IS NOT NULL");
        });

        modelBuilder.Entity<CustomerProfile>(entity =>
        {
            entity.HasKey(profile => profile.UserId);
            entity.Property(profile => profile.CompanyName).HasMaxLength(200);
            entity.Property(profile => profile.Country).HasMaxLength(100);
            entity.Property(profile => profile.Mobile).HasMaxLength(40);
            entity.Property(profile => profile.MarketingConsent)
                .HasDefaultValue(false)
                .IsRequired();
            entity.Property(profile => profile.MarketingConsentAt)
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .IsRequired();
            entity.HasOne(profile => profile.User)
                .WithOne(user => user.CustomerProfile)
                .HasForeignKey<CustomerProfile>(profile => profile.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Products_Price_NonNegative",
                "[Price] >= 0"));
            entity.Property(product => product.Type).HasMaxLength(120).IsRequired();
            entity.Property(product => product.Price).HasPrecision(18, 2);
            entity.Property(product => product.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
            entity.Property(product => product.Unit).HasMaxLength(40).IsRequired();
            entity.Property(product => product.ShortDescription).HasMaxLength(500).IsRequired();
            entity.Property(product => product.Specification).HasMaxLength(2000).IsRequired();
            entity.Property(product => product.Uses).HasMaxLength(1000).IsRequired();
            entity.Property(product => product.IsDeleted).HasDefaultValue(false).IsRequired();
            entity.HasIndex(product => new { product.IsDeleted, product.Type });
            entity.HasQueryFilter(product => !product.IsDeleted);
        });

        modelBuilder.Entity<ProductImage>(entity =>
        {
            entity.Property(image => image.ImageUrl).HasMaxLength(2048).IsRequired();
            entity.Property(image => image.AltText).HasMaxLength(200);
            entity.Property(image => image.DisplayOrder).HasDefaultValue(0);
            entity.Property(image => image.IsPrimary).HasDefaultValue(false);
            entity.HasIndex(image => new { image.ProductId, image.DisplayOrder });
            entity.HasOne(image => image.Product)
                .WithMany(product => product.Images)
                .HasForeignKey(image => image.ProductId)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<Enquiry>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Enquiries_QuantityRequired_Positive",
                "[QuantityRequired] IS NULL OR [QuantityRequired] > 0"));
            entity.Property(enquiry => enquiry.BuyerCompanyName).HasMaxLength(200);
            entity.Property(enquiry => enquiry.BuyerContactName).HasMaxLength(120);
            entity.Property(enquiry => enquiry.BuyerEmail).HasMaxLength(320).IsRequired();
            entity.Property(enquiry => enquiry.BuyerCountry).HasMaxLength(100);
            entity.Property(enquiry => enquiry.BuyerMobile).HasMaxLength(40);
            entity.Property(enquiry => enquiry.QuantityRequired).HasPrecision(18, 3);
            entity.Property(enquiry => enquiry.QuantityUnit).HasMaxLength(40);
            entity.Property(enquiry => enquiry.Message).HasMaxLength(4000).IsRequired();
            entity.Property(enquiry => enquiry.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(EnquiryStatus.Pending)
                .IsRequired();
            entity.HasIndex(enquiry => new { enquiry.CustomerId, enquiry.CreatedAt });
            entity.HasIndex(enquiry => new { enquiry.ProductId, enquiry.CreatedAt });
            entity.HasOne(enquiry => enquiry.Customer)
                .WithMany()
                .HasForeignKey(enquiry => enquiry.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(enquiry => enquiry.Product)
                .WithMany(product => product.Enquiries)
                .HasForeignKey(enquiry => enquiry.ProductId)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<AboutContent>(entity =>
        {
            entity.Property(content => content.SectionKey).HasMaxLength(100).IsRequired();
            entity.Property(content => content.Title).HasMaxLength(200).IsRequired();
            entity.Property(content => content.Body).IsRequired();
            entity.Property(content => content.ImageUrl).HasMaxLength(2048);
            entity.Property(content => content.IsPublished).HasDefaultValue(false);
            entity.HasIndex(content => content.SectionKey).IsUnique();
            entity.HasIndex(content => new { content.IsPublished, content.DisplayOrder });
            entity.HasOne(content => content.UpdatedByUser)
                .WithMany()
                .HasForeignKey(content => content.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    public override int SaveChanges() => SaveChanges(acceptAllChangesOnSuccess: true);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyProductSoftDelete();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken: cancellationToken);

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyProductSoftDelete();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyProductSoftDelete()
    {
        foreach (var entry in ChangeTracker.Entries<Product>()
                     .Where(entry => entry.State == EntityState.Deleted))
        {
            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            entry.Entity.UpdatedAt = DateTimeOffset.UtcNow;
        }
    }
}
