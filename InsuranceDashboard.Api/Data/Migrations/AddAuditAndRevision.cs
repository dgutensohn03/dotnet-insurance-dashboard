using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InsuranceDashboard.Api.Data.Migrations;

[DbContext(typeof(InsuranceDbContext))]
[Migration("20261203000100_AddAuditAndRevision")]
public sealed class AddAuditAndRevision : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.Sql("ALTER TABLE Customers ADD COLUMN Revision INTEGER NOT NULL DEFAULT 1;");
        migration.Sql("ALTER TABLE Policies ADD COLUMN Revision INTEGER NOT NULL DEFAULT 1;");
        migration.Sql("ALTER TABLE Claims ADD COLUMN Revision INTEGER NOT NULL DEFAULT 1;");
        migration.Sql("""
            CREATE TABLE AuditEvents (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                EntityType TEXT NOT NULL, EntityId INTEGER NOT NULL,
                Revision INTEGER NOT NULL, Action TEXT NOT NULL,
                ChangedFields TEXT NOT NULL, OccurredAt TEXT NOT NULL
            );
            """);
        migration.Sql("CREATE UNIQUE INDEX IX_AuditEvents_EntityType_EntityId_Revision ON AuditEvents(EntityType,EntityId,Revision);");
    }
    protected override void Down(MigrationBuilder migration)
    {
        migration.Sql("DROP TABLE AuditEvents;");
        migration.Sql("ALTER TABLE Claims DROP COLUMN Revision;");
        migration.Sql("ALTER TABLE Policies DROP COLUMN Revision;");
        migration.Sql("ALTER TABLE Customers DROP COLUMN Revision;");
    }
}
