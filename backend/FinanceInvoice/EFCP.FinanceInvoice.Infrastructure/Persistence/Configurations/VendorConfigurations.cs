using EFCP.FinanceInvoice.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFCP.FinanceInvoice.Infrastructure.Persistence.Configurations;

public sealed class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> builder)
    {
        builder.ToTable("Vendors");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.LegalName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Gstin).HasMaxLength(15).IsFixedLength().IsRequired();
        builder.Property(x => x.Pan).HasMaxLength(10).IsFixedLength().IsRequired();
        builder.Property(x => x.StateCode).HasMaxLength(2).IsFixedLength().IsRequired();
        builder.Property(x => x.ContactEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.ContactPhone).HasMaxLength(30);
        builder.Property(x => x.BankAccountNumberMasked).HasMaxLength(30);
        builder.Property(x => x.IfscCode).HasMaxLength(15);
        builder.Property(x => x.VerificationStatus).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.VerificationRemarks).HasMaxLength(500);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.TenantId, x.Gstin }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.IsActive });
    }
}

public sealed class VendorDocumentConfiguration : IEntityTypeConfiguration<VendorDocument>
{
    public void Configure(EntityTypeBuilder<VendorDocument> builder)
    {
        builder.ToTable("VendorDocuments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DocumentType).HasMaxLength(60).IsRequired();
        builder.Property(x => x.BlobPath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(256).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.VendorId });

        builder.HasOne(x => x.Vendor)
            .WithMany(v => v.Documents)
            .HasForeignKey(x => x.VendorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
