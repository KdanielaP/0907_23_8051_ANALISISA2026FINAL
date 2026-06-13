namespace EnviosRapidosGT.Models;

public class Envio
{
    public int Id { get; set; }
    public string CodigoRastreo { get; set; } = string.Empty;   // ENV-YYYYMMDD-XXXX
    public string Remitente { get; set; } = string.Empty;
    public string Destinatario { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public decimal Peso { get; set; }
    public string? Nit { get; set; }
    public bool NitValido { get; set; }
    public decimal TarifaBase { get; set; }
    public decimal TarifaFinal { get; set; }
    public EstadoEnvio Estado { get; set; } = EstadoEnvio.Registrado;
    public int IntentosFallidos { get; set; } = 0;
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    // Navegacion
    public ICollection<HistorialEstado> Historial { get; set; } = new List<HistorialEstado>();
}

public enum EstadoEnvio
{
    Registrado,
    EnTransito,
    EnReparto,
    Entregado,
    EnDevolucion,
    Devuelto
}
