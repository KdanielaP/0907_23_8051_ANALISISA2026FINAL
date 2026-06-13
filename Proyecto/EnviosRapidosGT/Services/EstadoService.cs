using EnviosRapidosGT.Data;
using EnviosRapidosGT.Models;

namespace EnviosRapidosGT.Services;

public class EstadoService
{
    private readonly AppDbContext _db;

    // HU-05: Transiciones validas del flujo
    private static readonly Dictionary<EstadoEnvio, List<EstadoEnvio>> _transicionesValidas = new()
    {
        [EstadoEnvio.Registrado]    = [EstadoEnvio.EnTransito],
        [EstadoEnvio.EnTransito]    = [EstadoEnvio.EnReparto],
        [EstadoEnvio.EnReparto]     = [EstadoEnvio.Entregado, EstadoEnvio.EnDevolucion],
        [EstadoEnvio.EnDevolucion]  = [EstadoEnvio.Devuelto],
        [EstadoEnvio.Entregado]     = [],   // Estado final
        [EstadoEnvio.Devuelto]      = []    // Estado final
    };

    public EstadoService(AppDbContext db)
    {
        _db = db;
    }

    public bool EsTransicionValida(EstadoEnvio actual, EstadoEnvio nuevo)
    {
        return _transicionesValidas.TryGetValue(actual, out var permitidos)
               && permitidos.Contains(nuevo);
    }

    public bool EsEstadoFinal(EstadoEnvio estado)
    {
        return estado == EstadoEnvio.Entregado || estado == EstadoEnvio.Devuelto;
    }

    // HU-06: Registrar en historial
    public async Task RegistrarHistorial(Envio envio, EstadoEnvio estadoAnterior,
                                          string ubicacion, string? notas = null)
    {
        var registro = new HistorialEstado
        {
            EnvioId       = envio.Id,
            CodigoRastreo = envio.CodigoRastreo,
            EstadoAnterior = estadoAnterior,
            EstadoNuevo   = envio.Estado,
            Ubicacion     = ubicacion,
            Notas         = notas,
            Timestamp     = DateTime.UtcNow
        };
        _db.Historial.Add(registro);
        await _db.SaveChangesAsync();
    }

    // HU-08: Registrar intento fallido (maximo 3)
    public async Task<(bool Devuelto, int IntentosRestantes)> RegistrarIntentoFallido(Envio envio)
    {
        envio.IntentosFallidos++;

        if (envio.IntentosFallidos >= 3)
        {
            var estadoAnterior = envio.Estado;
            envio.Estado = EstadoEnvio.EnDevolucion;
            await _db.SaveChangesAsync();

            await RegistrarHistorial(envio, estadoAnterior,
                "Sistema Automatico",
                $"3 intentos fallidos - cambio automatico a devolucion");
            return (true, 0);
        }

        await _db.SaveChangesAsync();
        return (false, 3 - envio.IntentosFallidos);
    }
}
