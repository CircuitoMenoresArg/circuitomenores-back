using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddModeloDatosCompleto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Rol = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "escuelitas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Localidad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ProfesorId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_escuelitas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_escuelitas_usuarios_ProfesorId",
                        column: x => x.ProfesorId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "etapas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Anio = table.Column<int>(type: "integer", nullable: false),
                    NumeroEtapa = table.Column<int>(type: "integer", nullable: false),
                    OrganizadorId = table.Column<Guid>(type: "uuid", nullable: false),
                    PrecioEscuelita = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    PrecioCompetencia = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Publicada = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_etapas", x => x.Id);
                    table.CheckConstraint("CK_etapas_precios_no_negativos", "\"PrecioEscuelita\" >= 0 AND \"PrecioCompetencia\" >= 0");
                    table.ForeignKey(
                        name: "FK_etapas_usuarios_OrganizadorId",
                        column: x => x.OrganizadorId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "jugadores",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Apellido = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Dni = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    FechaNacimiento = table.Column<DateOnly>(type: "date", nullable: true),
                    EscuelitaId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jugadores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_jugadores_escuelitas_EscuelitaId",
                        column: x => x.EscuelitaId,
                        principalTable: "escuelitas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "etapa_categorias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EtapaId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoriaId = table.Column<Guid>(type: "uuid", nullable: false),
                    CantidadZonas = table.Column<int>(type: "integer", nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_etapa_categorias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_etapa_categorias_categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_etapa_categorias_etapas_EtapaId",
                        column: x => x.EtapaId,
                        principalTable: "etapas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "etapa_sedes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EtapaId = table.Column<Guid>(type: "uuid", nullable: false),
                    NombreComplejo = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Direccion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PinPlanilleroHash = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_etapa_sedes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_etapa_sedes_etapas_EtapaId",
                        column: x => x.EtapaId,
                        principalTable: "etapas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pagos_escuelita",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EtapaId = table.Column<Guid>(type: "uuid", nullable: false),
                    EscuelitaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Monto = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    MetodoPago = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FechaPago = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Observacion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RegistradoPorUsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pagos_escuelita", x => x.Id);
                    table.CheckConstraint("CK_pagos_escuelita_monto_positivo", "\"Monto\" > 0");
                    table.ForeignKey(
                        name: "FK_pagos_escuelita_escuelitas_EscuelitaId",
                        column: x => x.EscuelitaId,
                        principalTable: "escuelitas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pagos_escuelita_etapas_EtapaId",
                        column: x => x.EtapaId,
                        principalTable: "etapas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pagos_escuelita_usuarios_RegistradoPorUsuarioId",
                        column: x => x.RegistradoPorUsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "zonas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EtapaCategoriaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Cerrada = table.Column<bool>(type: "boolean", nullable: false),
                    DesempateManualAplicado = table.Column<bool>(type: "boolean", nullable: false),
                    MotivoDesempateManual = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zonas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_zonas_etapa_categorias_EtapaCategoriaId",
                        column: x => x.EtapaCategoriaId,
                        principalTable: "etapa_categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "etapa_sede_jornadas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EtapaSedeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    TipoJornada = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CantidadCanchas = table.Column<int>(type: "integer", nullable: false),
                    HoraInicio = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    HoraInicioBreak = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    HoraFinBreak = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    DuracionTurnoMinutos = table.Column<int>(type: "integer", nullable: false),
                    Cerrada = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_etapa_sede_jornadas", x => x.Id);
                    table.CheckConstraint("CK_etapa_sede_jornadas_valores_positivos", "\"CantidadCanchas\" > 0 AND \"DuracionTurnoMinutos\" > 0");
                    table.ForeignKey(
                        name: "FK_etapa_sede_jornadas_etapa_sedes_EtapaSedeId",
                        column: x => x.EtapaSedeId,
                        principalTable: "etapa_sedes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "parejas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EtapaCategoriaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Jugador1Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Jugador2Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EscuelitaJugador1Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EscuelitaJugador2Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PrecioJugador1 = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    PrecioJugador2 = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    ZonaId = table.Column<Guid>(type: "uuid", nullable: true),
                    PosicionEnZona = table.Column<int>(type: "integer", nullable: true),
                    EtapaCategoriaLlaveId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parejas", x => x.Id);
                    table.CheckConstraint("CK_parejas_jugadores_distintos", "\"Jugador1Id\" <> \"Jugador2Id\"");
                    table.CheckConstraint("CK_parejas_precios_no_negativos", "\"PrecioJugador1\" >= 0 AND \"PrecioJugador2\" >= 0");
                    table.ForeignKey(
                        name: "FK_parejas_escuelitas_EscuelitaJugador1Id",
                        column: x => x.EscuelitaJugador1Id,
                        principalTable: "escuelitas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_parejas_escuelitas_EscuelitaJugador2Id",
                        column: x => x.EscuelitaJugador2Id,
                        principalTable: "escuelitas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_parejas_etapa_categorias_EtapaCategoriaId",
                        column: x => x.EtapaCategoriaId,
                        principalTable: "etapa_categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_parejas_etapa_categorias_EtapaCategoriaLlaveId",
                        column: x => x.EtapaCategoriaLlaveId,
                        principalTable: "etapa_categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_parejas_jugadores_Jugador1Id",
                        column: x => x.Jugador1Id,
                        principalTable: "jugadores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_parejas_jugadores_Jugador2Id",
                        column: x => x.Jugador2Id,
                        principalTable: "jugadores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_parejas_zonas_ZonaId",
                        column: x => x.ZonaId,
                        principalTable: "zonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inscripciones_jugador_etapa",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EtapaId = table.Column<Guid>(type: "uuid", nullable: false),
                    JugadorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParejaId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inscripciones_jugador_etapa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_inscripciones_jugador_etapa_etapas_EtapaId",
                        column: x => x.EtapaId,
                        principalTable: "etapas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inscripciones_jugador_etapa_jugadores_JugadorId",
                        column: x => x.JugadorId,
                        principalTable: "jugadores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inscripciones_jugador_etapa_parejas_ParejaId",
                        column: x => x.ParejaId,
                        principalTable: "parejas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "partidos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EtapaCategoriaId = table.Column<Guid>(type: "uuid", nullable: false),
                    ZonaId = table.Column<Guid>(type: "uuid", nullable: true),
                    InstanciaLlave = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    OrdenEnLlave = table.Column<int>(type: "integer", nullable: true),
                    EtiquetaOrigen1 = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    EtiquetaOrigen2 = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    PartidoSiguienteId = table.Column<Guid>(type: "uuid", nullable: true),
                    SlotSiguiente = table.Column<int>(type: "integer", nullable: true),
                    Pareja1Id = table.Column<Guid>(type: "uuid", nullable: true),
                    Pareja2Id = table.Column<Guid>(type: "uuid", nullable: true),
                    EtapaSedeJornadaId = table.Column<Guid>(type: "uuid", nullable: true),
                    NumeroCancha = table.Column<int>(type: "integer", nullable: true),
                    FechaHoraProgramada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ParejaGanadoraId = table.Column<Guid>(type: "uuid", nullable: true),
                    Observacion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_partidos", x => x.Id);
                    table.CheckConstraint("CK_partidos_slot_siguiente", "\"SlotSiguiente\" IS NULL OR \"SlotSiguiente\" IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_partidos_etapa_categorias_EtapaCategoriaId",
                        column: x => x.EtapaCategoriaId,
                        principalTable: "etapa_categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_partidos_etapa_sede_jornadas_EtapaSedeJornadaId",
                        column: x => x.EtapaSedeJornadaId,
                        principalTable: "etapa_sede_jornadas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_partidos_parejas_Pareja1Id",
                        column: x => x.Pareja1Id,
                        principalTable: "parejas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_partidos_parejas_Pareja2Id",
                        column: x => x.Pareja2Id,
                        principalTable: "parejas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_partidos_parejas_ParejaGanadoraId",
                        column: x => x.ParejaGanadoraId,
                        principalTable: "parejas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_partidos_partidos_PartidoSiguienteId",
                        column: x => x.PartidoSiguienteId,
                        principalTable: "partidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_partidos_zonas_ZonaId",
                        column: x => x.ZonaId,
                        principalTable: "zonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "set_partidos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PartidoId = table.Column<Guid>(type: "uuid", nullable: false),
                    NumeroSet = table.Column<int>(type: "integer", nullable: false),
                    GamesPareja1 = table.Column<int>(type: "integer", nullable: false),
                    GamesPareja2 = table.Column<int>(type: "integer", nullable: false),
                    TiebreakPareja1 = table.Column<int>(type: "integer", nullable: true),
                    TiebreakPareja2 = table.Column<int>(type: "integer", nullable: true),
                    EsSuperTiebreak = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_set_partidos", x => x.Id);
                    table.CheckConstraint("CK_set_partidos_numero_set", "\"NumeroSet\" IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_set_partidos_partidos_PartidoId",
                        column: x => x.PartidoId,
                        principalTable: "partidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_escuelitas_ProfesorId",
                table: "escuelitas",
                column: "ProfesorId");

            migrationBuilder.CreateIndex(
                name: "IX_etapa_categorias_CategoriaId",
                table: "etapa_categorias",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_etapa_categorias_EtapaId_CategoriaId",
                table: "etapa_categorias",
                columns: new[] { "EtapaId", "CategoriaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_etapa_sede_jornadas_EtapaSedeId",
                table: "etapa_sede_jornadas",
                column: "EtapaSedeId");

            migrationBuilder.CreateIndex(
                name: "IX_etapa_sedes_EtapaId",
                table: "etapa_sedes",
                column: "EtapaId");

            migrationBuilder.CreateIndex(
                name: "IX_etapas_Anio_NumeroEtapa",
                table: "etapas",
                columns: new[] { "Anio", "NumeroEtapa" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_etapas_OrganizadorId",
                table: "etapas",
                column: "OrganizadorId");

            migrationBuilder.CreateIndex(
                name: "IX_inscripciones_jugador_etapa_EtapaId_JugadorId",
                table: "inscripciones_jugador_etapa",
                columns: new[] { "EtapaId", "JugadorId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inscripciones_jugador_etapa_JugadorId",
                table: "inscripciones_jugador_etapa",
                column: "JugadorId");

            migrationBuilder.CreateIndex(
                name: "IX_inscripciones_jugador_etapa_ParejaId",
                table: "inscripciones_jugador_etapa",
                column: "ParejaId");

            migrationBuilder.CreateIndex(
                name: "IX_jugadores_Dni",
                table: "jugadores",
                column: "Dni",
                unique: true,
                filter: "\"Dni\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_jugadores_EscuelitaId",
                table: "jugadores",
                column: "EscuelitaId");

            migrationBuilder.CreateIndex(
                name: "IX_pagos_escuelita_EscuelitaId",
                table: "pagos_escuelita",
                column: "EscuelitaId");

            migrationBuilder.CreateIndex(
                name: "IX_pagos_escuelita_EtapaId",
                table: "pagos_escuelita",
                column: "EtapaId");

            migrationBuilder.CreateIndex(
                name: "IX_pagos_escuelita_RegistradoPorUsuarioId",
                table: "pagos_escuelita",
                column: "RegistradoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_parejas_EscuelitaJugador1Id",
                table: "parejas",
                column: "EscuelitaJugador1Id");

            migrationBuilder.CreateIndex(
                name: "IX_parejas_EscuelitaJugador2Id",
                table: "parejas",
                column: "EscuelitaJugador2Id");

            migrationBuilder.CreateIndex(
                name: "IX_parejas_EtapaCategoriaId",
                table: "parejas",
                column: "EtapaCategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_parejas_EtapaCategoriaLlaveId",
                table: "parejas",
                column: "EtapaCategoriaLlaveId");

            migrationBuilder.CreateIndex(
                name: "IX_parejas_Jugador1Id",
                table: "parejas",
                column: "Jugador1Id");

            migrationBuilder.CreateIndex(
                name: "IX_parejas_Jugador2Id",
                table: "parejas",
                column: "Jugador2Id");

            migrationBuilder.CreateIndex(
                name: "IX_parejas_ZonaId",
                table: "parejas",
                column: "ZonaId");

            migrationBuilder.CreateIndex(
                name: "IX_partidos_EtapaCategoriaId",
                table: "partidos",
                column: "EtapaCategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_partidos_EtapaSedeJornadaId",
                table: "partidos",
                column: "EtapaSedeJornadaId");

            migrationBuilder.CreateIndex(
                name: "IX_partidos_Pareja1Id",
                table: "partidos",
                column: "Pareja1Id");

            migrationBuilder.CreateIndex(
                name: "IX_partidos_Pareja2Id",
                table: "partidos",
                column: "Pareja2Id");

            migrationBuilder.CreateIndex(
                name: "IX_partidos_ParejaGanadoraId",
                table: "partidos",
                column: "ParejaGanadoraId");

            migrationBuilder.CreateIndex(
                name: "IX_partidos_PartidoSiguienteId",
                table: "partidos",
                column: "PartidoSiguienteId");

            migrationBuilder.CreateIndex(
                name: "IX_partidos_ZonaId",
                table: "partidos",
                column: "ZonaId");

            migrationBuilder.CreateIndex(
                name: "IX_set_partidos_PartidoId_NumeroSet",
                table: "set_partidos",
                columns: new[] { "PartidoId", "NumeroSet" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_Email",
                table: "usuarios",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_zonas_EtapaCategoriaId_Nombre",
                table: "zonas",
                columns: new[] { "EtapaCategoriaId", "Nombre" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inscripciones_jugador_etapa");

            migrationBuilder.DropTable(
                name: "pagos_escuelita");

            migrationBuilder.DropTable(
                name: "set_partidos");

            migrationBuilder.DropTable(
                name: "partidos");

            migrationBuilder.DropTable(
                name: "etapa_sede_jornadas");

            migrationBuilder.DropTable(
                name: "parejas");

            migrationBuilder.DropTable(
                name: "etapa_sedes");

            migrationBuilder.DropTable(
                name: "jugadores");

            migrationBuilder.DropTable(
                name: "zonas");

            migrationBuilder.DropTable(
                name: "escuelitas");

            migrationBuilder.DropTable(
                name: "etapa_categorias");

            migrationBuilder.DropTable(
                name: "etapas");

            migrationBuilder.DropTable(
                name: "usuarios");
        }
    }
}
