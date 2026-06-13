using Microsoft.EntityFrameworkCore;
using Xunit;
using EnviosRapidosGT.Data;
using EnviosRapidosGT.Models;
using EnviosRapidosGT.Services;
using EnviosRapidosGT.DTOs;

namespace EnviosRapidosGT.Tests;

// ─────────────────────────────────────────────────────────────────────────────
// Helper: crea un DbContext en memoria para cada test
// ─────────────────────────────────────────────────────────────────────────────
public static class DbHelper
{
    public static AppDbContext CrearDb(string nombre)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(nombre)
            .Options;
        return new AppDbContext(options);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// HU-02: Calcular tarifa por peso
// ─────────────────────────────────────────────────────────────────────────────
public class TarifaServiceTests
{
    private readonly TarifaService _svc = new();

    [Fact]
    public void CalcularTarifa_Peso1kg_Retorna25()
    {
        var tarifa = _svc.CalcularTarifaBase(1m);
        Assert.Equal(25.00m, tarifa);
    }

    [Fact]
    public void CalcularTarifa_Peso3kg_Retorna45()
    {
        var tarifa = _svc.CalcularTarifaBase(3m);
        Assert.Equal(45.00m, tarifa);
    }

    [Fact]
    public void CalcularTarifa_Peso8kg_Retorna75()
    {
        var tarifa = _svc.CalcularTarifaBase(8m);
        Assert.Equal(75.00m, tarifa);
    }

    [Fact]
    public void CalcularTarifa_Peso15kg_Retorna100()
    {
        var tarifa = _svc.CalcularTarifaBase(15m);
        Assert.Equal(100.00m, tarifa);
    }

    [Fact]
    public void CalcularTarifa_PesoExacto5kg_Retorna45()
    {
        // 5kg exacto cae en el rango 1.01-5
        var tarifa = _svc.CalcularTarifaBase(5m);
        Assert.Equal(45.00m, tarifa);
    }

