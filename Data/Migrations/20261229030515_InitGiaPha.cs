using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GiaPhaWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitGiaPha : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClanInfo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ClanName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    AncestorName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    HomeAddress = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    PhaKy = table.Column<string>(type: "TEXT", nullable: true),
                    TocUoc = table.Column<string>(type: "TEXT", nullable: true),
                    LichSu = table.Column<string>(type: "TEXT", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClanInfo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Persons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FullName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    OtherName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    Gender = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Generation = table.Column<int>(type: "INTEGER", nullable: false),
                    BirthDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    DeathDateSolar = table.Column<DateTime>(type: "TEXT", nullable: true),
                    DeathDateLunarDay = table.Column<int>(type: "INTEGER", nullable: true),
                    DeathDateLunarMonth = table.Column<int>(type: "INTEGER", nullable: true),
                    IsLeapMonth = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsAlive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Address = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    BurialPlace = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    Biography = table.Column<string>(type: "TEXT", nullable: true),
                    AvatarUrl = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    PrivacyLevel = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    PrivateNotes = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Persons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Marriages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    HusbandId = table.Column<int>(type: "INTEGER", nullable: false),
                    WifeId = table.Column<int>(type: "INTEGER", nullable: false),
                    MarriageOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    MarriageDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Note = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Marriages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Marriages_Persons_HusbandId",
                        column: x => x.HusbandId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Marriages_Persons_WifeId",
                        column: x => x.WifeId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MediaFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PersonId = table.Column<int>(type: "INTEGER", nullable: true),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    FileUrl = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    MediaType = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    YearTaken = table.Column<int>(type: "INTEGER", nullable: true),
                    IsPublic = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MediaFiles_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ParentChild",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ChildId = table.Column<int>(type: "INTEGER", nullable: false),
                    FatherId = table.Column<int>(type: "INTEGER", nullable: true),
                    MotherId = table.Column<int>(type: "INTEGER", nullable: true),
                    RelationType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    BirthOrder = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParentChild", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ParentChild_Persons_ChildId",
                        column: x => x.ChildId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParentChild_Persons_FatherId",
                        column: x => x.FatherId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParentChild_Persons_MotherId",
                        column: x => x.MotherId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Marriages_HusbandId_WifeId",
                table: "Marriages",
                columns: new[] { "HusbandId", "WifeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Marriages_WifeId",
                table: "Marriages",
                column: "WifeId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaFiles_PersonId",
                table: "MediaFiles",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_ParentChild_ChildId",
                table: "ParentChild",
                column: "ChildId");

            migrationBuilder.CreateIndex(
                name: "IX_ParentChild_FatherId",
                table: "ParentChild",
                column: "FatherId");

            migrationBuilder.CreateIndex(
                name: "IX_ParentChild_MotherId",
                table: "ParentChild",
                column: "MotherId");

            migrationBuilder.CreateIndex(
                name: "IX_Persons_FullName",
                table: "Persons",
                column: "FullName");

            migrationBuilder.CreateIndex(
                name: "IX_Persons_Generation",
                table: "Persons",
                column: "Generation");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClanInfo");

            migrationBuilder.DropTable(
                name: "Marriages");

            migrationBuilder.DropTable(
                name: "MediaFiles");

            migrationBuilder.DropTable(
                name: "ParentChild");

            migrationBuilder.DropTable(
                name: "Persons");
        }
    }
}
