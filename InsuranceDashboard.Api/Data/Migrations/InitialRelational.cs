using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InsuranceDashboard.Api.Data.Migrations;

[DbContext(typeof(InsuranceDbContext))]
[Migration("20261202000100_InitialRelational")]
public sealed class InitialRelational : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.Sql("""
            CREATE TABLE Customers (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL, Email TEXT NOT NULL, State TEXT NOT NULL,
                IsArchived INTEGER NOT NULL, ArchivedAt TEXT NULL, LastUpdatedAt TEXT NOT NULL
            );
            """);
        migration.Sql("""
            CREATE TABLE Policies (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, PolicyNumber TEXT NOT NULL,
                CustomerId INTEGER NOT NULL REFERENCES Customers(Id) ON DELETE RESTRICT,
                Type TEXT NOT NULL, PremiumCents INTEGER NOT NULL CHECK (PremiumCents >= 0),
                Active INTEGER NOT NULL, EffectiveDate TEXT NOT NULL
            );
            """);
        migration.Sql("""
            CREATE TABLE Claims (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ClaimNumber TEXT NOT NULL,
                PolicyId INTEGER NOT NULL REFERENCES Policies(Id) ON DELETE RESTRICT,
                Status TEXT NOT NULL, AmountCents INTEGER NOT NULL CHECK (AmountCents >= 0 AND AmountCents <= 100000000),
                LossDate TEXT NOT NULL, IsArchived INTEGER NOT NULL,
                ArchivedAt TEXT NULL, LastUpdatedAt TEXT NOT NULL
            );
            """);
        migration.Sql("CREATE UNIQUE INDEX IX_Policies_PolicyNumber ON Policies(PolicyNumber);");
        migration.Sql("CREATE INDEX IX_Policies_CustomerId ON Policies(CustomerId);");
        migration.Sql("CREATE UNIQUE INDEX IX_Claims_ClaimNumber ON Claims(ClaimNumber);");
        migration.Sql("CREATE INDEX IX_Claims_PolicyId ON Claims(PolicyId);");
        migration.Sql("""
            INSERT INTO Customers(Id,Name,Email,State,IsArchived,LastUpdatedAt) VALUES
            (1,'Avery Johnson','avery@example.invalid','CO',0,'2026-12-02 00:00:00+00:00'),
            (2,'Morgan Lee','morgan@example.invalid','TX',0,'2026-12-02 00:00:00+00:00'),
            (3,'Jordan Smith','jordan@example.invalid','AZ',0,'2026-12-02 00:00:00+00:00'),
            (4,'Casey Brown','casey@example.invalid','CO',0,'2026-12-02 00:00:00+00:00'),
            (5,'Riley Garcia','riley@example.invalid','NM',0,'2026-12-02 00:00:00+00:00'),
            (6,'Taylor Wilson','taylor@example.invalid','CO',0,'2026-12-02 00:00:00+00:00');
            """);
        migration.Sql("""
            INSERT INTO Policies(Id,PolicyNumber,CustomerId,Type,PremiumCents,Active,EffectiveDate) VALUES
            (1,'AUTO-1001',1,'Auto',12500,1,'2026-01-15'),
            (2,'HOME-2002',2,'Home',24000,0,'2025-11-01'),
            (3,'AUTO-3003',3,'Auto',17500,1,'2026-04-10'),
            (4,'HOME-4004',4,'Home',31000,1,'2026-03-05'),
            (5,'AUTO-5005',5,'Auto',19800,1,'2026-06-12'),
            (6,'RENTERS-6006',6,'Renters',4200,1,'2026-07-01');
            """);
        migration.Sql("""
            INSERT INTO Claims(Id,ClaimNumber,PolicyId,Status,AmountCents,LossDate,IsArchived,LastUpdatedAt) VALUES
            (1,'CLM-9001',1,'Open',420000,'2026-08-12',0,'2026-12-02 00:00:00+00:00'),
            (2,'CLM-9002',4,'Investigating',1275000,'2026-08-28',0,'2026-12-02 00:00:00+00:00'),
            (3,'CLM-9003',3,'Closed',180000,'2026-07-14',0,'2026-12-02 00:00:00+00:00'),
            (4,'CLM-9004',5,'Open',735000,'2026-09-02',0,'2026-12-02 00:00:00+00:00');
            """);
    }

    protected override void Down(MigrationBuilder migration)
    {
        migration.DropTable("Claims"); migration.DropTable("Policies"); migration.DropTable("Customers");
    }
}
