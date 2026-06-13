namespace EnviosRapidosGT.DTOs;

// ─── REQUEST DTOs ──────────────────────────────────────────────────────────────

public class CrearEnvioRequest
{
    public string Remitente { get; set; } = string.Empty;
    public string Destinatario { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public decimal Peso { get; set; }
    public string? Nit { get; set; }
}

public class ActualizarEstadoRequest
{
    public string NuevoEstado { get; set; } = string.Empty;
    public string Ubicacion { get; set; } = "Oficina Central";
    public string? Notas { get; set; }
}

// ─── RESPONSE DTOs ─────────────────────────────────────────────────────────────

public class EnvioResponse
{
    public int Id { get; set; }
    public string CodigoRastreo { get; set; } = string.Empty;
    public string Remitente { get; set; } = string.Empty;
    public string Destinatario { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public decimal Peso { get; set; }
    public string? Nit { get; set; }
    public bool NitValido { get; set; }
    public decimal TarifaBase { get; set; }
    public decimal TarifaFinal { get; set; }
    public bool DescuentoAplicado { get; set; }
    public decimal MontoAhorrado { get; set; }
    public string Estado { get; set; } = string.Empty;
    public int IntentosFallidos { get; set; }
    public int IntentosRestantes { get; set; }
    public DateTime FechaRegistro { get; set; }
    public List<HistorialResponse> Historial { get; set; } = new();
}

public class HistorialResponse
{
    public int Id { get; set; }
    public string CodigoRastreo { get; set; } = string.Empty;
    public string EstadoAnterior { get; set; } = string.Empty;
    public string EstadoNuevo { get; set; } = string.Empty;
    public string Ubicacion { get; set; } = string.Empty;
    public string? Notas { get; set; }
    public DateTime Timestamp { get; set; }
}

public class TarifaResponse
{
    public decimal Peso { get; set; }
    public decimal TarifaBase { get; set; }
    public decimal TarifaConDescuento { get; set; }
    public string Rango { get; set; } = string.Empty;
}

public class ReporteEficienciaResponse
{
    public int TotalEnvios { get; set; }
    public int Entregados { get; set; }
    public int Devueltos { get; set; }
    public int EnProceso { get; set; }
    public double TasaExito { get; set; }
    public double TasaDevolucion { get; set; }
    public double PromedioIntentosFallidos { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
}

public class NitValidacionResponse
{
    public string Nit { get; set; } = string.Empty;
    public bool EsValido { get; set; }
    public string Mensaje { get; set; } = string.Empty;
}

public class ApiResponse<T>
{
    public bool Exito { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public T? Data { get; set; }

    public static ApiResponse<T> Ok(T data, string mensaje = "Operacion exitosa") =>
        new() { Exito = true, Mensaje = mensaje, Data = data };

    public static ApiResponse<T> Error(string mensaje) =>
        new() { Exito = false, Mensaje = mensaje, Data = default };
}
