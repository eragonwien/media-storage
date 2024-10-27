#nullable disable

namespace PictureStorageSync.MobileApp.Data.Migrations;
using Microsoft.EntityFrameworkCore.Migrations;

/// <inheritdoc />
public partial class ChangeUploadSizeToDouble : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<double>(
            name: "Size",
            table: "Uploads",
            type: "REAL",
            nullable: false,
            oldClrType: typeof(long),
            oldType: "INTEGER");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<long>(
            name: "Size",
            table: "Uploads",
            type: "INTEGER",
            nullable: false,
            oldClrType: typeof(double),
            oldType: "REAL");
    }
}
