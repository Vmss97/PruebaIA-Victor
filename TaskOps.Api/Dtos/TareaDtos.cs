
using TaskOps.Api.Models;

namespace TaskOps.Api.Dtos;

public record CrearTareaDto(string Titulo, string? Descripcion, int Prioridad, EstadoTarea Estado);
public record ActualizarTareaDto(string? Descripcion, int Prioridad, EstadoTarea Estado);
public record TareaDto(Guid Id, string Titulo, string? Descripcion, int Prioridad, EstadoTarea Estado, DateTime CreadaEn);
