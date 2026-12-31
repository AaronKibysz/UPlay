using Microsoft.EntityFrameworkCore;

namespace UPlay.Infrastructure.BaseDatos;

/// <summary>
/// Contexto EF Core 10 de la base de datos local (plan.md §5.3). En producción v1 no contiene
/// entidades de negocio: es la línea base vacía sobre la que migrarán los módulos.
/// </summary>
public sealed class GameHubDbContext : DbContext
{
    public GameHubDbContext(DbContextOptions<GameHubDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);
        DatabaseConventions.Apply(modelBuilder);
    }
}
