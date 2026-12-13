using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Ingestion;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>
/// Agent definition persistence (owner design 2026-12-13). Same physical
/// conventions as the catalog (P1-A): UUIDv7 keys, snake_case English
/// names, RESTRICT foreign keys, xmin concurrency. Versions are
/// immutable history rows; there is no soft-delete for definitions or
/// versions — an agent is deactivated instead.
/// </summary>
internal sealed class AgentDefinitionConfiguration
    : IEntityTypeConfiguration<AgentDefinition>
{
    public void Configure(EntityTypeBuilder<AgentDefinition> builder)
    {
        builder.ToTable("agent_definitions", table =>
        {
            table.HasCheckConstraint(
                "ck_agent_definitions_target",
                "target IN ('artist', 'person', 'title', 'song')");
            table.HasCheckConstraint(
                "ck_agent_definitions_key_length",
                $"char_length(key) BETWEEN 1 AND {AgentDefinition.KeyMaxLength}");
            table.HasCheckConstraint(
                "ck_agent_definitions_name_length",
                $"char_length(name) BETWEEN 1 AND {AgentDefinition.NameMaxLength}");
            table.HasCheckConstraint(
                "ck_agent_definitions_current_version",
                "current_version >= 1");
        });
        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey(definition => definition.Id);
        builder.Property(definition => definition.Id)
            .HasColumnName("id").ValueGeneratedNever();
        builder.Property(definition => definition.Key)
            .HasColumnName("key")
            .HasMaxLength(AgentDefinition.KeyMaxLength)
            .IsRequired();
        builder.Property(definition => definition.Name)
            .HasColumnName("name")
            .HasMaxLength(AgentDefinition.NameMaxLength)
            .IsRequired();
        builder.Property(definition => definition.Target)
            .HasColumnName("target")
            .HasConversion(new AgentTargetConverter())
            .IsRequired();
        builder.Property(definition => definition.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();
        builder.Property(definition => definition.CurrentVersion)
            .HasColumnName("current_version")
            .HasDefaultValue(1)
            .IsRequired();
        builder.Property(definition => definition.CreatedAt)
            .HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(definition => definition.UpdatedAt)
            .HasColumnName("updated_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.HasIndex(definition => definition.Key)
            .IsUnique()
            .HasDatabaseName("ux_agent_definitions_key");
    }
}

internal sealed class AgentDefinitionVersionConfiguration
    : IEntityTypeConfiguration<AgentDefinitionVersion>
{
    public void Configure(EntityTypeBuilder<AgentDefinitionVersion> builder)
    {
        builder.ToTable("agent_definition_versions", table =>
        {
            table.HasCheckConstraint(
                "ck_agent_definition_versions_version_number",
                "version_number >= 1");
            table.HasCheckConstraint(
                "ck_agent_definition_versions_markdown_length",
                "char_length(markdown_content) BETWEEN 1 AND " +
                $"{AgentDefinitionVersion.MarkdownMaxLength}");
            table.HasCheckConstraint(
                "ck_agent_definition_versions_content_hash_length",
                "char_length(content_hash) = 64");
        });
        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey(version => version.Id);
        builder.Property(version => version.Id)
            .HasColumnName("id").ValueGeneratedNever();
        builder.Property(version => version.AgentDefinitionId)
            .HasColumnName("agent_definition_id").IsRequired();
        builder.Property(version => version.VersionNumber)
            .HasColumnName("version_number").IsRequired();
        builder.Property(version => version.MarkdownContent)
            .HasColumnName("markdown_content")
            .HasMaxLength(AgentDefinitionVersion.MarkdownMaxLength)
            .IsRequired();
        builder.Property(version => version.ContentHash)
            .HasColumnName("content_hash")
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(version => version.CreatedBy)
            .HasColumnName("created_by")
            .HasMaxLength(AgentDefinitionVersion.CreatedByMaxLength)
            .IsRequired();
        builder.Property(version => version.ChangeNote)
            .HasColumnName("change_note")
            .HasMaxLength(AgentDefinitionVersion.ChangeNoteMaxLength);
        builder.Property(version => version.CreatedAt)
            .HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.HasOne<AgentDefinition>()
            .WithMany()
            .HasForeignKey(version => version.AgentDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(
                version => new { version.AgentDefinitionId, version.VersionNumber })
            .IsUnique()
            .HasDatabaseName("ux_agent_definition_versions_definition_version");
    }
}

internal sealed class AgentTargetConverter()
    : ValueConverter<AgentTarget, string>(
        target => target.ToStorageValue(),
        value => AgentTargetExtensions.ParseAgentTarget(value));
