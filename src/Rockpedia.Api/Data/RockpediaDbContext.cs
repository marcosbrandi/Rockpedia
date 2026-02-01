using Microsoft.EntityFrameworkCore;
using Rockpedia.Shared.Models.Entities;

namespace Rockpedia.Api.Data;

public class RockpediaDbContext : DbContext
{
    public RockpediaDbContext(DbContextOptions<RockpediaDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Artist> Artists { get; set; }
    public DbSet<Song> Songs { get; set; }
    public DbSet<Title> Titles { get; set; }
    public DbSet<TitleSong> TitleSongs { get; set; }
    public DbSet<Release> Releases { get; set; }
    public DbSet<Track> Tracks { get; set; }
    public DbSet<Rating> Ratings { get; set; }
    public DbSet<UserCollection> UserCollections { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("app_users");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(255);
            entity.Property(e => e.DisplayName).HasColumnName("display_name").HasMaxLength(255);
            entity.Property(e => e.Role).HasColumnName("role");
            entity.Property(e => e.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            
            entity.HasIndex(e => e.Email).IsUnique();
        });

        // Artist configuration
        modelBuilder.Entity<Artist>(entity =>
        {
            entity.ToTable("artists");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(500).IsRequired();
            entity.Property(e => e.Country).HasColumnName("country").HasMaxLength(100);
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        });

        // Song configuration
        modelBuilder.Entity<Song>(entity =>
        {
            entity.ToTable("songs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(500).IsRequired();
            entity.Property(e => e.DurationSeconds).HasColumnName("duration_seconds");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        });

        // Title configuration
        modelBuilder.Entity<Title>(entity =>
        {
            entity.ToTable("titles");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.ArtistId).HasColumnName("artist_id").IsRequired();
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(500).IsRequired();
            entity.Property(e => e.Year).HasColumnName("year");
            entity.Property(e => e.Month).HasColumnName("month");
            entity.Property(e => e.Day).HasColumnName("day");
            entity.Property(e => e.Genres).HasColumnName("genres").HasColumnType("integer[]");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

            entity.HasOne(e => e.Artist)
                .WithMany(a => a.Titles)
                .HasForeignKey(e => e.ArtistId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // TitleSong configuration
        modelBuilder.Entity<TitleSong>(entity =>
        {
            entity.ToTable("title_songs");
            entity.HasKey(e => new { e.TitleId, e.SongId });
            entity.Property(e => e.TitleId).HasColumnName("title_id");
            entity.Property(e => e.SongId).HasColumnName("song_id");
            entity.Property(e => e.TrackNumber).HasColumnName("track_number").IsRequired();
            entity.Property(e => e.Notes).HasColumnName("notes");

            entity.HasOne(e => e.Title)
                .WithMany(t => t.TitleSongs)
                .HasForeignKey(e => e.TitleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Song)
                .WithMany(s => s.TitleSongs)
                .HasForeignKey(e => e.SongId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Release configuration
        modelBuilder.Entity<Release>(entity =>
        {
            entity.ToTable("releases");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.TitleId).HasColumnName("title_id").IsRequired();
            entity.Property(e => e.ReleaseType).HasColumnName("release_type");
            entity.Property(e => e.Year).HasColumnName("year");
            entity.Property(e => e.Month).HasColumnName("month");
            entity.Property(e => e.Day).HasColumnName("day");
            entity.Property(e => e.Format).HasColumnName("format");
            entity.Property(e => e.CoverPath).HasColumnName("cover_path").HasMaxLength(500);
            entity.Property(e => e.ThumbnailPath).HasColumnName("thumbnail_path").HasMaxLength(500);
            entity.Property(e => e.Notes).HasColumnName("notes");
            entity.Property(e => e.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);
            entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

            entity.HasOne(e => e.Title)
                .WithMany(t => t.Releases)
                .HasForeignKey(e => e.TitleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Track configuration
        modelBuilder.Entity<Track>(entity =>
        {
            entity.ToTable("tracks");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.ReleaseId).HasColumnName("release_id").IsRequired();
            entity.Property(e => e.SongId).HasColumnName("song_id").IsRequired();
            entity.Property(e => e.TrackNumber).HasColumnName("track_number");
            entity.Property(e => e.Notes).HasColumnName("notes");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

            entity.HasOne(e => e.Release)
                .WithMany(r => r.Tracks)
                .HasForeignKey(e => e.ReleaseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Song)
                .WithMany(s => s.Tracks)
                .HasForeignKey(e => e.SongId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Rating configuration
        modelBuilder.Entity<Rating>(entity =>
        {
            entity.ToTable("ratings");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.ReleaseId).HasColumnName("release_id").IsRequired();
            entity.Property(e => e.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(e => e.Score).HasColumnName("score").IsRequired();
            entity.Property(e => e.Review).HasColumnName("review");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

            entity.HasOne(e => e.Release)
                .WithMany(r => r.Ratings)
                .HasForeignKey(e => e.ReleaseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.User)
                .WithMany(u => u.Ratings)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.ReleaseId, e.UserId }).IsUnique();
        });

        // UserCollection configuration
        modelBuilder.Entity<UserCollection>(entity =>
        {
            entity.ToTable("user_collections");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(e => e.ReleaseId).HasColumnName("release_id").IsRequired();
            entity.Property(e => e.Format).HasColumnName("format");
            entity.Property(e => e.Condition).HasColumnName("condition").HasMaxLength(100);
            entity.Property(e => e.Notes).HasColumnName("notes");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

            entity.HasOne(e => e.User)
                .WithMany(u => u.UserCollections)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Release)
                .WithMany(r => r.UserCollections)
                .HasForeignKey(e => e.ReleaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
