using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EnviosRapidosGT.Data;
using EnviosRapidosGT.DTOs;
using EnviosRapidosGT.Models;
using EnviosRapidosGT.Services;

namespace EnviosRapidosGT.Controllers;

// ─── HU-02: Consultar tarifas ──────────────────────────────────────────────────
[ApiController]
[Route("api/tarifas")]
public class TarifasController : ControllerBase
{
    private readonly TarifaService _tarifas;

    public TarifasController(TarifaService tarifas)
    {
        _tarifas = tarifas;
    }

    // GET /api/tarifas/{peso}
    [HttpGet("{peso}")]
    public IActionResult ObtenerTarifa(decimal peso)
    {
        if (peso <= 0)
            return BadRequest(ApiResponse<string>.Error("El peso debe ser mayor a 0."));

        var tarifaBase = _tarifas.CalcularTarifaBase(peso);
        var response = new TarifaResponse
        {
            Peso               = peso,
            TarifaBase         = tarifaBase,
            TarifaConDescuento = _tarifas.AplicarDescuento(tarifaBase, true),
            Rango              = _tarifas.ObtenerRango(peso)
        };
        return Ok(ApiResponse<TarifaResponse>.Ok(response));
    }

    // GET /api/tarifas  (lista todas las tarifas)
    [HttpGet]
    public IActionResult ListarTarifas()
    {
        var tarifas = new[]
        {
            new { Rango = "<= 1 kg",        TarifaBase = 25.00m, ConDescuento = 23.75m },
            new { Rango = "1.01 - 5 kg",    TarifaBase = 45.00m, ConDescuento = 42.75m },
            new { Rango = "5.01 - 10 kg",   TarifaBase = 75.00m, ConDescuento = 71.25m },
            new { Rango = "> 10 kg",         TarifaBase = 100.00m, ConDescuento = 95.00m }
        };
        return Ok(ApiResponse<object>.Ok(tarifas, "Tarifas vigentes (descuento 5% con NIT valido)"));
    }
}

// ─── HU-07: Validar NIT ────────────────────────────────────────────────────────
[ApiController]
[Route("api/validar-nit")]
public class NitController : ControllerBase
{
    private readonly TarifaService _tarifas;

    public NitController(TarifaService tarifas)
    {
        _tarifas = tarifas;
    }

    // GET /api/validar-nit/{nit}
    [HttpGet("{nit}")]
    public IActionResult ValidarNit(string nit)
    {
        bool esValido = _tarifas.ValidarNit(nit);
        var response = new NitValidacionResponse
        {
            Nit      = nit,
            EsValido = esValido,
            Mensaje  = esValido
                ? "NIT valido. Se aplicara descuento del 5%."
                : "NIT no valido. Se cobrara tarifa completa."
        };
        return Ok(ApiResponse<NitValidacionResponse>.Ok(response));
    }
}

// ─── HU-09: Reporte de eficiencia ─────────────────────────────────────────────
[ApiController]
[Route("api/reportes")]
public class ReportesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ReportesController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/reportes/eficiencia?desde=&hasta=
    [HttpGet("eficiencia")]
    public async Task<IActionResult> Eficiencia(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta)
    {
        var query = _db.Envios.AsQueryable();
        if (desde.HasValue) query = query.Where(e => e.FechaRegistro >= desde.Value);
        if (hasta.HasValue) query = query.Where(e => e.FechaRegistro <= hasta.Value);

        var envios = await query.ToListAsync();
        int total       = envios.Count;
        int entregados  = envios.Count(e => e.Estado == EstadoEnvio.Entregado);
        int devueltos   = envios.Count(e => e.Estado == EstadoEnvio.Devuelto);
        int enProceso   = total - entregados - devueltos;
        double promFallidos = total > 0
            ? Math.Round(envios.Average(e => e.IntentosFallidos), 2)
            : 0;

        var reporte = new ReporteEficienciaResponse
        {
            TotalEnvios              = total,
            Entregados               = entregados,
            Devueltos                = devueltos,
            EnProceso                = enProceso,
            TasaExito                = total > 0 ? Math.Round((double)entregados / total * 100, 2) : 0,
            TasaDevolucion           = total > 0 ? Math.Round((double)devueltos  / total * 100, 2) : 0,
            PromedioIntentosFallidos = promFallidos,
            Desde                    = desde,
            Hasta                    = hasta
        };

        return Ok(ApiResponse<ReporteEficienciaResponse>.Ok(reporte,
            $"Reporte de eficiencia generado. Total de envios: {total}"));
    }
}
