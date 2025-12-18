using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using System.Reflection;
using System.Text.Json.Serialization;
using TaskOps.Api.Data;
using TaskOps.Api.Dtos;
using TaskOps.Api.Models;
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("TaskOps.Tests")]

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "TaskOps API", Version = "v1", Description = "API para gestión de tareas" });

});

// DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("TaskOpsDb"));

// Enum serialization
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var app = builder.Build();

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Request-Id", context.TraceIdentifier);
    await next();
});

// Configure the HTTP request pipeline.
app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "TaskOps API v1"));

// Redirect root to swagger
app.MapGet("/", () => Results.Redirect("/swagger"));

var api = app.MapGroup("/api");

// Health
api.MapGet("/health", () => Results.Ok(new { status = "ok" }))
   .WithTags("Health");

// Tareas
var tareas = api.MapGroup("/tareas").WithTags("Tareas");

// GET /api/tareas/resumen
tareas.MapGet("/resumen", async (AppDbContext db) =>
{
    var resumen = await db.Tareas
        .GroupBy(t => t.Estado)
        .Select(g => new { Estado = g.Key, Cantidad = g.Count() })
        .ToDictionaryAsync(g => g.Estado.ToString(), g => g.Cantidad);

    return Results.Ok(resumen);
})
.Produces(StatusCodes.Status200OK);

// POST /api/tareas
tareas.MapPost("/", async (CrearTareaDto dto, AppDbContext db) =>
{
    // Validation
    var errors = new List<string>();
    if (string.IsNullOrWhiteSpace(dto.Titulo) || dto.Titulo.Length < 3 || dto.Titulo.Length > 60)
        errors.Add("El título debe tener entre 3 y 60 caracteres.");
    
    if (dto.Descripcion != null && dto.Descripcion.Length > 200)
        errors.Add("La descripción no puede exceder los 200 caracteres.");

    if (dto.Prioridad < 1 || dto.Prioridad > 5)
        errors.Add("La prioridad debe ser entre 1 y 5.");

    if (!Enum.IsDefined(typeof(EstadoTarea), dto.Estado))
         errors.Add("El estado no es válido.");

    if (errors.Any())
    {
        return Results.BadRequest(new { error = "Datos inválidos", detalles = errors });
    }

    var tarea = new Tarea
    {
        Id = Guid.NewGuid(),
        Titulo = dto.Titulo,
        Descripcion = dto.Descripcion,
        Prioridad = dto.Prioridad,
        Estado = dto.Estado,
        CreadaEn = DateTime.UtcNow
    };

    db.Tareas.Add(tarea);
    await db.SaveChangesAsync();

    var responseDto = new TareaDto(tarea.Id, tarea.Titulo, tarea.Descripcion, tarea.Prioridad, tarea.Estado, tarea.CreadaEn);

    return Results.Created($"/api/tareas/{tarea.Id}", responseDto);
})
.Produces<TareaDto>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest);

// GET /api/tareas/{id}
tareas.MapGet("/{id}", async (Guid id, AppDbContext db) =>
{
    var tarea = await db.Tareas.FindAsync(id);
    if (tarea is null)
        return Results.NotFound(new { detail = "Tarea no encontrada" });

    return Results.Ok(new TareaDto(tarea.Id, tarea.Titulo, tarea.Descripcion, tarea.Prioridad, tarea.Estado, tarea.CreadaEn));
})
.Produces<TareaDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

// GET /api/tareas
tareas.MapGet("/", async (AppDbContext db, int? prioridad, EstadoTarea? estado, string? sort, int? page, int? pageSize) =>
{
    var query = db.Tareas.AsQueryable();

    if (prioridad.HasValue)
        query = query.Where(t => t.Prioridad == prioridad.Value);

    if (estado.HasValue)
        query = query.Where(t => t.Estado == estado.Value);

    if (!string.IsNullOrEmpty(sort))
    {
        query = sort.ToLower() switch
        {
            "prioridad" => query.OrderBy(t => t.Prioridad),
            "fecha" => query.OrderBy(t => t.CreadaEn),
            _ => query
        };
    }

    int pageNumber = page ?? 1;
    int size = pageSize ?? 10;

    var list = await query
        .Skip((pageNumber - 1) * size)
        .Take(size)
        .Select(t => new TareaDto(t.Id, t.Titulo, t.Descripcion, t.Prioridad, t.Estado, t.CreadaEn))
        .ToListAsync();

    return Results.Ok(list);
})
.Produces<IEnumerable<TareaDto>>(StatusCodes.Status200OK);

// PUT /api/tareas/{id}
tareas.MapPut("/{id}", async (Guid id, ActualizarTareaDto dto, AppDbContext db) =>
{
    var tarea = await db.Tareas.FindAsync(id);
    if (tarea is null)
        return Results.NotFound(new { detail = "Tarea no encontrada" });

    // Validation
     var errors = new List<string>();
     if (dto.Descripcion != null && dto.Descripcion.Length > 200)
        errors.Add("La descripción no puede exceder los 200 caracteres.");
    if (dto.Prioridad < 1 || dto.Prioridad > 5)
        errors.Add("La prioridad debe ser entre 1 y 5.");
    if (!Enum.IsDefined(typeof(EstadoTarea), dto.Estado))
         errors.Add("El estado no es válido.");

    if (errors.Any())
        return Results.BadRequest(new { error = "Datos inválidos", detalles = errors });

    tarea.Descripcion = dto.Descripcion;
    tarea.Prioridad = dto.Prioridad;
    tarea.Estado = dto.Estado;

    await db.SaveChangesAsync();

    return Results.Ok(new TareaDto(tarea.Id, tarea.Titulo, tarea.Descripcion, tarea.Prioridad, tarea.Estado, tarea.CreadaEn));
})
.Produces<TareaDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status400BadRequest);

// DELETE /api/tareas/{id}
tareas.MapDelete("/{id}", async (Guid id, AppDbContext db) =>
{
    var tarea = await db.Tareas.FindAsync(id);
    if (tarea is null)
        return Results.NotFound(new { detail = "Tarea no encontrada" });

    db.Tareas.Remove(tarea);
    await db.SaveChangesAsync();

    return Results.NoContent();
})
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status404NotFound);

app.Run();

public partial class Program { }
