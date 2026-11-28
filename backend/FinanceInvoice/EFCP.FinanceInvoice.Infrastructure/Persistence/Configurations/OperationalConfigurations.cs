using EFCP.FinanceInvoice.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFCP.FinanceInvoice.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.PaymentReference).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.TenantId, x.InvoiceId });
        builder.HasIndex(x => new { x.TenantId, x.PaymentReference }).IsUnique();

        builder.HasOne(x => x.Invoice)
            .WithMany(i => i.Payments)
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Documents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.BlobContainer).HasMaxLength(100).IsRequired();
        builder.Property(x => x.BlobName).HasMaxLength(500).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(256).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(120).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.InvoiceId });

        builder.HasOne(x => x.Invoice)
            .WithMany(i => i.Documents)
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyRecords");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Endpoint).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ResponseBodyJson).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.IdempotencyKey, x.Endpoint }).IsUnique();
    }
}

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EventType).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PayloadJson).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(2000);

        builder.HasIndex(x => new { x.ProcessedAtUtc, x.OccurredAtUtc });
    }
}

public sealed class ProcessedEventConfiguration : IEntityTypeConfiguration<ProcessedEvent>
{
    public void Configure(EntityTypeBuilder<ProcessedEvent> builder)
    {
        builder.ToTable("ProcessedEvents");
        builder.HasKey(x => new { x.EventId, x.ConsumerName });
        builder.Property(x => x.ConsumerName).HasMaxLength(120).IsRequired();
    }
}

public sealed class TenantEntitlementSnapshotConfiguration : IEntityTypeConfiguration<TenantEntitlementSnapshot>
{
    public void Configure(EntityTypeBuilder<TenantEntitlementSnapshot> builder)
    {
        builder.ToTable("TenantEntitlementSnapshots");
        builder.HasKey(x => x.TenantId);

        builder.Property(x => x.GstStateCode).HasMaxLength(2).IsFixedLength().IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        builder.Property(x => x.PlanCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.SubscriptionStatus).HasMaxLength(30).IsRequired();
    }
}

public sealed class DepartmentSnapshotConfiguration : IEntityTypeConfiguration<DepartmentSnapshot>
{
    public void Configure(EntityTypeBuilder<DepartmentSnapshot> builder)
    {
        builder.ToTable("DepartmentSnapshots");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(40).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.Code });
    }
}
