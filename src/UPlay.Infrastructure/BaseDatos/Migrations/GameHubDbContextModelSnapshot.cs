using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

#nullable disable

namespace UPlay.Infrastructure.BaseDatos.Migrations;

/// <summary>Instantánea del modelo v1 vacío para futuras migraciones de los módulos.</summary>
[DbContext(typeof(GameHubDbContext))]
partial class GameHubDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        // Modelo v1 vacío: sin entidades de negocio (plan.md §5.3).
    }
}
