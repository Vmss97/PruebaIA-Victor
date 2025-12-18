
using Microsoft.EntityFrameworkCore;
using TaskOps.Api.Models;

namespace TaskOps.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Tarea> Tareas => Set<Tarea>();
}
