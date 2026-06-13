using EnviosRapidosGT.Data;

namespace EnviosRapidosGT.Services;

public class CodigoRastreoService
{
    private readonly AppDbContext _db;

    public CodigoRastreoService(AppDbContext db)
    {
        _db = db;
    }

    // HU-03: Generar codigo ENV-YYYYMMDD-XXXX
    public string GenerarCodigo()
    {
        var hoy = DateTime.UtcNow.ToString("yyyyMMdd");
        var prefijo = $"ENV-{hoy}-";

        // Contar envios del dia para secuencial
        var enviosHoy = _db.Envios
            .Where(e => e.CodigoRastreo.StartsWith(prefijo))
            .Count();

        var secuencial = (enviosHoy + 1).ToString("D4");
        return $"{prefijo}{secuencial}";
    }
}
