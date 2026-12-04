using Application.DTOs.Zonas;

namespace Application.DTOs.Public;

public sealed record PublicEtapaResumenDto(
    Guid Id,
    string Nombre,
    int Anio,
    int NumeroEtapa,
    string Estado);

public sealed record PublicCategoriaEtapaDto(
    Guid Id,
    Guid CategoriaId,
    string Nombre,
    string TipoFormato,
    int Orden,
    int CantidadZonas,
    string Estado);

public sealed record PublicJornadaDto(
    Guid Id,
    DateOnly Fecha,
    string TipoJornada,
    TimeOnly HoraInicio,
    TimeOnly? HoraInicioBreak,
    TimeOnly? HoraFinBreak,
    int DuracionTurnoMinutos);

public sealed record PublicSedeDto(
    Guid Id,
    string NombreComplejo,
    string Direccion,
    IReadOnlyList<PublicJornadaDto> Jornadas);

public sealed record PublicEtapaDetalleDto(
    Guid Id,
    string Nombre,
    int Anio,
    int NumeroEtapa,
    string Estado,
    IReadOnlyList<PublicCategoriaEtapaDto> Categorias,
    IReadOnlyList<PublicSedeDto> Sedes);

public sealed record PublicPartidoDto(
    Guid Id,
    Guid EtapaCategoriaId,
    string CategoriaNombre,
    string TipoFormato,
    Guid? ZonaId,
    string? ZonaNombre,
    string? InstanciaLlave,
    int? OrdenEnLlave,
    string? EtiquetaOrigen1,
    string? EtiquetaOrigen2,
    bool EsBye,
    Guid? PartidoSiguienteId,
    int? SlotSiguiente,
    Guid? Pareja1Id,
    string? Pareja1Nombre,
    string? Escuelita1Nombre,
    Guid? Pareja2Id,
    string? Pareja2Nombre,
    string? Escuelita2Nombre,
    Guid? EtapaSedeId,
    string? SedeNombre,
    string? SedeDireccion,
    DateOnly? FechaJornada,
    int? NumeroCancha,
    DateTimeOffset? FechaHoraProgramada,
    string Estado,
    Guid? ParejaGanadoraId,
    IReadOnlyList<SetPartidoDto> Sets);

public sealed record PublicZonaDto(
    Guid Id,
    string Nombre,
    bool Cerrada,
    IReadOnlyList<FilaTablaZonaDto> Tabla,
    bool ZonaCompleta,
    IReadOnlyList<PublicPartidoDto> Partidos);

public sealed record PublicLlaveDto(
    Guid EtapaCategoriaId,
    string CategoriaNombre,
    string TipoFormato,
    string EstadoCategoria,
    int TamanoCuadro,
    int CantidadByes,
    IReadOnlyList<PublicPartidoDto> Partidos);

public sealed record PublicParejaBusquedaDto(
    Guid ParejaId,
    Guid EtapaCategoriaId,
    string CategoriaNombre,
    string? CategoriaLlaveNombre,
    string? ZonaNombre,
    int? PosicionEnZona,
    string ParejaNombre,
    string Escuelita1Nombre,
    string Escuelita2Nombre,
    IReadOnlyList<PublicPartidoDto> Partidos);

public sealed record PublicBusquedaResultadoDto(
    string? Query,
    int TotalParejas,
    IReadOnlyList<PublicParejaBusquedaDto> Parejas);
