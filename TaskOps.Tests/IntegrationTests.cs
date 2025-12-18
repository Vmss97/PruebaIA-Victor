
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using TaskOps.Api.Dtos;
using TaskOps.Api.Models;
using Xunit;

namespace TaskOps.Tests;

public class IntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly System.Text.Json.JsonSerializerOptions _jsonOptions;

    public IntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        _jsonOptions = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        _jsonOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());

        var scopeFactory = factory.Services.GetRequiredService<IServiceScopeFactory>();
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskOps.Api.Data.AppDbContext>();
        db.Tareas.RemoveRange(db.Tareas);
        db.SaveChanges();
    }

    [Fact]
    public async Task GetHealth_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/health");
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("ok", content);
    }

    [Fact]
    public async Task CreateTask_Valid_ReturnsCreatedAndId()
    {
        var newTask = new CrearTareaDto("Tarea Test", "Desc", 1, EstadoTarea.Pendiente);
        var response = await _client.PostAsJsonAsync("/api/tareas", newTask, _jsonOptions);
        
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<TareaDto>(_jsonOptions);
        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(newTask.Titulo, result.Titulo);
    }

    [Fact]
    public async Task CreateTask_Invalid_ReturnsBadRequest()
    {
        var newTask = new CrearTareaDto("A", "Desc", 1, EstadoTarea.Pendiente); // Title too short
        var response = await _client.PostAsJsonAsync("/api/tareas", newTask, _jsonOptions);
        
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetTask_NonExistent_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/tareas/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PutTask_Valid_UpdatesAndPersists()
    {
        // 1. Create
        var newTask = new CrearTareaDto("Para Actualizar", "Old Desc", 2, EstadoTarea.Pendiente);
        var createResponse = await _client.PostAsJsonAsync("/api/tareas", newTask, _jsonOptions);
        var created = await createResponse.Content.ReadFromJsonAsync<TareaDto>(_jsonOptions);

        // 2. Update
        var updateDto = new ActualizarTareaDto("New Desc", 3, EstadoTarea.EnProgreso);
        var putResponse = await _client.PutAsJsonAsync($"/api/tareas/{created.Id}", updateDto, _jsonOptions);
        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);

        // 3. Verify
        var getResponse = await _client.GetAsync($"/api/tareas/{created.Id}");
        var updated = await getResponse.Content.ReadFromJsonAsync<TareaDto>(_jsonOptions);
        
        Assert.Equal("New Desc", updated.Descripcion);
        Assert.Equal(3, updated.Prioridad);
        Assert.Equal(EstadoTarea.EnProgreso, updated.Estado);
    }

    [Fact]
    public async Task DeleteTask_RemovesIt()
    {
        // 1. Create
        var newTask = new CrearTareaDto("Para Eliminar", "Desc", 1, EstadoTarea.Pendiente);
        var createResponse = await _client.PostAsJsonAsync("/api/tareas", newTask, _jsonOptions);
        var created = await createResponse.Content.ReadFromJsonAsync<TareaDto>(_jsonOptions);

        // 2. Delete
        var deleteResponse = await _client.DeleteAsync($"/api/tareas/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // 3. Verify Gone
        var getResponse = await _client.GetAsync($"/api/tareas/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Middleware_AddsRequestIdHeader()
    {
        var response = await _client.GetAsync("/api/health");
        Assert.True(response.Headers.Contains("X-Request-Id"));
        var requestId = response.Headers.GetValues("X-Request-Id").FirstOrDefault();
        Assert.False(string.IsNullOrEmpty(requestId));
    }

    [Fact]
    public async Task GetTasks_Pagination_ReturnsCorrectSubset()
    {
        // Create 15 tasks
        for (int i = 0; i < 15; i++)
        {
            var task = new CrearTareaDto($"Task {i}", "Desc", 1, EstadoTarea.Pendiente);
            await _client.PostAsJsonAsync("/api/tareas", task, _jsonOptions);
        }

        // Get page 1, size 10
        var response1 = await _client.GetAsync("/api/tareas?page=1&pageSize=10");
        var list1 = await response1.Content.ReadFromJsonAsync<List<TareaDto>>(_jsonOptions);
        Assert.Equal(10, list1.Count);

        // Get page 2, size 10 (should have 5)
        var response2 = await _client.GetAsync("/api/tareas?page=2&pageSize=10");
        var list2 = await response2.Content.ReadFromJsonAsync<List<TareaDto>>(_jsonOptions);
        Assert.Equal(5, list2.Count);
    }

    [Fact]
    public async Task GetSummary_ReturnsCorrectCounts()
    {
        var t1 = new CrearTareaDto("Task 1", "", 1, EstadoTarea.Pendiente);
        var t2 = new CrearTareaDto("Task 2", "", 1, EstadoTarea.Pendiente);
        var t3 = new CrearTareaDto("Task 3", "", 1, EstadoTarea.EnProgreso);

        await _client.PostAsJsonAsync("/api/tareas", t1, _jsonOptions);
        await _client.PostAsJsonAsync("/api/tareas", t2, _jsonOptions);
        await _client.PostAsJsonAsync("/api/tareas", t3, _jsonOptions);

        var response = await _client.GetAsync("/api/tareas/resumen");
        var summary = await response.Content.ReadFromJsonAsync<Dictionary<string, int>>(_jsonOptions);

        Assert.True(summary.ContainsKey("Pendiente"));
        Assert.True(summary["Pendiente"] >= 2);
        Assert.True(summary.ContainsKey("EnProgreso"));
        Assert.True(summary["EnProgreso"] >= 1);
    }
}
