using Domain.Enums;
using Domain.Exceptions;
using Domain.Services.Models;

namespace Domain.Services;

/// <summary>
/// Valida y normaliza marcadores de partidos para Escuelita, Competencia, Walkover y Retiro.
/// </summary>
public sealed class MarcadorService
{
    public ResultadoMarcador Validar(
        TipoFormatoCategoria formato,
        EstadoPartido estado,
        Guid pareja1Id,
        Guid pareja2Id,
        IReadOnlyList<SetInput>? sets = null,
        Guid? ganadorDeclaradoId = null)
    {
        ValidarParametrosBase(formato, estado, pareja1Id, pareja2Id, ganadorDeclaradoId);

        return estado switch
        {
            EstadoPartido.Walkover => ResolverWalkover(formato, pareja1Id, pareja2Id, sets, ganadorDeclaradoId),
            EstadoPartido.Finalizado => ResolverFinalizado(formato, pareja1Id, pareja2Id, sets, ganadorDeclaradoId),
            EstadoPartido.Retiro => ResolverRetiro(formato, pareja1Id, pareja2Id, sets, ganadorDeclaradoId),
            _ => throw new DomainException("Un partido programado no admite validación de marcador.")
        };
    }

    private static void ValidarParametrosBase(
        TipoFormatoCategoria formato,
        EstadoPartido estado,
        Guid pareja1Id,
        Guid pareja2Id,
        Guid? ganadorDeclaradoId)
    {
        if (!Enum.IsDefined(formato))
        {
            throw new DomainException("El formato de categoría no es válido.");
        }

        if (!Enum.IsDefined(estado))
        {
            throw new DomainException("El estado del partido no es válido.");
        }

        if (pareja1Id == Guid.Empty || pareja2Id == Guid.Empty)
        {
            throw new DomainException("Las parejas participantes son obligatorias.");
        }

        if (pareja1Id == pareja2Id)
        {
            throw new DomainException("Una pareja no puede jugar contra sí misma.");
        }

        if (ganadorDeclaradoId.HasValue && ganadorDeclaradoId != pareja1Id && ganadorDeclaradoId != pareja2Id)
        {
            throw new DomainException("La pareja ganadora debe ser una de las participantes.");
        }
    }

    private static ResultadoMarcador ResolverWalkover(
        TipoFormatoCategoria formato,
        Guid pareja1Id,
        Guid pareja2Id,
        IReadOnlyList<SetInput>? sets,
        Guid? ganadorDeclaradoId)
    {
        if (!ganadorDeclaradoId.HasValue)
        {
            throw new DomainException("El Walkover requiere indicar la pareja ganadora.");
        }

        if (sets is { Count: > 0 })
        {
            throw new DomainException("El Walkover no admite carga manual de sets.");
        }

        var ganoP1 = ganadorDeclaradoId.Value == pareja1Id;
        var gamesSet = formato == TipoFormatoCategoria.Escuelita4Games ? 4 : 6;
        var g1 = ganoP1 ? gamesSet : 0;
        var g2 = ganoP1 ? 0 : gamesSet;

        var adminSets = new List<SetInput>
        {
            new(1, g1, g2),
            new(2, g1, g2)
        };

        return new ResultadoMarcador(
            ganadorDeclaradoId.Value,
            ganoP1 ? 2 : 0,
            ganoP1 ? 0 : 2,
            g1 * 2,
            g2 * 2,
            adminSets);
    }

