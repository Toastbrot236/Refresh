using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Refresh.Database.Migrations;

/// <inheritdoc />
[DbContext(typeof(GameDatabaseContext))]
[Migration("20261225135432_TrackTokenAuthenticationMethod")]
public partial class _20261225135432_TrackTokenAuthenticationMethod : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "TokenAuthenticationMethod",
            table: "Tokens",
            type: "integer",
            nullable: false,
            defaultValue: 0);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TokenAuthenticationMethod",
            table: "Tokens");
    }
}
