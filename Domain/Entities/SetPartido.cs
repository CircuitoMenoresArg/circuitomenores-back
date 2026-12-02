using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Marcador de un set individual perteneciente a un partido.
/// </summary>
public class SetPartido : BaseEntity
{
    private SetPartido()
    {
    }

    public SetPartido(
        Guid id,
        Guid partidoId,
        int numeroSet,
        int gamesPareja1,
        int gamesPareja2,
        int? tiebreakPareja1 = null,
        int? tiebreakPareja2 = null,
        bool esSuperTiebreak = false)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador del set no puede ser vacío.");
        PartidoId = DomainGuard.NotEmpty(partidoId, "El partido es obligatorio.");

        if (numeroSet is < 1 or > 3)
        {
            throw new DomainException("El número de set debe ser 1, 2 o 3.");
        }

        if (gamesPareja1 < 0 || gamesPareja2 < 0)
        {
            throw new DomainException("Los games no pueden ser negativos.");
        }

        if (tiebreakPareja1.HasValue != tiebreakPareja2.HasValue)
        {
            throw new DomainException("El tiebreak debe registrar ambos puntajes.");
        }

        if (tiebreakPareja1 is < 0 || tiebreakPareja2 is < 0)
        {
            throw new DomainException("Los puntos de tiebreak no pueden ser negativos.");
        }

        if (esSuperTiebreak && numeroSet != 3)
        {
            throw new DomainException("El SuperTiebreak solo puede aplicarse al tercer set.");
        }

        NumeroSet = numeroSet;
        GamesPareja1 = gamesPareja1;
        GamesPareja2 = gamesPareja2;
        TiebreakPareja1 = tiebreakPareja1;
        TiebreakPareja2 = tiebreakPareja2;
        EsSuperTiebreak = esSuperTiebreak;
    }

    public Guid PartidoId { get; private set; }
    public int NumeroSet { get; private set; }
    public int GamesPareja1 { get; private set; }
    public int GamesPareja2 { get; private set; }
    public int? TiebreakPareja1 { get; private set; }
    public int? TiebreakPareja2 { get; private set; }
    public bool EsSuperTiebreak { get; private set; }

    public Partido Partido { get; private set; } = null!;
}
