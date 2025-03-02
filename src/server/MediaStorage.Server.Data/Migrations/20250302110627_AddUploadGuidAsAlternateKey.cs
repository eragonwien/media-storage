using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaStorage.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUploadGuidAsAlternateKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "Guid",
                table: "Uploads",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Uploads_Guid",
                table: "Uploads",
                column: "Guid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropUniqueConstraint(
                name: "AK_Uploads_Guid",
                table: "Uploads");

            migrationBuilder.DropColumn(
                name: "Guid",
                table: "Uploads");
        }
    }
}