    private static ResultadoMarcador ResolverFinalizado(
        TipoFormatoCategoria formato,
        Guid pareja1Id,
        Guid pareja2Id,
        IReadOnlyList<SetInput>? sets,
        Guid? ganadorDeclaradoId)
    {
        if (sets is null || sets.Count is < 2 or > 3)
        {
            throw new DomainException("Un partido finalizado debe registrar 2 o 3 sets.");
        }

        var ordenados = OrdenarYValidarNumeracion(sets);
        var normalizados = new List<SetInput>(ordenados.Count);
        int setsP1 = 0, setsP2 = 0, gamesP1 = 0, gamesP2 = 0;

        foreach (var set in ordenados)
        {
            if (setsP1 == 2 || setsP2 == 2)
            {
                throw new DomainException("No se puede cargar un tercer set cuando el partido ya se definió 2-0.");
            }

            var (norm, ganadorSet) = ValidarSetCompleto(formato, set);
            normalizados.Add(norm);
            gamesP1 += norm.GamesP1;
            gamesP2 += norm.GamesP2;

            if (ganadorSet == 1)
            {
                setsP1++;
            }
            else
            {
                setsP2++;
            }
        }

        if (setsP1 < 2 && setsP2 < 2)
        {
            throw new DomainException("El partido empatado 1-1 requiere cargar el tercer set.");
        }

        var ganadorId = setsP1 == 2 ? pareja1Id : pareja2Id;
        if (ganadorDeclaradoId.HasValue && ganadorDeclaradoId.Value != ganadorId)
        {
            throw new DomainException("La pareja ganadora declarada no coincide con el marcador de los sets.");
        }

        return new ResultadoMarcador(ganadorId, setsP1, setsP2, gamesP1, gamesP2, normalizados);
    }

    private static ResultadoMarcador ResolverRetiro(
        TipoFormatoCategoria formato,
        Guid pareja1Id,
        Guid pareja2Id,
        IReadOnlyList<SetInput>? sets,
        Guid? ganadorDeclaradoId)
    {
        if (!ganadorDeclaradoId.HasValue)
        {
            throw new DomainException("El Retiro requiere indicar la pareja ganadora.");
        }

        var ganoP1 = ganadorDeclaradoId.Value == pareja1Id;
        if (sets is null || sets.Count == 0)
        {
            return new ResultadoMarcador(
                ganadorDeclaradoId.Value,
                ganoP1 ? 2 : 0,
                ganoP1 ? 0 : 2,
                0,
                0,
                []);
        }

        if (sets.Count > 3)
        {
            throw new DomainException("Un partido no puede tener más de 3 sets.");
        }

        var ordenados = OrdenarYValidarNumeracion(sets);
        var normalizados = new List<SetInput>(ordenados.Count);
        int setsP1 = 0, setsP2 = 0, gamesP1 = 0, gamesP2 = 0;

        for (var i = 0; i < ordenados.Count; i++)
        {
            var set = ordenados[i];
            var esUltimo = i == ordenados.Count - 1;

            if (setsP1 == 2 || setsP2 == 2)
            {
                throw new DomainException("No puede haber un set adicional después de un marcador 2-0.");
            }

            if (!esUltimo)
            {
                var (norm, ganadorSet) = ValidarSetCompleto(formato, set);
                normalizados.Add(norm);
                gamesP1 += norm.GamesP1;
                gamesP2 += norm.GamesP2;
                if (ganadorSet == 1) setsP1++; else setsP2++;
                continue;
            }

            if (EsSetCompletoValido(formato, set, out var ultimoCompleto, out var ganadorUltimo))
            {
                if (ganadorUltimo == 1) setsP1++; else setsP2++;
                if (setsP1 == 2 || setsP2 == 2)
                {
                    throw new DomainException("Un partido con todos los sets completados hasta 2 sets ganados debe ser Finalizado, no Retiro.");
                }

                normalizados.Add(ultimoCompleto);
                gamesP1 += ultimoCompleto.GamesP1;
                gamesP2 += ultimoCompleto.GamesP2;
            }
            else
            {
                var ultimoIncompleto = ValidarSetIncompleto(formato, set);
                normalizados.Add(ultimoIncompleto);
                gamesP1 += ultimoIncompleto.GamesP1;
                gamesP2 += ultimoIncompleto.GamesP2;
            }
        }

        var setsPerdedor = ganoP1 ? setsP2 : setsP1;
        return new ResultadoMarcador(
            ganadorDeclaradoId.Value,
            ganoP1 ? 2 : setsPerdedor,
            ganoP1 ? setsPerdedor : 2,
            gamesP1,
            gamesP2,
            normalizados);
    }

