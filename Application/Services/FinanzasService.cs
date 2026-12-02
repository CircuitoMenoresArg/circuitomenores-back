using Application.DTOs.Finanzas;
using Application.Exceptions;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

/// <summary>
/// Liquidación financiera por escuelita (basada en snapshots históricos) y gestión de pagos.
/// </summary>
public sealed class FinanzasService(
    IPagoRepository pagoRepo,
    IParejaRepository parejaRepo,
    IEtapaRepository etapaRepo,
    IEscuelitaRepository escuelitaRepo)
{
    public async Task<ResumenFinanzasEtapaDto> ObtenerResumenEtapaAsync(Guid etapaId, CancellationToken ct = default)
    {
        _ = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var parejas = await parejaRepo.GetByEtapaAsync(etapaId, ct: ct);
        var pagos = await pagoRepo.GetByEtapaAsync(etapaId, ct: ct);

        var mapa = new Dictionary<Guid, AcumuladoEscuelita>();

        foreach (var p in parejas)
        {
            var esc1 = ObtenerOCrear(mapa, p.EscuelitaJugador1Id, p.EscuelitaJugador1.Nombre);
            esc1.CantidadAlumnos++;
            esc1.TotalACobrar += p.PrecioJugador1;

            var esc2 = ObtenerOCrear(mapa, p.EscuelitaJugador2Id, p.EscuelitaJugador2.Nombre);
            esc2.CantidadAlumnos++;
            esc2.TotalACobrar += p.PrecioJugador2;
        }

        foreach (var pago in pagos)
        {
            var esc = ObtenerOCrear(mapa, pago.EscuelitaId, pago.Escuelita.Nombre);
            if (pago.MetodoPago == MetodoPago.Efectivo)
            {
                esc.PagadoEfectivo += pago.Monto;
            }
            else
            {
                esc.PagadoTransferencia += pago.Monto;
            }
        }

        var escuelitas = mapa.Values
            .OrderBy(e => e.Nombre, StringComparer.OrdinalIgnoreCase)
            .Select(e =>
            {
                var totalPagado = e.PagadoEfectivo + e.PagadoTransferencia;
                return new ResumenEscuelitaDto(
                    e.EscuelitaId,
                    e.Nombre,
                    e.CantidadAlumnos,
                    e.TotalACobrar,
                    e.PagadoEfectivo,
                    e.PagadoTransferencia,
                    totalPagado,
                    e.TotalACobrar - totalPagado);
            })
            .ToList();

        var totalACobrar = escuelitas.Sum(e => e.TotalACobrar);
        var pagadoEfectivo = escuelitas.Sum(e => e.PagadoEfectivo);
        var pagadoTransferencia = escuelitas.Sum(e => e.PagadoTransferencia);
        var totalPagado = pagadoEfectivo + pagadoTransferencia;

        return new ResumenFinanzasEtapaDto(
            etapaId,
            totalACobrar,
            pagadoEfectivo,
            pagadoTransferencia,
            totalPagado,
            totalACobrar - totalPagado,
            escuelitas);
    }

    public async Task<IReadOnlyList<EstadoCuentaEscuelitaDto>> ObtenerEstadoMiEscuelitaAsync(
        Guid etapaId,
        Guid profesorId,
        CancellationToken ct = default)
    {
        _ = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var misEscuelitas = await escuelitaRepo.GetByProfesorAsync(profesorId, ct);
        if (misEscuelitas.Count == 0)
        {
            return [];
        }

        var parejas = await parejaRepo.GetByEtapaAsync(etapaId, ct: ct);
        var pagos = await pagoRepo.GetByEtapaAsync(etapaId, ct: ct);

        var resultado = new List<EstadoCuentaEscuelitaDto>(misEscuelitas.Count);

        foreach (var esc in misEscuelitas.OrderBy(e => e.Nombre, StringComparer.OrdinalIgnoreCase))
        {
            var alumnos = new List<AlumnoInscriptoDto>();

            foreach (var p in parejas)
            {
                if (p.EscuelitaJugador1Id == esc.Id)
                {
                    alumnos.Add(new AlumnoInscriptoDto(
                        p.Jugador1Id,
                        $"{p.Jugador1.Nombre} {p.Jugador1.Apellido}",
                        p.EtapaCategoria.Categoria.Nombre,
                        p.PrecioJugador1));
                }

                if (p.EscuelitaJugador2Id == esc.Id)
                {
                    alumnos.Add(new AlumnoInscriptoDto(
                        p.Jugador2Id,
                        $"{p.Jugador2.Nombre} {p.Jugador2.Apellido}",
                        p.EtapaCategoria.Categoria.Nombre,
                        p.PrecioJugador2));
                }
            }

            var pagosEsc = pagos
                .Where(pg => pg.EscuelitaId == esc.Id)
                .OrderByDescending(pg => pg.FechaPago)
                .Select(MapearPago)
                .ToList();

            var totalACobrar = alumnos.Sum(a => a.Arancel);
            var totalPagado = pagosEsc.Sum(pg => pg.Monto);

            resultado.Add(new EstadoCuentaEscuelitaDto(
                etapaId,
                esc.Id,
                esc.Nombre,
                alumnos.Count,
                totalACobrar,
                totalPagado,
                totalACobrar - totalPagado,
                alumnos.OrderBy(a => a.JugadorNombre, StringComparer.OrdinalIgnoreCase).ToList(),
                pagosEsc));
        }

        return resultado;
    }

    public async Task<IReadOnlyList<PagoDto>> ListarPagosAsync(
        Guid etapaId,
        Guid? escuelitaId = null,
        CancellationToken ct = default)
    {
        _ = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var pagos = await pagoRepo.GetByEtapaAsync(etapaId, escuelitaId, ct);
        return pagos
            .OrderByDescending(p => p.FechaPago)
            .ThenByDescending(p => p.CreatedAtUtc)
            .Select(MapearPago)
            .ToList();
    }

    public async Task<PagoDto> RegistrarPagoAsync(
        Guid etapaId,
        Guid registradoPorId,
        RegistrarPagoDto dto,
        CancellationToken ct = default)
    {
        _ = await etapaRepo.GetTrackedByIdAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var escuelita = await escuelitaRepo.GetByIdAsync(dto.EscuelitaId, ct)
            ?? throw new NotFoundException($"No se encontró la escuelita '{dto.EscuelitaId}'.");

        var pago = new PagoEscuelita(
            Guid.NewGuid(),
            etapaId,
            dto.EscuelitaId,
            dto.Monto,
            dto.MetodoPago,
            dto.FechaPago ?? DateTimeOffset.UtcNow,
            registradoPorId,
            dto.Observacion);

        await pagoRepo.AddAsync(pago, ct);
        return new PagoDto(
            pago.Id,
            pago.EtapaId,
            pago.EscuelitaId,
            escuelita.Nombre,
            pago.Monto,
            pago.MetodoPago.ToString(),
            pago.FechaPago,
            pago.Observacion,
            pago.RegistradoPorUsuarioId,
            pago.CreatedAtUtc);
    }

    public async Task EliminarPagoAsync(Guid etapaId, Guid pagoId, CancellationToken ct = default)
    {
        var pago = await pagoRepo.GetTrackedByIdAsync(etapaId, pagoId, ct)
            ?? throw new NotFoundException($"No se encontró el pago '{pagoId}' en la etapa '{etapaId}'.");

        await pagoRepo.DeleteAsync(pago, ct);
    }

    private static AcumuladoEscuelita ObtenerOCrear(
        Dictionary<Guid, AcumuladoEscuelita> mapa,
        Guid escuelitaId,
        string nombre)
    {
        if (!mapa.TryGetValue(escuelitaId, out var acc))
        {
            acc = new AcumuladoEscuelita(escuelitaId, nombre);
            mapa[escuelitaId] = acc;
        }

        return acc;
    }

    private static PagoDto MapearPago(PagoEscuelita p) => new(
        p.Id,
        p.EtapaId,
        p.EscuelitaId,
        p.Escuelita?.Nombre ?? string.Empty,
        p.Monto,
        p.MetodoPago.ToString(),
        p.FechaPago,
        p.Observacion,
        p.RegistradoPorUsuarioId,
        p.CreatedAtUtc);

    private sealed class AcumuladoEscuelita(Guid escuelitaId, string nombre)
    {
        public Guid EscuelitaId { get; } = escuelitaId;
        public string Nombre { get; } = nombre;
        public int CantidadAlumnos { get; set; }
        public decimal TotalACobrar { get; set; }
        public decimal PagadoEfectivo { get; set; }
        public decimal PagadoTransferencia { get; set; }
    }
}
