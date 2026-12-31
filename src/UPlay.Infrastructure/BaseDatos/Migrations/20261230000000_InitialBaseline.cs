using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UPlay.Infrastructure.BaseDatos.Migrations;

/// <summary>
/// Línea base v1 vacía de producción (plan.md §5.3 y §5.5.1). No crea tablas de negocio: fija
/// <c>PRAGMA application_id</c> (GHUB) y <c>PRAGMA user_version = 1</c>; EF Core crea y registra
/// <c>__EFMigrationsHistory</c>.
/// </summary>
[DbContext(typeof(GameHubDbContext))]
[Migration("20261230000000_InitialBaseline")]
public partial class InitialBaseline : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("PRAGMA application_id = 1195922754;");
        migrationBuilder.Sql("PRAGMA user_version = 1;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("PRAGMA user_version = 0;");
        migrationBuilder.Sql("PRAGMA application_id = 0;");
    }
}
