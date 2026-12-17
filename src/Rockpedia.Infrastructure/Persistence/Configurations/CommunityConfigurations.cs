using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Community;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>
/// Community persistence (rating/collection/comments slice): local users,
/// Title ratings, private collection items and comments. Same physical
/// conventions as the catalog (P1-A): UUIDv7 keys, snake_case English
/// names, soft-delete with partial unique indexes, RESTRICT foreign
/// keys, xmin concurrency. User content never enters the catalog
/// editorial workflow.
/// </summary>
internal sealed class LocalUserConfiguration : IEntityTypeConfiguration<LocalUser>
{
    public void Configure(EntityTypeBuilder<LocalUser> builder)
    {
        AssociationConfiguration.Configure(builder, "users");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_users_issuer_subject_pair",
            "(issuer IS NULL) = (subject IS NULL)"));
        builder.Property(user => user.Issuer).HasColumnName("issuer");
        builder.Property(user => user.Subject).HasColumnName("subject");
        builder.Property(user => user.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(LocalUser.DisplayNameMaxLength)
            .IsRequired();
        builder.HasIndex(user => new { user.Issuer, user.Subject })
            .IsUnique()
            .HasFilter("NOT is_deleted AND issuer IS NOT NULL")
            .HasDatabaseName("ux_users_issuer_subject");
    }
}

internal sealed class TitleRatingConfiguration : IEntityTypeConfiguration<TitleRating>
{
    public void Configure(EntityTypeBuilder<TitleRating> builder)
    {
        AssociationConfiguration.Configure(builder, "title_ratings");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_title_ratings_score",
            "score >= 1 AND score <= 5 AND score = floor(score)"));
        builder.Property(rating => rating.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(rating => rating.TitleId).HasColumnName("title_id").IsRequired();
        builder.Property(rating => rating.Score)
            .HasColumnName("score")
            .HasColumnType("numeric(1,0)")
            .HasPrecision(1, 0)
            .IsRequired();
        builder.HasOne<LocalUser>()
            .WithMany()
            .HasForeignKey(rating => rating.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Domain.Catalog.Title>()
            .WithMany()
            .HasForeignKey(rating => rating.TitleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(rating => new { rating.UserId, rating.TitleId })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_title_ratings_user_title");
        builder.HasIndex(rating => rating.TitleId)
            .HasDatabaseName("ix_title_ratings_title_id");
    }
}

internal sealed class SongRatingConfiguration : IEntityTypeConfiguration<SongRating>
{
    public void Configure(EntityTypeBuilder<SongRating> builder)
    {
        AssociationConfiguration.Configure(builder, "song_ratings");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_song_ratings_score",
            "score >= 1 AND score <= 5 AND score = floor(score)"));
        builder.Property(rating => rating.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(rating => rating.SongId).HasColumnName("song_id").IsRequired();
        builder.Property(rating => rating.Score)
            .HasColumnName("score")
            .HasColumnType("numeric(1,0)")
            .HasPrecision(1, 0)
            .IsRequired();
        builder.HasOne<LocalUser>()
            .WithMany()
            .HasForeignKey(rating => rating.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Domain.Catalog.Song>()
            .WithMany()
            .HasForeignKey(rating => rating.SongId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(rating => new { rating.UserId, rating.SongId })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_song_ratings_user_song");
        builder.HasIndex(rating => rating.SongId)
            .HasDatabaseName("ix_song_ratings_song_id");
    }
}

internal sealed class CollectionItemConfiguration
    : IEntityTypeConfiguration<CollectionItem>
{
    public void Configure(EntityTypeBuilder<CollectionItem> builder)
    {
        AssociationConfiguration.Configure(builder, "collection_items");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_collection_items_status", "status IN ('owned', 'wishlist')"));
        builder.Property(item => item.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(item => item.TitleId).HasColumnName("title_id").IsRequired();
        builder.Property(item => item.Status)
            .HasColumnName("status")
            .HasConversion(new CollectionItemStatusConverter())
            .IsRequired();
        builder.Property(item => item.PersonalNote)
            .HasColumnName("personal_note")
            .HasMaxLength(CollectionItem.PersonalNoteMaxLength);
        builder.Property(item => item.AddedAt)
            .HasColumnName("added_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.HasOne<LocalUser>()
            .WithMany()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Domain.Catalog.Title>()
            .WithMany()
            .HasForeignKey(item => item.TitleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.UserId, item.TitleId })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_collection_items_user_title");
        builder.HasIndex(item => item.TitleId)
            .HasDatabaseName("ix_collection_items_title_id");
    }
}

internal sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        AssociationConfiguration.Configure(builder, "comments");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_comments_exactly_one_target",
                "(CASE WHEN title_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN artist_id IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN song_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
            table.HasCheckConstraint(
                "ck_comments_moderation_state",
                "moderation_state IN ('visible', 'hidden', 'removed')");
            table.HasCheckConstraint(
                "ck_comments_body_length",
                "char_length(body) BETWEEN 1 AND 2000");
        });
        builder.Property(comment => comment.AuthorUserId)
            .HasColumnName("author_user_id").IsRequired();
        builder.Property(comment => comment.TitleId).HasColumnName("title_id");
        builder.Property(comment => comment.ArtistId).HasColumnName("artist_id");
        builder.Property(comment => comment.SongId).HasColumnName("song_id");
        builder.Property(comment => comment.Body)
            .HasColumnName("body")
            .HasMaxLength(Comment.BodyMaxLength)
            .IsRequired();
        builder.Property(comment => comment.ModerationState)
            .HasColumnName("moderation_state")
            .HasConversion(new CommentModerationStateConverter())
            .IsRequired();
        builder.Property(comment => comment.EditedAt)
            .HasColumnName("edited_at_utc")
            .HasColumnType("timestamp with time zone");
        builder.Ignore(comment => comment.TargetType);
        builder.Ignore(comment => comment.TargetId);
        builder.HasOne<LocalUser>()
            .WithMany()
            .HasForeignKey(comment => comment.AuthorUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Domain.Catalog.Title>()
            .WithMany()
            .HasForeignKey(comment => comment.TitleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Domain.Catalog.Artist>()
            .WithMany()
            .HasForeignKey(comment => comment.ArtistId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Domain.Catalog.Song>()
            .WithMany()
            .HasForeignKey(comment => comment.SongId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(comment => comment.AuthorUserId)
            .HasDatabaseName("ix_comments_author_user_id");
        builder.HasIndex(comment => comment.TitleId)
            .HasDatabaseName("ix_comments_title_id");
        builder.HasIndex(comment => comment.ArtistId)
            .HasDatabaseName("ix_comments_artist_id");
        builder.HasIndex(comment => comment.SongId)
            .HasDatabaseName("ix_comments_song_id");
    }
}
