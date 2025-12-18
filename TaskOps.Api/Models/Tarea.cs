
namespace TaskOps.Api.Models;

public enum EstadoTarea
{
    Pendiente,
    EnProgreso,
    Resuelta
}

public class Tarea
{
    public Guid Id { get; set; }
    public required string Titulo { get; set; }
    public string? Descripcion { get; set; }
    public int Prioridad { get; set; } 
    public EstadoTarea Estado { get; set; }
    public DateTime CreadaEn { get; set; }
}
