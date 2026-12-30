using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GiaPhaWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMediaLibraryFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "MediaFiles",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "MediaFiles",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EventName",
                table: "MediaFiles",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FileSizeBytes",
                table: "MediaFiles",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalFileName",
                table: "MediaFiles",
                type: "TEXT",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ThumbnailUrl",
                table: "MediaFiles",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UploadedAt",
                table: "MediaFiles",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "UploadedBy",
                table: "MediaFiles",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MediaFiles_MediaType",
                table: "MediaFiles",
                column: "MediaType");

            migrationBuilder.CreateIndex(
                name: "IX_MediaFiles_UploadedAt",
                table: "MediaFiles",
                column: "UploadedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MediaFiles_MediaType",
                table: "MediaFiles");

            migrationBuilder.DropIndex(
                name: "IX_MediaFiles_UploadedAt",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "EventName",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "FileSizeBytes",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "OriginalFileName",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "ThumbnailUrl",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "UploadedAt",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "UploadedBy",
                table: "MediaFiles");
        }
    }
}
