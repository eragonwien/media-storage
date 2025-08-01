#nullable disable

namespace MediaStorage.Server.Api.Migrations
{
    using Microsoft.EntityFrameworkCore.Migrations;

    /// <inheritdoc />
    public partial class RenameProperties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "OccuppiedSpace",
                table: "StorageStatuses",
                newName: "TotalSize");

            migrationBuilder.RenameColumn(
                name: "AvailableSpace",
                table: "StorageStatuses",
                newName: "AvailableFreeSpace");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TotalSize",
                table: "StorageStatuses",
                newName: "OccuppiedSpace");

            migrationBuilder.RenameColumn(
                name: "AvailableFreeSpace",
                table: "StorageStatuses",
                newName: "AvailableSpace");
        }
    }
}
