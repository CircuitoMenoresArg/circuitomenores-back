using Domain.Common;
using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Habilitación y estado competitivo de una categoría dentro de una etapa.
/// </summary>
public class EtapaCategoria : BaseEntity
{
    private readonly List<Pareja> _parejas = [];
    private readonly List<Zona> _zonas = [];
    private readonly List<Partido> _partidos = [];

    private EtapaCategoria()
    {
    }

    public EtapaCategoria(Guid id, Guid etapaId, Guid categoriaId, int cantidadZonas = 0)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador de la categoría por etapa no puede ser vacío.");
        EtapaId = DomainGuard.NotEmpty(etapaId, "La etapa es obligatoria.");
        CategoriaId = DomainGuard.NotEmpty(categoriaId, "La categoría es obligatoria.");

        if (cantidadZonas < 0)
        {
            throw new DomainException("La cantidad de zonas no puede ser negativa.");
        }

        CantidadZonas = cantidadZonas;
        Estado = EstadoEtapaCategoria.Abierta;
    }

    public Guid EtapaId { get; private set; }
    public Guid CategoriaId { get; private set; }
    public int CantidadZonas { get; private set; }
    public EstadoEtapaCategoria Estado { get; private set; }

    public Etapa Etapa { get; private set; } = null!;
    public Categoria Categoria { get; private set; } = null!;
    public IReadOnlyCollection<Pareja> Parejas => _parejas;
    public IReadOnlyCollection<Zona> Zonas => _zonas;
    public IReadOnlyCollection<Partido> Partidos => _partidos;

    public void MarcarZonasGeneradas(int cantidadZonas)
    {
        var cantidad = DomainGuard.Positive(cantidadZonas, "cantidad de zonas");

        if (Estado is EstadoEtapaCategoria.LlavesGeneradas or EstadoEtapaCategoria.Finalizada)
        {
            throw new DomainException("No se pueden generar zonas cuando la categoría ya tiene llaves o está finalizada.");
        }

        CantidadZonas = cantidad;
        Estado = EstadoEtapaCategoria.ZonasGeneradas;
    }

    public void MarcarZonasCerradas()
    {
        if (Estado != EstadoEtapaCategoria.ZonasGeneradas)
        {
            throw new DomainException("Solo se pueden cerrar zonas cuando la categoría está en estado ZonasGeneradas.");
        }

        Estado = EstadoEtapaCategoria.ZonasCerradas;
    }

    public void ReabrirZonas()
    {
        if (Estado is EstadoEtapaCategoria.LlavesGeneradas or EstadoEtapaCategoria.Finalizada)
        {
            throw new DomainException("No se pueden reabrir zonas cuando la categoría ya tiene llaves o está finalizada.");
        }

        Estado = EstadoEtapaCategoria.ZonasGeneradas;
    }

    public void MarcarLlavesGeneradas()
    {
        if (Estado is EstadoEtapaCategoria.Abierta or EstadoEtapaCategoria.Finalizada)
        {
            throw new DomainException("Para generar llaves la categoría debe tener zonas generadas o cerradas.");
        }

        Estado = EstadoEtapaCategoria.LlavesGeneradas;
    }

    public void MarcarFinalizada()
    {
        if (Estado != EstadoEtapaCategoria.LlavesGeneradas)
        {
            throw new DomainException("Solo se puede finalizar una categoría con llaves generadas.");
        }

        Estado = EstadoEtapaCategoria.Finalizada;
    }

    public void ReabrirLlaves()
    {
        if (Estado != EstadoEtapaCategoria.Finalizada)
        {
            return;
        }

        Estado = EstadoEtapaCategoria.LlavesGeneradas;
    }
}