    private static List<SetInput> OrdenarYValidarNumeracion(IReadOnlyList<SetInput> sets)
    {
        var ordenados = sets.OrderBy(s => s.NumeroSet).ToList();
        for (var i = 0; i < ordenados.Count; i++)
        {
            if (ordenados[i].NumeroSet != i + 1)
            {
                throw new DomainException("Los sets deben numerarse de forma consecutiva comenzando en 1.");
            }
        }

        return ordenados;
    }

    private static bool EsSetCompletoValido(
        TipoFormatoCategoria formato,
        SetInput set,
        out SetInput normalizado,
        out int ganador)
    {
        try
        {
            (normalizado, ganador) = ValidarSetCompleto(formato, set);
            return true;
        }
        catch (DomainException)
        {
            normalizado = set;
            ganador = 0;
            return false;
        }
    }

    private static (SetInput Normalizado, int Ganador) ValidarSetCompleto(
        TipoFormatoCategoria formato,
        SetInput set)
    {
        if (set.GamesP1 < 0 || set.GamesP2 < 0)
        {
            throw new DomainException("Los games no pueden ser negativos.");
        }

        if (formato == TipoFormatoCategoria.Escuelita4Games && set.NumeroSet == 3)
        {
            if (!set.EsSuperTiebreak)
            {
                throw new DomainException("El tercer set en Escuelita debe ser SuperTiebreak.");
            }

            return ValidarSuperTiebreakCompleto(set);
        }

        if (set.EsSuperTiebreak)
        {
            throw new DomainException("El SuperTiebreak solo aplica al tercer set de Escuelita.");
        }

        var meta = formato == TipoFormatoCategoria.Escuelita4Games ? 4 : 6;
        return ValidarSetNormalCompleto(set, meta);
    }

    private static (SetInput Normalizado, int Ganador) ValidarSetNormalCompleto(SetInput set, int meta)
    {
        var g1 = set.GamesP1;
        var g2 = set.GamesP2;
        if (g1 == g2)
        {
            throw new DomainException("Un set completo no puede terminar empatado.");
        }

        var ganoP1 = g1 > g2;
        var max = Math.Max(g1, g2);
        var min = Math.Min(g1, g2);

        if (meta == 4)
        {
            var sinTb = max == 4 && min <= 2;
            var conTb = max == 4 && min == 3;
            return ValidarCierreSet(set, sinTb, conTb, ganoP1);
        }

        var sinTbComp = (max == 6 && min <= 4) || (max == 7 && min == 5);
        var conTbComp = max == 7 && min == 6;
        return ValidarCierreSet(set, sinTbComp, conTbComp, ganoP1);
    }

    private static (SetInput Normalizado, int Ganador) ValidarCierreSet(
        SetInput set,
        bool sinTiebreak,
        bool conTiebreak,
        bool ganoP1)
    {
        if (sinTiebreak)
        {
            if (set.TiebreakP1.HasValue || set.TiebreakP2.HasValue)
            {
                throw new DomainException("Este marcador no corresponde a un tiebreak.");
            }

            return (set with { EsSuperTiebreak = false }, ganoP1 ? 1 : 2);
        }

        if (conTiebreak)
        {
            ValidarPuntosTiebreak(set.TiebreakP1, set.TiebreakP2, 7, ganoP1);
            return (set with { EsSuperTiebreak = false }, ganoP1 ? 1 : 2);
        }

        throw new DomainException($"Marcador de set inválido: {set.GamesP1}-{set.GamesP2}.");
    }

    private static (SetInput Normalizado, int Ganador) ValidarSuperTiebreakCompleto(SetInput set)
    {
        if (!set.TiebreakP1.HasValue || !set.TiebreakP2.HasValue)
        {
            throw new DomainException("El SuperTiebreak requiere los puntos de ambas parejas.");
        }

        var p1 = set.TiebreakP1.Value;
        var p2 = set.TiebreakP2.Value;
        if (p1 == p2)
        {
            throw new DomainException("El SuperTiebreak no puede terminar empatado.");
        }

        var ganoP1 = p1 > p2;
        ValidarPuntosTiebreak(p1, p2, 10, ganoP1);

        var gamesValidos = (set.GamesP1 == 0 && set.GamesP2 == 0)
            || (ganoP1 && set.GamesP1 == 1 && set.GamesP2 == 0)
            || (!ganoP1 && set.GamesP1 == 0 && set.GamesP2 == 1);

        if (!gamesValidos)
        {
            throw new DomainException("En SuperTiebreak los games deben ser 1-0 (o 0-0 previo a normalizar) a favor del ganador.");
        }

        var norm = set with
        {
            GamesP1 = ganoP1 ? 1 : 0,
            GamesP2 = ganoP1 ? 0 : 1,
            EsSuperTiebreak = true
        };

        return (norm, ganoP1 ? 1 : 2);
    }

