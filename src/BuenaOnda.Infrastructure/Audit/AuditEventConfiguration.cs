using BuenaOnda.Application.Audit;
using BuenaOnda.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Audit;

internal sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    private const string UserActor = "USER";
    private const string SystemActor = "SYSTEM";

    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("audit_events", table => table.HasCheckConstraint(
            "ck_audit_events_actor_type",
            $"actor_type IN ('{UserActor}', '{SystemActor}')"));

        builder.Property(audit => audit.UserId);
        builder.Property(audit => audit.ActorType)
            .HasConversion(
                type => type == ActorType.User ? UserActor : SystemActor,
                code => code == UserActor ? ActorType.User : ActorType.System)
            .HasMaxLength(20)
            .HasDefaultValue(ActorType.User);
        builder.Property(audit => audit.EventType).HasMaxLength(100);
        builder.Property(audit => audit.EntityType).HasMaxLength(100);
        builder.Property(audit => audit.EntityId);
        builder.Property(audit => audit.OperationId);
        builder.Property(audit => audit.OldValues).HasColumnType("jsonb");
        builder.Property(audit => audit.NewValues).HasColumnType("jsonb");
        builder.Property(audit => audit.Metadata).HasColumnType("jsonb").HasDefaultValueSql("'{}'::jsonb");
        builder.Property(audit => audit.IpAddress);
        builder.Property(audit => audit.UserAgent);
        builder.Property(audit => audit.OccurredAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(audit => new { audit.UserId, audit.OccurredAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_audit_events_user_occurred_at");
        builder.HasIndex(audit => new { audit.EntityType, audit.EntityId, audit.OccurredAt })
            .IsDescending(false, false, true)
            .HasDatabaseName("ix_audit_events_entity");
        builder.HasIndex(audit => audit.OperationId)
            .HasFilter("operation_id IS NOT NULL")
            .HasDatabaseName("ix_audit_events_operation_id");

        builder.HasOne<AppUser>().WithMany()
            .HasForeignKey(audit => audit.UserId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_audit_events_user");
    }
}
