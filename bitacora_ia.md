# Bitácora de IA - TaskOps

## Herramienta Usada
Gemini (Agentic AI)

## Prompts Principales
1. "Genera una estructura de solución en .NET 8 con dos proyectos: TaskOps.Api (Minimal API) y TaskOps.Tests (xUnit)."
2. "Crea el modelo de dominio Tarea y sus DTOs correspondientes usando records."
3. "Implementa el DbContext usando InMemory database framework."
4. "Configura los endpoints de la API Minimal en Program.cs incluyendo validaciones y Swagger."
5. "Genera pruebas de integración usando WebApplicationFactory para cubrir los casos de uso principales (Health, CRUD)."
6. "Corrige los errores de compilación relacionados con versiones de .NET y configuración de JSON en las pruebas."

## Qué generó la IA (Resumen)
La IA generó la estructura completa del proyecto `TaskOps`, incluyendo:
- Configuración de la solución y proyectos .csproj.
- Código fuente para `Tarea`, `AppDbContext` y `Program.cs` con todos los endpoints requeridos.
- Configuración de Swagger y Entity Framework Core In-Memory.
- Clase de pruebas de integración `IntegrationTests.cs` cubriendo los escenarios solicitados.

## Qué corregí yo y por qué
1. **Downgrade de .NET 9 a .NET 8**: La herramienta creó por defecto proyectos en .NET 9 (versión más reciente instalada), pero el requerimiento explícito era .NET 8. Tuve que modificar manualmente los archivos `.csproj` y ajustar las versiones de los paquetes NuGet.
2. **Eliminación de `EnableAnnotations`**: El código generado para Swagger incluía `c.EnableAnnotations()`, lo cual causaba un error de compilación porque no se había añadido el paquete `Swashbuckle.AspNetCore.Annotations`. Lo eliminé ya que `.WithTags()` era suficiente para el requerimiento de agrupación.
3. **Configuración de JSON en Pruebas**: Las pruebas fallaban inicialmente porque el cliente de prueba no estaba configurado para deserializar los Enums como strings (la API los devolvía como strings). Agregué `JsonSerializerOptions` con `JsonStringEnumConverter` en `IntegrationTests.cs` para alinear el cliente con la configuración del servidor.
4. **Corrección de Sintaxis en Tests**: Hubo un error de sintaxis (falta de definición de clase) al editar el archivo de pruebas, el cual corregí reinsertando la definición de la clase `IntegrationTests`.

## Actualización: Nuevas Funcionalidades
1.  **Herramienta**: Gemini (Agentic AI).
2.  **Prompts principales**:
    *   "Agrega un endpoint GET /api/tareas/resumen que retorne un conteo por estado de las tareas."
    *   "También a los listado agrega paginación (page, pageSize)..."
    *   "middleware simple que agregue X-Request-Id a la respuesta"
3.  **Qué generó la IA**:
    *   Código en `Program.cs`: Middleware `X-Request-Id` antes de Swagger, endpoint `/resumen` con agrupación por estado, y lógica de paginación en `GET /api/tareas`.
    *   Actualización de `IntegrationTests.cs`: Nuevas pruebas para cubrir paginación, middleware y resumen.
4.  **Qué corregí yo y por qué**:
    *   **Aislamiento de Tests**: Implementé una limpieza explícita de la base de datos `Context.Tareas` en el constructor de las pruebas. Al usar `InMemory`, los datos persistían entre tests causando fallos aleatorios.
    *   **Referencia de Namespaces**: Las pruebas fallaban con `CS0246` al no encontrar `AppDbContext`. Esto se debía a una colisión o falta de resolución de namespaces. Lo corregí cualificando completamente `TaskOps.Api.Data.AppDbContext` y ajustando el uso de `Microsoft.Extensions.DependencyInjection`.
    *   **Validación de Datos en Tests**: Un test fallaba porque usé títulos de tarea muy cortos ("T1"), violando la regla de validación de la API (mínimo 3 caracteres). Corregí los datos de prueba a valores válidos.