    private static void ValidarPuntosTiebreak(int? tb1, int? tb2, int minimoGanador, bool ganoP1)
    {
        if (!tb1.HasValue || !tb2.HasValue)
        {
            throw new DomainException("El tiebreak requiere registrar los puntos de ambas parejas.");
        }

        var p1 = tb1.Value;
        var p2 = tb2.Value;
        if (p1 < 0 || p2 < 0)
        {
            throw new DomainException("Los puntos del tiebreak no pueden ser negativos.");
        }

        if (p1 == p2 || (ganoP1 && p1 < p2) || (!ganoP1 && p2 < p1))
        {
            throw new DomainException("El ganador del tiebreak no coincide con el ganador del set.");
        }

        var max = Math.Max(p1, p2);
        var min = Math.Min(p1, p2);
        var diff = max - min;

        if (max < minimoGanador || diff < 2 || (max > minimoGanador && diff != 2))
        {
            throw new DomainException(
                $"El tiebreak debe cerrar al menos a {minimoGanador} puntos con diferencia exacta de 2 al superar {minimoGanador}.");
        }
    }

    private static SetInput ValidarSetIncompleto(TipoFormatoCategoria formato, SetInput set)
    {
        if (set.GamesP1 < 0 || set.GamesP2 < 0)
        {
            throw new DomainException("Los games no pueden ser negativos.");
        }

        if (set.TiebreakP1.HasValue != set.TiebreakP2.HasValue)
        {
            throw new DomainException("El tiebreak incompleto debe indicar ambos puntajes o ninguno.");
        }

        if (formato == TipoFormatoCategoria.Escuelita4Games && set.NumeroSet == 3)
        {
            if (!set.EsSuperTiebreak)
            {
                throw new DomainException("El tercer set en Escuelita debe ser SuperTiebreak.");
            }

            if (set.GamesP1 != 0 || set.GamesP2 != 0)
            {
                throw new DomainException("Un SuperTiebreak incompleto no suma games.");
            }

            if (set.TiebreakP1.HasValue && set.TiebreakP2.HasValue)
            {
                ValidarTiebreakEnCurso(set.TiebreakP1.Value, set.TiebreakP2.Value, 10);
            }

            return set;
        }

        if (set.EsSuperTiebreak)
        {
            throw new DomainException("El SuperTiebreak solo aplica al tercer set de Escuelita.");
        }

        var tope = formato == TipoFormatoCategoria.Escuelita4Games ? 3 : 6;
        if (set.GamesP1 > tope || set.GamesP2 > tope)
        {
            throw new DomainException("El marcador parcial excede los games válidos para un set en curso.");
        }

        if (set.TiebreakP1.HasValue && set.TiebreakP2.HasValue)
        {
            if (set.GamesP1 != tope || set.GamesP2 != tope)
            {
                throw new DomainException($"Solo puede haber tiebreak en curso cuando están {tope}-{tope}.");
            }

            ValidarTiebreakEnCurso(set.TiebreakP1.Value, set.TiebreakP2.Value, 7);
        }

        return set;
    }

    private static void ValidarTiebreakEnCurso(int p1, int p2, int minimoGanador)
    {
        if (p1 < 0 || p2 < 0)
        {
            throw new DomainException("Los puntos del tiebreak no pueden ser negativos.");
        }

        var max = Math.Max(p1, p2);
        var diff = Math.Abs(p1 - p2);
        if (max >= minimoGanador && diff >= 2)
        {
            throw new DomainException("El tiebreak ya había finalizado.");
        }
    }
}
