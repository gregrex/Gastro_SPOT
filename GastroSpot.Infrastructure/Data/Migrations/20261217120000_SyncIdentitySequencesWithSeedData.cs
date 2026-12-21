using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GastroSpot.Infrastructure.Data.Migrations
{
    /// <summary>
    /// NADZOR30 / Q-NADZOR30-20261217-IDENTITY-SEQ (wariant B, decyzja 2026-12-17):
    /// dane seed wstawiane z jawnymi Id (InitialCreate/AddOrderSeed dla Orders i OrderItems,
    /// seed encji dla Restaurants/MenuItems) nie przesuwają sekwencji tożsamości PostgreSQL,
    /// więc na świeżej bazie pierwsze zamówienie runtime dostaje Id kolizyjne z seedem
    /// (23505 „duplicate key value violates unique constraint PK_Orders”).
    /// Migracja synchronizuje KAŻDĄ sekwencję tożsamościową w schemacie public z max(Id)
    /// (Orders, OrderItems, MenuItems, Restaurants, DocumentAcceptanceRecords,
    /// PrivacyRequestEvents oraz sekwencje Id tabel AspNet); dla pustych tabel
    /// cofa sekwencję do 1 z is_called=false. Tylko Npgsql — SQLite nie ma sekwencji,
    /// a InitializeDatabaseAsync migruje SQLite wyłącznie do 20260824133000.
    /// </summary>
    public partial class SyncIdentitySequencesWithSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $mig$
                DECLARE
                    seq REGCLASS;
                    tbl NAME;
                    col NAME;
                    max_id BIGINT;
                    row_count BIGINT;
                BEGIN
                    FOR seq, tbl, col IN
                        SELECT s.oid::REGCLASS, t.relname, a.attname
                        FROM pg_class s
                        JOIN pg_depend d ON d.objid = s.oid AND d.deptype IN ('a', 'i')
                        JOIN pg_class t ON t.oid = d.refobjid
                        JOIN pg_namespace n ON n.oid = t.relnamespace AND n.nspname = 'public'
                        JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = d.refobjsubid
                        WHERE s.relkind = 'S'
                    LOOP
                        EXECUTE format('SELECT COUNT(*) FROM %I', tbl) INTO row_count;
                        IF row_count > 0 THEN
                            EXECUTE format('SELECT COALESCE(MAX(%I), 0) FROM %I', col, tbl) INTO max_id;
                            PERFORM setval(seq, GREATEST(max_id, 1));
                        ELSE
                            PERFORM setval(seq, 1, false);
                        END IF;
                    END LOOP;
                END
                $mig$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Świadomy no-op: cofanie sekwencji poniżej max(Id) przywróciłoby
            // kolizje przy kolejnych zapisach, więc Down nic nie odwraca.
        }
    }
}
