using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261225120000_DashboardChangeOutbox")]
public sealed class DashboardChangeOutbox : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE dashboard_change_outbox (
                id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                transaction_id bigint NOT NULL UNIQUE,
                source_table text NOT NULL,
                operation text NOT NULL,
                occurred_at_utc timestamptz NOT NULL DEFAULT now()
            );
            CREATE INDEX ix_dashboard_change_outbox_occurred_at
                ON dashboard_change_outbox (occurred_at_utc);

            CREATE FUNCTION record_dashboard_change() RETURNS trigger
            LANGUAGE plpgsql AS $$
            DECLARE event_id bigint;
            BEGIN
                INSERT INTO dashboard_change_outbox (transaction_id, source_table, operation)
                VALUES (txid_current(), TG_TABLE_NAME, TG_OP)
                ON CONFLICT (transaction_id) DO NOTHING
                RETURNING id INTO event_id;
                IF event_id IS NOT NULL THEN
                    PERFORM pg_notify('rockpedia_dashboard_changes', event_id::text);
                END IF;
                RETURN NULL;
            END;
            $$;
            CREATE TRIGGER dashboard_change_artists
                AFTER INSERT OR UPDATE OR DELETE ON artists
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_persons
                AFTER INSERT OR UPDATE OR DELETE ON persons
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_titles
                AFTER INSERT OR UPDATE OR DELETE ON titles
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_title_types
                AFTER INSERT OR UPDATE OR DELETE ON title_types
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_songs
                AFTER INSERT OR UPDATE OR DELETE ON songs
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_releases
                AFTER INSERT OR UPDATE OR DELETE ON releases
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_recordings
                AFTER INSERT OR UPDATE OR DELETE ON recordings
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_title_ratings
                AFTER INSERT OR UPDATE OR DELETE ON title_ratings
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_song_ratings
                AFTER INSERT OR UPDATE OR DELETE ON song_ratings
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_collection_items
                AFTER INSERT OR UPDATE OR DELETE ON collection_items
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_comments
                AFTER INSERT OR UPDATE OR DELETE ON comments
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_title_songs
                AFTER INSERT OR UPDATE OR DELETE ON title_songs
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_title_genres
                AFTER INSERT OR UPDATE OR DELETE ON title_genres
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_song_genres
                AFTER INSERT OR UPDATE OR DELETE ON song_genres
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_genres
                AFTER INSERT OR UPDATE OR DELETE ON genres
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_users
                AFTER INSERT OR UPDATE OR DELETE ON users
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            CREATE TRIGGER dashboard_change_ranking_threshold_tiers
                AFTER INSERT OR UPDATE OR DELETE ON ranking_threshold_tiers
                FOR EACH STATEMENT EXECUTE FUNCTION record_dashboard_change();
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TRIGGER IF EXISTS dashboard_change_artists ON artists;
            DROP TRIGGER IF EXISTS dashboard_change_persons ON persons;
            DROP TRIGGER IF EXISTS dashboard_change_titles ON titles;
            DROP TRIGGER IF EXISTS dashboard_change_title_types ON title_types;
            DROP TRIGGER IF EXISTS dashboard_change_songs ON songs;
            DROP TRIGGER IF EXISTS dashboard_change_releases ON releases;
            DROP TRIGGER IF EXISTS dashboard_change_recordings ON recordings;
            DROP TRIGGER IF EXISTS dashboard_change_title_ratings ON title_ratings;
            DROP TRIGGER IF EXISTS dashboard_change_song_ratings ON song_ratings;
            DROP TRIGGER IF EXISTS dashboard_change_collection_items ON collection_items;
            DROP TRIGGER IF EXISTS dashboard_change_comments ON comments;
            DROP TRIGGER IF EXISTS dashboard_change_title_songs ON title_songs;
            DROP TRIGGER IF EXISTS dashboard_change_title_genres ON title_genres;
            DROP TRIGGER IF EXISTS dashboard_change_song_genres ON song_genres;
            DROP TRIGGER IF EXISTS dashboard_change_genres ON genres;
            DROP TRIGGER IF EXISTS dashboard_change_users ON users;
            DROP TRIGGER IF EXISTS dashboard_change_ranking_threshold_tiers ON ranking_threshold_tiers;
            DROP FUNCTION IF EXISTS record_dashboard_change();
            DROP TABLE IF EXISTS dashboard_change_outbox;
            """);
    }
}
