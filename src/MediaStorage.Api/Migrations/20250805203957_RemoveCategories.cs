#nullable disable

namespace MediaStorage.Server.Api.Migrations;

using System;
using Microsoft.EntityFrameworkCore.Migrations;

/// <inheritdoc />
public partial class RemoveCategories : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_MediaFiles_Categories_CategoryId",
            table: "MediaFiles");

        migrationBuilder.DropForeignKey(
            name: "FK_Uploads_Categories_CategoryId",
            table: "Uploads");

        migrationBuilder.DropTable(
            name: "Categories");

        migrationBuilder.DropIndex(
            name: "IX_Uploads_CategoryId",
            table: "Uploads");

        migrationBuilder.DropIndex(
            name: "IX_MediaFiles_CategoryId",
            table: "MediaFiles");

        migrationBuilder.DropColumn(
            name: "CategoryId",
            table: "Uploads");

        migrationBuilder.DropColumn(
            name: "CategoryId",
            table: "MediaFiles");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CategoryId",
            table: "Uploads",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "CategoryId",
            table: "MediaFiles",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Created = table.Column<DateTime>(type: "TEXT", nullable: false),
                Type = table.Column<byte>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Categories", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Uploads_CategoryId",
            table: "Uploads",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_MediaFiles_CategoryId",
            table: "MediaFiles",
            column: "CategoryId");

        migrationBuilder.AddForeignKey(
            name: "FK_MediaFiles_Categories_CategoryId",
            table: "MediaFiles",
            column: "CategoryId",
            principalTable: "Categories",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Uploads_Categories_CategoryId",
            table: "Uploads",
            column: "CategoryId",
            principalTable: "Categories",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}
