using Domain.Exceptions;
using Domain.Services.Models;

namespace Domain.Services;

/// <summary>
/// Distribuye parejas en zonas balanceadas evitando cruces de la misma escuelita y genera fixture round-robin.
/// </summary>
public sealed class ArmadoZonasService
{
    public IReadOnlyList<ZonaArmada> Armar(
        IReadOnlyList<ParejaZonaInput> parejas,
        int? cantidadZonas = null)
    {
        ValidarParejas(parejas);

        var totalParejas = parejas.Count;
        var k = cantidadZonas ?? Math.Max(1, totalParejas / 3);
        if (k < 1 || k > totalParejas / 2)
        {
            throw new DomainException("Cada zona debe tener al menos 2 parejas.");
        }

        var baseSize = totalParejas / k;
        var extra = totalParejas % k;
        var capacidades = Enumerable.Range(0, k)
            .Select(i => baseSize + (i < extra ? 1 : 0))
            .ToArray();

        var zonasBuckets = Enumerable.Range(0, k)
            .Select(_ => new List<ParejaZonaInput>())
            .ToArray();

        var ordenadas = parejas
            .OrderBy(p => p.Escuelita1Id)
            .ThenBy(p => p.Escuelita2Id)
            .ThenBy(p => p.ParejaId)
            .ToList();

        foreach (var pareja in ordenadas)
        {
            var mejorZonaIdx = -1;
            var menorCoincidencias = int.MaxValue;
            var menorCantidad = int.MaxValue;

            for (var i = 0; i < k; i++)
            {
                if (zonasBuckets[i].Count >= capacidades[i])
                {
                    continue;
                }

                var coincidencias = ContarCoincidenciasEscuelita(zonasBuckets[i], pareja);
                var cantidadActual = zonasBuckets[i].Count;

                if (coincidencias < menorCoincidencias ||
                    (coincidencias == menorCoincidencias && cantidadActual < menorCantidad))
                {
                    menorCoincidencias = coincidencias;
                    menorCantidad = cantidadActual;
                    mejorZonaIdx = i;
                }
            }

            zonasBuckets[mejorZonaIdx].Add(pareja);
        }

        var resultado = new List<ZonaArmada>(k);
        for (var i = 0; i < k; i++)
        {
            var ids = zonasBuckets[i].Select(p => p.ParejaId).ToList();
            var cruces = GenerarCruces(ids);
            resultado.Add(new ZonaArmada(FormatearNombreZona(i), ids, cruces));
        }

        return resultado;
    }

    public IReadOnlyList<CruceZona> GenerarCruces(IReadOnlyList<Guid> parejasIds)
    {
        if (parejasIds is null || parejasIds.Count < 2)
        {
            throw new DomainException("Una zona debe tener al menos 2 parejas para generar cruces.");
        }

        var unicas = new HashSet<Guid>();
        foreach (var id in parejasIds)
        {
            if (id == Guid.Empty || !unicas.Add(id))
            {
                throw new DomainException("Las parejas de la zona deben ser válidas y únicas.");
            }
        }

        var participantes = new List<Guid>(parejasIds);
        if (participantes.Count % 2 != 0)
        {
            participantes.Add(Guid.Empty);
        }

        var total = participantes.Count;
        var rondas = total - 1;
        var mitad = total / 2;
        var cruces = new List<CruceZona>(parejasIds.Count * (parejasIds.Count - 1) / 2);

        for (var ronda = 1; ronda <= rondas; ronda++)
        {
            for (var i = 0; i < mitad; i++)
            {
                var p1 = participantes[i];
                var p2 = participantes[total - 1 - i];
                if (p1 == Guid.Empty || p2 == Guid.Empty)
                {
                    continue;
                }

                cruces.Add(new CruceZona(p1, p2, ronda));
            }

            // Rota manteniendo fijo participantes[0] (algoritmo de círculo / Berger).
            var ultimo = participantes[total - 1];
            for (var i = total - 1; i > 1; i--)
            {
                participantes[i] = participantes[i - 1];
            }

            participantes[1] = ultimo;
        }

        return cruces;
    }

    private static void ValidarParejas(IReadOnlyList<ParejaZonaInput> parejas)
    {
        if (parejas is null || parejas.Count < 2)
        {
            throw new DomainException("Se requieren al menos 2 parejas para armar zonas.");
        }

        var ids = new HashSet<Guid>();
        foreach (var p in parejas)
        {
            if (p.ParejaId == Guid.Empty || !ids.Add(p.ParejaId))
            {
                throw new DomainException("Todas las parejas deben tener un identificador válido y único.");
            }

            if (p.Escuelita1Id == Guid.Empty || p.Escuelita2Id == Guid.Empty)
            {
                throw new DomainException("Las escuelitas de la pareja son obligatorias.");
            }
        }
    }

    private static int ContarCoincidenciasEscuelita(
        List<ParejaZonaInput> existentes,
        ParejaZonaInput candidata)
    {
        var count = 0;
        foreach (var e in existentes)
        {
            if (e.Escuelita1Id == candidata.Escuelita1Id ||
                e.Escuelita1Id == candidata.Escuelita2Id ||
                e.Escuelita2Id == candidata.Escuelita1Id ||
                e.Escuelita2Id == candidata.Escuelita2Id)
            {
                count++;
            }
        }

        return count;
    }

    private static string FormatearNombreZona(int index)
    {
        var letras = string.Empty;
        var n = index;
        do
        {
            letras = (char)('A' + (n % 26)) + letras;
            n = (n / 26) - 1;
        }
        while (n >= 0);

        return $"Zona {letras}";
    }
}
