using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GiaPhaWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDashboardAndSettlement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SettlementConfirmed",
                table: "Persons",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SettlementDistrict",
                table: "Persons",
                type: "TEXT",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SettlementFormerName",
                table: "Persons",
                type: "TEXT",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "SettlementLatitude",
                table: "Persons",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "SettlementLongitude",
                table: "Persons",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SettlementProvince",
                table: "Persons",
                type: "TEXT",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SettlementRegion",
                table: "Persons",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SettlementWard",
                table: "Persons",
                type: "TEXT",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DashboardBlocks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Kind = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    Enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    ChartType = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DashboardBlocks", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "DashboardBlocks",
                columns: new[] { "Id", "ChartType", "Enabled", "Kind", "SortOrder", "Title" },
                values: new object[,]
                {
                    { 1, "Bar", true, "Summary", 10, "Dòng họ qua những con số" },
                    { 2, "Bar", true, "Regions", 20, "Những miền đất gắn bó" },
                    { 3, "Bar", true, "Provinces", 30, "Phân bố theo tỉnh / thành" },
                    { 4, "Bar", true, "Map", 40, "Dấu chân con cháu" },
                    { 5, "Bar", true, "Anniversaries", 50, "Ngày giỗ sắp tới" },
                    { 6, "Bar", true, "Media", 60, "Tư liệu mới" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DashboardBlocks");

            migrationBuilder.DropColumn(
                name: "SettlementConfirmed",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "SettlementDistrict",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "SettlementFormerName",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "SettlementLatitude",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "SettlementLongitude",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "SettlementProvince",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "SettlementRegion",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "SettlementWard",
                table: "Persons");
        }
    }
}
