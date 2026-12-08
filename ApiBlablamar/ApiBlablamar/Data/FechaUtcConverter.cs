using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ApiBlablamar.Data
{
    // Todas las fechas de la BBDD están en UTC, pero la columna datetime no guarda la zona.
    // Al LEER, este conversor las marca como UTC (DateTimeKind.Utc), y así el JSON
    // sale con la "Z" final (2026-12-28T15:30:00Z) y Angular las convierte bien a hora local.
    // Al ESCRIBIR no cambia nada: la API ya guarda siempre en UTC (ToUniversalTime / UtcNow).
    public class FechaUtcConverter : ValueConverter<DateTime, DateTime>
    {
        public FechaUtcConverter()
            : base(
                fecha => fecha,                                           // C# -> BBDD
                fecha => DateTime.SpecifyKind(fecha, DateTimeKind.Utc))   // BBDD -> C#
        {
        }
    }
}
