using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoriaHabitualJugador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CategoriaHabitualId",
                table: "jugadores",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_jugadores_CategoriaHabitualId",
                table: "jugadores",
                column: "CategoriaHabitualId");

            migrationBuilder.AddForeignKey(
                name: "FK_jugadores_categorias_CategoriaHabitualId",
                table: "jugadores",
                column: "CategoriaHabitualId",
                principalTable: "categorias",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_jugadores_categorias_CategoriaHabitualId",
                table: "jugadores");

            migrationBuilder.DropIndex(
                name: "IX_jugadores_CategoriaHabitualId",
                table: "jugadores");

            migrationBuilder.DropColumn(
                name: "CategoriaHabitualId",
                table: "jugadores");
        }
    }
}
