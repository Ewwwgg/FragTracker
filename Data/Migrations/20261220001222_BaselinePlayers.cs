using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FragTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class BaselinePlayers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'dbo.Players', N'U') IS NULL
                BEGIN
                    CREATE TABLE [dbo].[Players] (
                        [Id] int NOT NULL IDENTITY(1,1) CONSTRAINT [PK_Players] PRIMARY KEY,
                        [Nickname] nvarchar(50) NOT NULL,
                        [Team] nvarchar(max) NOT NULL,
                        [Game] nvarchar(max) NOT NULL,
                        [Rating] int NOT NULL
                    );
                END
                ELSE IF (SELECT COUNT(*) FROM sys.columns AS c
                    WHERE c.object_id = OBJECT_ID(N'dbo.Players') AND c.is_nullable = 0
                    AND ((c.name = N'Id' AND TYPE_NAME(c.user_type_id) = N'int' AND c.is_identity = 1)
                    OR (c.name = N'Nickname' AND TYPE_NAME(c.user_type_id) = N'nvarchar' AND c.max_length = 100)
                    OR (c.name IN (N'Team', N'Game') AND TYPE_NAME(c.user_type_id) = N'nvarchar' AND c.max_length = -1)
                    OR (c.name = N'Rating' AND TYPE_NAME(c.user_type_id) = N'int'))) <> 5
                BEGIN
                    THROW 50001, N'Existing Players schema is incompatible. Check it manually; data was not modified.', 1;
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Baseline rollback requires manual approval; Players may contain pre-existing data.");
        }
    }
}
