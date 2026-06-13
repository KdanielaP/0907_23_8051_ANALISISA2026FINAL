namespace EnviosRapidosGT.Models;

public class HistorialEstado
{
    public int Id { get; set; }
    public int EnvioId { get; set; }
    public string CodigoRastreo { get; set; } = string.Empty;
    public EstadoEnvio EstadoAnterior { get; set; }
    public EstadoEnvio EstadoNuevo { get; set; }
    public string Ubicacion { get; set; } = string.Empty;    // oficina/bodega
    public string? Notas { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // Navegacion
    public Envio? Envio { get; set; }
}
