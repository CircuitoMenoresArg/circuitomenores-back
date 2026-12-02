using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CircuitoMenores.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCategorias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "categorias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    TipoFormato = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categorias", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "categorias",
                columns: new[] { "Id", "Nombre", "Orden", "TipoFormato" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111101"), "D5", 1, "Escuelita4Games" },
                    { new Guid("11111111-1111-1111-1111-111111111102"), "D3 menor", 2, "Escuelita4Games" },
                    { new Guid("11111111-1111-1111-1111-111111111103"), "D3 mayor", 3, "Escuelita4Games" },
                    { new Guid("11111111-1111-1111-1111-111111111104"), "D2 menor", 4, "Escuelita4Games" },
                    { new Guid("11111111-1111-1111-1111-111111111105"), "D2 mayor", 5, "Escuelita4Games" },
                    { new Guid("11111111-1111-1111-1111-111111111106"), "D1", 6, "Escuelita4Games" },
                    { new Guid("11111111-1111-1111-1111-111111111107"), "Competencia A", 7, "Competencia6Games" },
                    { new Guid("11111111-1111-1111-1111-111111111108"), "Competencia B", 8, "Competencia6Games" },
                    { new Guid("11111111-1111-1111-1111-111111111109"), "Competencia C", 9, "Competencia6Games" },
                    { new Guid("11111111-1111-1111-1111-111111111110"), "Competencia D", 10, "Competencia6Games" },
                    { new Guid("11111111-1111-1111-1111-111111111111"), "Competencia E", 11, "Competencia6Games" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_categorias_Nombre",
                table: "categorias",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_categorias_Orden",
                table: "categorias",
                column: "Orden",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "categorias");
        }
    }
}
