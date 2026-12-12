using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

internal sealed class TitleSongConfiguration : IEntityTypeConfiguration<TitleSong>
{
    public void Configure(EntityTypeBuilder<TitleSong> builder)
    {
        builder.ToTable("title_songs", table =>
            table.HasCheckConstraint(
                "ck_title_songs_default_position",
                "default_position > 0"));

        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey(titleSong => titleSong.Id);
        builder.Property(titleSong => titleSong.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(titleSong => titleSong.TitleId).HasColumnName("title_id").IsRequired();
        builder.Property(titleSong => titleSong.SongId).HasColumnName("song_id").IsRequired();
        builder.Property(titleSong => titleSong.DefaultPosition)
            .HasColumnName("default_position")
            .IsRequired();
        builder.Property(titleSong => titleSong.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false)
            .IsRequired();
        builder.Property(titleSong => titleSong.CreatedAt)
            .HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(titleSong => titleSong.UpdatedAt)
            .HasColumnName("updated_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne<Title>()
            .WithMany()
            .HasForeignKey(titleSong => titleSong.TitleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Song>()
            .WithMany()
            .HasForeignKey(titleSong => titleSong.SongId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(titleSong => titleSong.SongId)
            .HasDatabaseName("ix_title_songs_song_id");

        // Q4/Q3: one row per (Title, Song) and one Song per default
        // position within a Title, among live rows.
        builder.HasIndex(titleSong => new { titleSong.TitleId, titleSong.SongId })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_title_songs_title_song");
        builder.HasIndex(titleSong => new { titleSong.TitleId, titleSong.DefaultPosition })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_title_songs_title_default_position");
    }
}
