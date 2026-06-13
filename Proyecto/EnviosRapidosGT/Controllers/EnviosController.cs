using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EnviosRapidosGT.Data;
using EnviosRapidosGT.DTOs;
using EnviosRapidosGT.Models;
using EnviosRapidosGT.Services;

namespace EnviosRapidosGT.Controllers;

[ApiController]
[Route("api/envios")]
public class EnviosController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TarifaService _tarifas;
    private readonly CodigoRastreoService _codigos;
    private readonly EstadoService _estados;

    public EnviosController(AppDbContext db, TarifaService tarifas,
                             CodigoRastreoService codigos, EstadoService estados)
    {
        _db      = db;
        _tarifas = tarifas;
        _codigos = codigos;
        _estados = estados;
    }

    // ─── HU-01: Registrar nuevo envio ──────────────────────────────────────────
    // POST /api/envios
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearEnvioRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Remitente))
            return BadRequest(ApiResponse<string>.Error("El remitente es requerido."));
        if (string.IsNullOrWhiteSpace(req.Destinatario))
            return BadRequest(ApiResponse<string>.Error("El destinatario es requerido."));
        if (string.IsNullOrWhiteSpace(req.Direccion))
            return BadRequest(ApiResponse<string>.Error("La direccion es requerida."));
        if (req.Peso <= 0)
            return BadRequest(ApiResponse<string>.Error("El peso debe ser mayor a 0."));

        // HU-07: Validar NIT
        bool nitValido = _tarifas.ValidarNit(req.Nit);

        // HU-02: Calcular tarifa
        decimal tarifaBase  = _tarifas.CalcularTarifaBase(req.Peso);
        decimal tarifaFinal = _tarifas.AplicarDescuento(tarifaBase, nitValido);

        // HU-03: Generar codigo de rastreo
        string codigo = _codigos.GenerarCodigo();

        var envio = new Envio
        {
            CodigoRastreo = codigo,
            Remitente     = req.Remitente.Trim(),
            Destinatario  = req.Destinatario.Trim(),
            Direccion     = req.Direccion.Trim(),
            Peso          = req.Peso,
            Nit           = req.Nit?.Trim(),
            NitValido     = nitValido,
            TarifaBase    = tarifaBase,
            TarifaFinal   = tarifaFinal,
            Estado        = EstadoEnvio.Registrado,
            FechaRegistro = DateTime.UtcNow
        };

        _db.Envios.Add(envio);
        await _db.SaveChangesAsync();

        // HU-06: Registrar en historial el estado inicial
        await _estados.RegistrarHistorial(envio, EstadoEnvio.Registrado,
            "Oficina de Registro", "Envio registrado en el sistema");

        var response = MapearEnvio(envio);
        return CreatedAtAction(nameof(ObtenerPorCodigo),
            new { codigo = envio.CodigoRastreo },
            ApiResponse<EnvioResponse>.Ok(response,
                $"Envio registrado. Codigo: {codigo}" +
                (nitValido ? $" | Descuento aplicado: Q{tarifaBase - tarifaFinal:F2}" : "")));
    }

    // ─── HU-04: Consultar estado de un envio ───────────────────────────────────
    // GET /api/envios/{codigo}
    [HttpGet("{codigo}")]
    public async Task<IActionResult> ObtenerPorCodigo(string codigo)
    {
        var envio = await _db.Envios
            .Include(e => e.Historial.OrderBy(h => h.Timestamp))
            .FirstOrDefaultAsync(e => e.CodigoRastreo == codigo.ToUpper());

        if (envio is null)
            return NotFound(ApiResponse<string>.Error($"No se encontro el envio con codigo '{codigo}'."));

        return Ok(ApiResponse<EnvioResponse>.Ok(MapearEnvio(envio)));
    }

    // ─── HU-10: Buscar envios por filtros ──────────────────────────────────────
    // GET /api/envios?buscar=&estado=&desde=&hasta=&pagina=&cantidad=
    [HttpGet]
    public async Task<IActionResult> Buscar(
        [FromQuery] string? buscar,
        [FromQuery] string? estado,
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        [FromQuery] int pagina = 1,
        [FromQuery] int cantidad = 10)
    {
        var query = _db.Envios.Include(e => e.Historial).AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var b = buscar.ToLower();
            query = query.Where(e =>
                e.CodigoRastreo.ToLower().Contains(b) ||
                e.Remitente.ToLower().Contains(b) ||
                e.Destinatario.ToLower().Contains(b));
        }

        if (!string.IsNullOrWhiteSpace(estado) &&
            Enum.TryParse<EstadoEnvio>(estado, true, out var estadoEnum))
            query = query.Where(e => e.Estado == estadoEnum);

        if (desde.HasValue) query = query.Where(e => e.FechaRegistro >= desde.Value);
        if (hasta.HasValue) query = query.Where(e => e.FechaRegistro <= hasta.Value);

        var total = await query.CountAsync();
        var envios = await query
            .OrderByDescending(e => e.FechaRegistro)
            .Skip((pagina - 1) * cantidad)
            .Take(cantidad)
            .ToListAsync();

        return Ok(new
        {
            Exito   = true,
            Total   = total,
            Pagina  = pagina,
            Cantidad = cantidad,
            Data    = envios.Select(MapearEnvio)
        });
    }

    // ─── HU-05: Actualizar estado con flujo controlado ─────────────────────────
    // PUT /api/envios/{codigo}/estado
    [HttpPut("{codigo}/estado")]
    public async Task<IActionResult> ActualizarEstado(
        string codigo, [FromBody] ActualizarEstadoRequest req)
    {
        var envio = await _db.Envios.FirstOrDefaultAsync(e => e.CodigoRastreo == codigo.ToUpper());
        if (envio is null)
            return NotFound(ApiResponse<string>.Error($"Envio '{codigo}' no encontrado."));

        if (_estados.EsEstadoFinal(envio.Estado))
            return BadRequest(ApiResponse<string>.Error(
                $"El envio ya esta en estado final '{envio.Estado}'. No se permiten mas cambios."));

        if (!Enum.TryParse<EstadoEnvio>(req.NuevoEstado, true, out var nuevoEstado))
            return BadRequest(ApiResponse<string>.Error(
                $"Estado '{req.NuevoEstado}' no valido. Estados: Registrado, EnTransito, EnReparto, Entregado, EnDevolucion, Devuelto"));

        if (!_estados.EsTransicionValida(envio.Estado, nuevoEstado))
            return BadRequest(ApiResponse<string>.Error(
                $"Transicion no permitida: '{envio.Estado}' -> '{nuevoEstado}'. " +
                $"Revise el flujo de estados definido."));

        var estadoAnterior = envio.Estado;
        envio.Estado = nuevoEstado;
        await _db.SaveChangesAsync();

        await _estados.RegistrarHistorial(envio, estadoAnterior,
            req.Ubicacion ?? "Oficina Central", req.Notas);

        return Ok(ApiResponse<EnvioResponse>.Ok(MapearEnvio(envio),
            $"Estado actualizado: '{estadoAnterior}' -> '{nuevoEstado}'"));
    }

    // ─── HU-06: Ver historial de un envio ──────────────────────────────────────
    // GET /api/envios/{codigo}/historial
    [HttpGet("{codigo}/historial")]
    public async Task<IActionResult> ObtenerHistorial(string codigo)
    {
        var envio = await _db.Envios
            .Include(e => e.Historial.OrderBy(h => h.Timestamp))
            .FirstOrDefaultAsync(e => e.CodigoRastreo == codigo.ToUpper());

        if (envio is null)
            return NotFound(ApiResponse<string>.Error($"Envio '{codigo}' no encontrado."));

        var historial = envio.Historial.Select(h => new HistorialResponse
        {
            Id             = h.Id,
            CodigoRastreo  = h.CodigoRastreo,
            EstadoAnterior = h.EstadoAnterior.ToString(),
            EstadoNuevo    = h.EstadoNuevo.ToString(),
            Ubicacion      = h.Ubicacion,
            Notas          = h.Notas,
            Timestamp      = h.Timestamp
        }).ToList();

        return Ok(ApiResponse<List<HistorialResponse>>.Ok(historial));
    }

    // ─── HU-08: Registrar intento fallido ──────────────────────────────────────
    // POST /api/envios/{codigo}/intento-fallido
    [HttpPost("{codigo}/intento-fallido")]
    public async Task<IActionResult> RegistrarIntentoFallido(string codigo, [FromBody] ActualizarEstadoRequest? req)
    {
        var envio = await _db.Envios.FirstOrDefaultAsync(e => e.CodigoRastreo == codigo.ToUpper());
        if (envio is null)
            return NotFound(ApiResponse<string>.Error($"Envio '{codigo}' no encontrado."));

        if (_estados.EsEstadoFinal(envio.Estado))
            return BadRequest(ApiResponse<string>.Error("El envio ya esta en estado final."));

        if (envio.Estado != EstadoEnvio.EnReparto)
            return BadRequest(ApiResponse<string>.Error(
                "Solo se pueden registrar intentos fallidos cuando el envio esta en estado 'EnReparto'."));

        var (devuelto, intentosRestantes) = await _estados.RegistrarIntentoFallido(envio);

        var mensaje = devuelto
            ? "3 intentos fallidos. Envio cambiado automaticamente a EnDevolucion."
            : $"Intento fallido registrado. Intentos restantes antes de devolucion: {intentosRestantes}";

        return Ok(ApiResponse<EnvioResponse>.Ok(MapearEnvio(envio), mensaje));
    }

    // ─── Mapper privado ────────────────────────────────────────────────────────
    private EnvioResponse MapearEnvio(Envio envio) => new()
    {
        Id               = envio.Id,
        CodigoRastreo    = envio.CodigoRastreo,
        Remitente        = envio.Remitente,
        Destinatario     = envio.Destinatario,
        Direccion        = envio.Direccion,
        Peso             = envio.Peso,
        Nit              = envio.Nit,
        NitValido        = envio.NitValido,
        TarifaBase       = envio.TarifaBase,
        TarifaFinal      = envio.TarifaFinal,
        DescuentoAplicado = envio.NitValido,
        MontoAhorrado    = envio.TarifaBase - envio.TarifaFinal,
        Estado           = envio.Estado.ToString(),
        IntentosFallidos = envio.IntentosFallidos,
        IntentosRestantes = Math.Max(0, 3 - envio.IntentosFallidos),
        FechaRegistro    = envio.FechaRegistro,
        Historial        = envio.Historial.Select(h => new HistorialResponse
        {
            Id             = h.Id,
            CodigoRastreo  = h.CodigoRastreo,
            EstadoAnterior = h.EstadoAnterior.ToString(),
            EstadoNuevo    = h.EstadoNuevo.ToString(),
            Ubicacion      = h.Ubicacion,
            Notas          = h.Notas,
            Timestamp      = h.Timestamp
        }).ToList()
    };
}
