using EFCP.FinanceInvoice.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFCP.FinanceInvoice.Infrastructure.Persistence.Configurations;

public sealed class ApprovalWorkflowConfiguration : IEntityTypeConfiguration<ApprovalWorkflow>
{
    public void Configure(EntityTypeBuilder<ApprovalWorkflow> builder)
    {
        builder.ToTable("ApprovalWorkflows");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.IsDefault, x.IsActive });
    }
}

public sealed class ApprovalRuleConfiguration : IEntityTypeConfiguration<ApprovalRule>
{
    public void Configure(EntityTypeBuilder<ApprovalRule> builder)
    {
        builder.ToTable("ApprovalRules");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.MinAmount).HasPrecision(18, 2);
        builder.Property(x => x.MaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.RequiredRoleName).HasMaxLength(100).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.WorkflowId, x.StepOrder });

        builder.HasOne(x => x.Workflow)
            .WithMany(w => w.Rules)
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ApprovalStepConfiguration : IEntityTypeConfiguration<ApprovalStep>
{
    public void Configure(EntityTypeBuilder<ApprovalStep> builder)
    {
        builder.ToTable("ApprovalSteps");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.RequiredRoleName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.TenantId, x.InvoiceId, x.StepOrder });
        builder.HasIndex(x => new { x.TenantId, x.Status, x.RequiredRoleName, x.AssignedUserId });

        builder.HasOne(x => x.Invoice)
            .WithMany(i => i.ApprovalSteps)
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ApprovalActionConfiguration : IEntityTypeConfiguration<ApprovalAction>
{
    public void Configure(EntityTypeBuilder<ApprovalAction> builder)
    {
        builder.ToTable("ApprovalActions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Comment).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.ApprovalStepId });

        builder.HasOne(x => x.ApprovalStep)
            .WithMany(s => s.Actions)
            .HasForeignKey(x => x.ApprovalStepId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