    [Fact]
    public void CalcularTarifa_PesoExacto10kg_Retorna75()
    {
        var tarifa = _svc.CalcularTarifaBase(10m);
        Assert.Equal(75.00m, tarifa);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// HU-07: Validar NIT y aplicar descuento
// ─────────────────────────────────────────────────────────────────────────────
public class NitValidacionTests
{
    private readonly TarifaService _svc = new();

    [Fact]
    public void ValidarNit_NitValido_RetornaTrue()
    {
        Assert.True(_svc.ValidarNit("1234567"));
    }

    [Fact]
    public void ValidarNit_NitVacio_RetornaFalse()
    {
        Assert.False(_svc.ValidarNit(""));
    }

    [Fact]
    public void ValidarNit_NitNulo_RetornaFalse()
    {
        Assert.False(_svc.ValidarNit(null));
    }

    [Fact]
    public void ValidarNit_NitCorto_RetornaFalse()
    {
        Assert.False(_svc.ValidarNit("123"));  // menos de 6 chars
    }

    [Fact]
    public void AplicarDescuento_NitValido_Aplica5PorCiento()
    {
        var tarifaFinal = _svc.AplicarDescuento(100m, true);
        Assert.Equal(95.00m, tarifaFinal);
    }

    [Fact]
    public void AplicarDescuento_NitInvalido_NoAplicaDescuento()
    {
        var tarifaFinal = _svc.AplicarDescuento(100m, false);
        Assert.Equal(100.00m, tarifaFinal);
    }

    [Fact]
    public void AplicarDescuento_Tarifa45_NitValido_Retorna4275()
    {
        var tarifaFinal = _svc.AplicarDescuento(45m, true);
        Assert.Equal(42.75m, tarifaFinal);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// HU-03: Generar codigo de rastreo
// ─────────────────────────────────────────────────────────────────────────────
public class CodigoRastreoTests
{
    [Fact]
    public void GenerarCodigo_PrimerEnvio_FormatoEnvFechaSecuencial()
    {
        using var db = DbHelper.CrearDb("test_codigo_1");
        var svc    = new CodigoRastreoService(db);
        var codigo = svc.GenerarCodigo();
        var fecha  = DateTime.UtcNow.ToString("yyyyMMdd");

        Assert.StartsWith($"ENV-{fecha}-", codigo);
        Assert.EndsWith("0001", codigo);
    }

    [Fact]
    public void GenerarCodigo_SegundoEnvio_Secuencial0002()
    {
        using var db = DbHelper.CrearDb("test_codigo_2");
        // Simular un envio ya existente hoy
        db.Envios.Add(new Envio
        {
            CodigoRastreo = $"ENV-{DateTime.UtcNow:yyyyMMdd}-0001",
            Remitente     = "Test",
            Destinatario  = "Test",
            Direccion     = "Test"
        });
        db.SaveChanges();

        var svc    = new CodigoRastreoService(db);
        var codigo = svc.GenerarCodigo();
        Assert.EndsWith("0002", codigo);
    }

    [Fact]
    public void GenerarCodigo_TieneFormatoENV()
    {
        using var db = DbHelper.CrearDb("test_codigo_3");
        var svc    = new CodigoRastreoService(db);
        var codigo = svc.GenerarCodigo();
        Assert.Matches(@"^ENV-\d{8}-\d{4}$", codigo);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// HU-05: Flujo de estados
// ─────────────────────────────────────────────────────────────────────────────
public class EstadoFlujoPTests
{
    private EstadoService CrearServicio(string dbName)
    {
        return new EstadoService(DbHelper.CrearDb(dbName));
    }

    [Fact]
    public void Transicion_RegistradoAEnTransito_EsValida()
    {
        var svc = CrearServicio("flujo_1");
        Assert.True(svc.EsTransicionValida(EstadoEnvio.Registrado, EstadoEnvio.EnTransito));
    }

    [Fact]
    public void Transicion_EnTransitoAEnReparto_EsValida()
    {
        var svc = CrearServicio("flujo_2");
        Assert.True(svc.EsTransicionValida(EstadoEnvio.EnTransito, EstadoEnvio.EnReparto));
    }

    [Fact]
    public void Transicion_EnRepartoAEntregado_EsValida()
    {
        var svc = CrearServicio("flujo_3");
        Assert.True(svc.EsTransicionValida(EstadoEnvio.EnReparto, EstadoEnvio.Entregado));
    }

    [Fact]
    public void Transicion_EnRepartoAEnDevolucion_EsValida()
    {
        var svc = CrearServicio("flujo_4");
        Assert.True(svc.EsTransicionValida(EstadoEnvio.EnReparto, EstadoEnvio.EnDevolucion));
    }

    [Fact]
    public void Transicion_RegistradoAEntregado_EsInvalida()
    {
        var svc = CrearServicio("flujo_5");
        Assert.False(svc.EsTransicionValida(EstadoEnvio.Registrado, EstadoEnvio.Entregado));
    }

    [Fact]
    public void Transicion_EntregadoACualquiera_EsInvalida()
    {
        var svc = CrearServicio("flujo_6");
        Assert.False(svc.EsTransicionValida(EstadoEnvio.Entregado, EstadoEnvio.EnTransito));
    }

    [Fact]
    public void EstadoFinal_Entregado_EsTrue()
    {
        var svc = CrearServicio("flujo_7");
        Assert.True(svc.EsEstadoFinal(EstadoEnvio.Entregado));
    }

    [Fact]
    public void EstadoFinal_Devuelto_EsTrue()
    {
        var svc = CrearServicio("flujo_8");
        Assert.True(svc.EsEstadoFinal(EstadoEnvio.Devuelto));
    }

    [Fact]
    public void EstadoFinal_EnTransito_EsFalse()
    {
        var svc = CrearServicio("flujo_9");
        Assert.False(svc.EsEstadoFinal(EstadoEnvio.EnTransito));
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// HU-08: Intentos fallidos y devolucion automatica
// ─────────────────────────────────────────────────────────────────────────────
public class IntentosFallidosTests
{
    private (AppDbContext db, EstadoService svc, Envio envio) Preparar(string dbName)
    {
        var db  = DbHelper.CrearDb(dbName);
        var svc = new EstadoService(db);
        var envio = new Envio
        {
            CodigoRastreo = $"ENV-TEST-{dbName}",
            Remitente     = "Ana Lopez",
            Destinatario  = "Carlos Perez",
            Direccion     = "Zona 1",
            Estado        = EstadoEnvio.EnReparto
        };
        db.Envios.Add(envio);
        db.SaveChanges();
        return (db, svc, envio);
    }

    [Fact]
    public async Task PrimerIntento_NoDevuelve_Restantes2()
    {
        var (_, svc, envio) = Preparar("intentos_1");
        var (devuelto, restantes) = await svc.RegistrarIntentoFallido(envio);
        Assert.False(devuelto);
        Assert.Equal(2, restantes);
    }

    [Fact]
    public async Task SegundoIntento_NoDevuelve_Restantes1()
    {
        var (_, svc, envio) = Preparar("intentos_2");
        await svc.RegistrarIntentoFallido(envio);
        var (devuelto, restantes) = await svc.RegistrarIntentoFallido(envio);
        Assert.False(devuelto);
        Assert.Equal(1, restantes);
    }

    [Fact]
    public async Task TercerIntento_CambiaAEnDevolucion_Automaticamente()
    {
        var (_, svc, envio) = Preparar("intentos_3");
        await svc.RegistrarIntentoFallido(envio);
        await svc.RegistrarIntentoFallido(envio);
        var (devuelto, _) = await svc.RegistrarIntentoFallido(envio);

        Assert.True(devuelto);
        Assert.Equal(EstadoEnvio.EnDevolucion, envio.Estado);
    }

    [Fact]
    public async Task TercerIntento_RegistraEnHistorial()
    {
        var (db, svc, envio) = Preparar("intentos_4");
        await svc.RegistrarIntentoFallido(envio);
        await svc.RegistrarIntentoFallido(envio);
        await svc.RegistrarIntentoFallido(envio);

        var historial = db.Historial.Where(h => h.EnvioId == envio.Id).ToList();
        Assert.NotEmpty(historial);
        Assert.Contains(historial, h => h.EstadoNuevo == EstadoEnvio.EnDevolucion);
    }
}
