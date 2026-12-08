
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityService.Api.Migrations
{
    public partial class InitialSchemaBaseline : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Roles
                    (
                        RoleId int IDENTITY(1,1) NOT NULL,
                        RoleName nvarchar(50) NOT NULL,
                        CONSTRAINT PK_Roles PRIMARY KEY (RoleId)
                    );

                    CREATE UNIQUE INDEX IX_Roles_RoleName
                    ON dbo.Roles(RoleName);
                END;

                IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Users
                    (
                        UserId int IDENTITY(1,1) NOT NULL,
                        FullName nvarchar(100) NOT NULL,
                        Email nvarchar(150) NOT NULL,
                        PasswordHash nvarchar(255) NOT NULL,
                        RoleId int NOT NULL,
                        IsActive bit NOT NULL
                            CONSTRAINT DF_Users_IsActive DEFAULT (1),
                        CreatedAt datetime2 NOT NULL
                            CONSTRAINT DF_Users_CreatedAt
                            DEFAULT (SYSUTCDATETIME()),
                        CONSTRAINT PK_Users PRIMARY KEY (UserId),
                        CONSTRAINT FK_Users_Roles_RoleId
                            FOREIGN KEY (RoleId)
                            REFERENCES dbo.Roles(RoleId)
                    );

                    CREATE UNIQUE INDEX IX_Users_Email
                    ON dbo.Users(Email);

                    CREATE INDEX IX_Users_RoleId
                    ON dbo.Users(RoleId);
                END;

                SET IDENTITY_INSERT dbo.Roles ON;

                IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleId = 1)
                    INSERT INTO dbo.Roles (RoleId, RoleName)
                    VALUES (1, 'Admin');

                IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleId = 2)
                    INSERT INTO dbo.Roles (RoleId, RoleName)
                    VALUES (2, 'Customer');

                SET IDENTITY_INSERT dbo.Roles OFF;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Preserve existing database data.
        }
    }
}