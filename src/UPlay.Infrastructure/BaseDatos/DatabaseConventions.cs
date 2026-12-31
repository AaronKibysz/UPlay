using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace UPlay.Infrastructure.BaseDatos;

/// <summary>
/// Convenciones verificables del modelo de GAME HUB (plan.md §5.3, RF-14, CA-19). Se aplican a
/// cualquier <see cref="DbContext"/> de GAME HUB y se comprueban con <see cref="Validate(IModel)"/>.
/// </summary>
public static class DatabaseConventions
{
    private static readonly ValueConverter<DateTimeOffset, DateTime> DateTimeOffsetToUtcConverter = new(
        value => value.UtcDateTime,
        value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)));

    private static readonly ValueConverter<DateTime, DateTime> DateTimeToUtcConverter = new(
        value => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime(),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    /// <summary>Aplica las convenciones comunes al modelo en construcción.</summary>
    public static void Apply(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType is not IMutableEntityType mutableEntityType)
            {
                continue;
            }

            foreach (var property in mutableEntityType.GetProperties())
            {
                if (property.ClrType == typeof(Guid) && property.IsPrimaryKey())
                {
                    property.ValueGenerated = ValueGenerated.Never;
                }

                if (property.ClrType == typeof(DateTimeOffset))
                {
                    property.SetValueConverter(DateTimeOffsetToUtcConverter);
                }
                else if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(DateTimeToUtcConverter);
                }

                if (IsDurationProperty(property))
                {
                    var tableName = entityType.GetTableName() ?? entityType.ClrType.Name;
                    var constraintName = $"CK_{tableName}_{property.Name}_NonNegative";
                    mutableEntityType.AddCheckConstraint(constraintName, $"\"{property.Name}\" >= 0");
                }
            }

            foreach (var foreignKey in mutableEntityType.GetForeignKeys())
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }

    /// <summary>
    /// Comprueba las reglas de la sección 5.3 del plan sobre un modelo ya construido. Devuelve una
    /// lista de infracciones técnicas; vacía si el modelo cumple todas las convenciones.
    /// </summary>
    public static IReadOnlyList<string> Validate(IModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var violations = new List<string>();

        foreach (var entityType in model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName() ?? entityType.ClrType.Name;
            var primaryKey = entityType.FindPrimaryKey();
            if (primaryKey is null || primaryKey.Properties.Count != 1)
            {
                violations.Add($"{tableName}: primary key must be a single Guid property.");
            }
            else
            {
                var keyProperty = primaryKey.Properties[0];
                if (keyProperty.ClrType != typeof(Guid))
                {
                    violations.Add($"{tableName}: primary key '{keyProperty.Name}' must be Guid.");
                }
                else if (keyProperty.ValueGenerated != ValueGenerated.Never)
                {
                    violations.Add($"{tableName}: primary key '{keyProperty.Name}' must use ValueGenerated.Never.");
                }
            }

            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(byte[]))
                {
                    violations.Add($"{tableName}.{property.Name}: binary columns are not allowed.");
                }

                var columnType = property.GetColumnType();
                if (columnType.Contains("BLOB", StringComparison.OrdinalIgnoreCase))
                {
                    violations.Add($"{tableName}.{property.Name}: BLOB column type is not allowed.");
                }

                if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTimeOffset))
                {
                    if (!property.Name.EndsWith("Utc", StringComparison.Ordinal))
                    {
                        violations.Add($"{tableName}.{property.Name}: date/time properties must end with 'Utc'.");
                    }

                    if (property.GetValueConverter() is null)
                    {
                        violations.Add($"{tableName}.{property.Name}: date/time property requires a UTC converter.");
                    }
                }

                if (IsDurationProperty(property))
                {
                    if (!HasNonNegativeCheck(entityType, property))
                    {
                        violations.Add($"{tableName}.{property.Name}: duration property requires CHECK (column >= 0).");
                    }
                }
                else if (property.Name.EndsWith("Seconds", StringComparison.Ordinal) &&
                         property.ClrType != typeof(TimeSpan))
                {
                    violations.Add($"{tableName}.{property.Name}: '*Seconds' properties must be int or long.");
                }
                else if (property.Name.EndsWith("Seconds", StringComparison.Ordinal) &&
                         property.ClrType == typeof(TimeSpan))
                {
                    violations.Add($"{tableName}.{property.Name}: durations must not be stored as TimeSpan.");
                }
            }

            foreach (var foreignKey in entityType.GetForeignKeys())
            {
                if (foreignKey.DeleteBehavior != DeleteBehavior.Restrict)
                {
                    violations.Add(
                        $"{tableName}: foreign key to '{foreignKey.PrincipalEntityType.DisplayName()}' must use DeleteBehavior.Restrict.");
                }
            }

            if (tableName.StartsWith("external_", StringComparison.Ordinal))
            {
                if (!entityType.GetProperties().Any(property => property.Name == "source"))
                {
                    violations.Add($"{tableName}: external stats tables require a 'source' column.");
                }

                if (!entityType.GetProperties().Any(property => property.Name == "retrieved_utc"))
                {
                    violations.Add($"{tableName}: external stats tables require a 'retrieved_utc' column.");
                }
            }
        }

        return violations;
    }

    private static bool IsDurationProperty(IReadOnlyProperty property) =>
        (property.ClrType == typeof(int) || property.ClrType == typeof(long)) &&
        property.Name.EndsWith("Seconds", StringComparison.Ordinal);

    private static bool HasNonNegativeCheck(IEntityType entityType, IProperty property)
    {
        var expectedColumn = $"\"{property.Name}\" >= 0";
        return entityType.GetCheckConstraints().Any(constraint =>
            constraint.Sql.Contains(expectedColumn, StringComparison.OrdinalIgnoreCase));
    }
}
