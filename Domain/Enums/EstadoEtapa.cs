namespace Domain.Enums;

/// <summary>
/// Ciclo de vida operativo de una etapa del circuito.
/// </summary>
public enum EstadoEtapa
{
    Borrador = 1,
    InscripcionAbierta = 2,
    InscripcionCerrada = 3,
    EnCurso = 4,
    Finalizada = 5
}
