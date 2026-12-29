using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Refresh.Database.Models.Activity;

#nullable disable

namespace Refresh.Database.Migrations;

/// <inheritdoc />
[DbContext(typeof(GameDatabaseContext))]
[Migration("20261229171342_OptimizeEventQueries")]
public partial class _20261229171342_OptimizeEventQueries : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "ObjectLevelId",
            table: "Events",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ObjectPhotoId",
            table: "Events",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ObjectUserId",
            table: "Events",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ObjectScoreId",
            table: "Events",
            type: "text",
            nullable: true);

        // Now migrate our data from the old columns to the new ones using StoredDataType
        migrationBuilder.Sql
            ($"UPDATE \"Events\" SET \"ObjectLevelId\" = \"StoredSequentialId\" WHERE \"StoredDataType\" = {(int)EventDataType.Level}");

        migrationBuilder.Sql
            ($"UPDATE \"Events\" SET \"ObjectPhotoId\" = \"StoredSequentialId\" WHERE \"StoredDataType\" = {(int)EventDataType.Photo}");

        migrationBuilder.Sql
            ($"UPDATE \"Events\" SET \"ObjectUserId\" = \"StoredObjectId\" WHERE \"StoredDataType\" = {(int)EventDataType.User}");

        migrationBuilder.Sql
            ($"UPDATE \"Events\" SET \"ObjectScoreId\" = \"StoredObjectId\" WHERE \"StoredDataType\" = {(int)EventDataType.Score}");

        // Get rid of events whose object ID points to a nonexistent entity
        migrationBuilder.Sql
            ("""
                DELETE FROM "Events"
                WHERE "ObjectLevelId" IS NOT NULL
                    AND "ObjectLevelId" NOT IN (
                        SELECT "LevelId"
                        FROM "GameLevels"
                    )
            """);

        migrationBuilder.Sql
            ("""
                DELETE FROM "Events"
                WHERE "ObjectPhotoId" IS NOT NULL
                    AND "ObjectPhotoId" NOT IN (
                        SELECT "PhotoId"
                        FROM "GamePhotos"
                    )
            """);
        
        migrationBuilder.Sql
            ("""
                DELETE FROM "Events"
                WHERE "ObjectUserId" IS NOT NULL
                    AND "ObjectUserId" NOT IN (
                        SELECT "UserId"
                        FROM "GameUsers"
                    )
            """);

        migrationBuilder.Sql
            ("""
                DELETE FROM "Events"
                WHERE "ObjectScoreId" IS NOT NULL
                    AND "ObjectScoreId" NOT IN (
                        SELECT "ScoreId"
                        FROM "GameScores"
                    )
            """);

        migrationBuilder.DropColumn(
            name: "StoredDataType",
            table: "Events");

        migrationBuilder.DropColumn(
            name: "StoredSequentialId",
            table: "Events");

        migrationBuilder.DropColumn(
            name: "StoredObjectId",
            table: "Events");

        migrationBuilder.CreateIndex(
            name: "IX_Events_ObjectLevelId",
            table: "Events",
            column: "ObjectLevelId");

        migrationBuilder.CreateIndex(
            name: "IX_Events_ObjectPhotoId",
            table: "Events",
            column: "ObjectPhotoId");

        migrationBuilder.CreateIndex(
            name: "IX_Events_ObjectScoreId",
            table: "Events",
            column: "ObjectScoreId");

        migrationBuilder.CreateIndex(
            name: "IX_Events_ObjectUserId",
            table: "Events",
            column: "ObjectUserId");

        migrationBuilder.AddForeignKey(
            name: "FK_Events_GameLevels_ObjectLevelId",
            table: "Events",
            column: "ObjectLevelId",
            principalTable: "GameLevels",
            principalColumn: "LevelId");

        migrationBuilder.AddForeignKey(
            name: "FK_Events_GamePhotos_ObjectPhotoId",
            table: "Events",
            column: "ObjectPhotoId",
            principalTable: "GamePhotos",
            principalColumn: "PhotoId");

        migrationBuilder.AddForeignKey(
            name: "FK_Events_GameScores_ObjectScoreId",
            table: "Events",
            column: "ObjectScoreId",
            principalTable: "GameScores",
            principalColumn: "ScoreId");

        migrationBuilder.AddForeignKey(
            name: "FK_Events_GameUsers_ObjectUserId",
            table: "Events",
            column: "ObjectUserId",
            principalTable: "GameUsers",
            principalColumn: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Events_GameLevels_ObjectLevelId",
            table: "Events");

        migrationBuilder.DropForeignKey(
            name: "FK_Events_GamePhotos_ObjectPhotoId",
            table: "Events");

        migrationBuilder.DropForeignKey(
            name: "FK_Events_GameScores_ObjectScoreId",
            table: "Events");

        migrationBuilder.DropForeignKey(
            name: "FK_Events_GameUsers_ObjectUserId",
            table: "Events");

        migrationBuilder.DropIndex(
            name: "IX_Events_ObjectLevelId",
            table: "Events");

        migrationBuilder.DropIndex(
            name: "IX_Events_ObjectPhotoId",
            table: "Events");

        migrationBuilder.DropIndex(
            name: "IX_Events_ObjectScoreId",
            table: "Events");

        migrationBuilder.DropIndex(
            name: "IX_Events_ObjectUserId",
            table: "Events");

        migrationBuilder.DropColumn(
            name: "ObjectLevelId",
            table: "Events");

        migrationBuilder.DropColumn(
            name: "ObjectScoreId",
            table: "Events");

        migrationBuilder.RenameColumn(
            name: "ObjectUserId",
            table: "Events",
            newName: "StoredObjectId");

        migrationBuilder.RenameColumn(
            name: "ObjectPhotoId",
            table: "Events",
            newName: "StoredSequentialId");

        migrationBuilder.AddColumn<int>(
            name: "StoredDataType",
            table: "Events",
            type: "integer",
            nullable: false,
            defaultValue: 0);
    }
}
