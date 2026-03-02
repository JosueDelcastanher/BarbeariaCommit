using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Barbershop.Infrastructure.Persistence.Migrations.Generated
{
    /// <inheritdoc />
    public partial class StoreBarberPhotoAsBinary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "PhotoBytes",
                table: "barbers",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoContentType",
                table: "barbers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE barbers
                SET "PhotoContentType" = substring("PhotoDataUrl" from '^data:([^;]+);base64,'),
                    "PhotoBytes" = decode(split_part("PhotoDataUrl", ',', 2), 'base64')
                WHERE "PhotoDataUrl" IS NOT NULL
                  AND "PhotoDataUrl" <> '';
                """);

            migrationBuilder.DropColumn(
                name: "PhotoDataUrl",
                table: "barbers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoDataUrl",
                table: "barbers",
                type: "text",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE barbers
                SET "PhotoDataUrl" = 'data:' || COALESCE("PhotoContentType", 'application/octet-stream') || ';base64,' || encode("PhotoBytes", 'base64')
                WHERE "PhotoBytes" IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "PhotoBytes",
                table: "barbers");

            migrationBuilder.DropColumn(
                name: "PhotoContentType",
                table: "barbers");
        }
    }
}
