using Domain.Common;
using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Etapa o fecha oficial del Circuito de Menores de Pádel.
/// </summary>
public class Etapa : BaseEntity
{
    private readonly List<EtapaCategoria> _etapaCategorias = [];
    private readonly List<EtapaSede> _sedes = [];
    private readonly List<PagoEscuelita> _pagos = [];
    private readonly List<InscripcionJugadorEtapa> _inscripcionesJugadores = [];

    private Etapa()
    {
    }

    public Etapa(
        Guid id,
        string nombre,
        int anio,
        int numeroEtapa,
        Guid organizadorId,
        decimal precioEscuelita,
        decimal precioCompetencia,
        DateTimeOffset? createdAtUtc = null)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador de la etapa no puede ser vacío.");
        Nombre = DomainGuard.RequiredText(nombre, 120, "nombre de la etapa");

        if (anio is < 2020 or > 2100)
        {
            throw new DomainException("El año de la etapa debe estar entre 2020 y 2100.");
        }

        Anio = anio;
        NumeroEtapa = DomainGuard.Positive(numeroEtapa, "número de etapa");
        OrganizadorId = DomainGuard.NotEmpty(organizadorId, "El organizador de la etapa es obligatorio.");
        PrecioEscuelita = DomainGuard.NonNegative(precioEscuelita, "precio de escuelita");
        PrecioCompetencia = DomainGuard.NonNegative(precioCompetencia, "precio de competencia");
        Estado = EstadoEtapa.Borrador;
        Publicada = false;
        CreatedAtUtc = createdAtUtc ?? DateTimeOffset.UtcNow;
    }

    public string Nombre { get; private set; } = string.Empty;
    public int Anio { get; private set; }
    public int NumeroEtapa { get; private set; }
    public Guid OrganizadorId { get; private set; }
    public decimal PrecioEscuelita { get; private set; }
    public decimal PrecioCompetencia { get; private set; }
    public EstadoEtapa Estado { get; private set; }
    public bool Publicada { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Usuario Organizador { get; private set; } = null!;
    public IReadOnlyCollection<EtapaCategoria> EtapaCategorias => _etapaCategorias;
    public IReadOnlyCollection<EtapaSede> Sedes => _sedes;
    public IReadOnlyCollection<PagoEscuelita> Pagos => _pagos;
    public IReadOnlyCollection<InscripcionJugadorEtapa> InscripcionesJugadores => _inscripcionesJugadores;

    public void CambiarOrganizador(Guid nuevoOrganizadorId)
    {
        OrganizadorId = DomainGuard.NotEmpty(nuevoOrganizadorId, "El organizador de la etapa es obligatorio.");
    }

    public void CambiarEstado(EstadoEtapa nuevoEstado)
    {
        if (!Enum.IsDefined(nuevoEstado))
        {
            throw new DomainException("El estado de etapa no es válido.");
        }

        if (nuevoEstado == Estado)
        {
            return;
        }

        var valida = (Estado, nuevoEstado) switch
        {
            (EstadoEtapa.Borrador, EstadoEtapa.InscripcionAbierta) => true,
            (EstadoEtapa.InscripcionAbierta, EstadoEtapa.InscripcionCerrada) => true,
            (EstadoEtapa.InscripcionCerrada, EstadoEtapa.InscripcionAbierta) => true,
            (EstadoEtapa.InscripcionCerrada, EstadoEtapa.EnCurso) => true,
            (EstadoEtapa.EnCurso, EstadoEtapa.Finalizada) => true,
            _ => false
        };

        if (!valida)
        {
            throw new DomainException($"No se puede pasar de estado {Estado} a {nuevoEstado}.");
        }

        Estado = nuevoEstado;
    }

    public void EstablecerPublicacion(bool publicada) => Publicada = publicada;

    public void ActualizarPrecios(decimal precioEscuelita, decimal precioCompetencia)
    {
        PrecioEscuelita = DomainGuard.NonNegative(precioEscuelita, "precio de escuelita");
        PrecioCompetencia = DomainGuard.NonNegative(precioCompetencia, "precio de competencia");
    }
}
