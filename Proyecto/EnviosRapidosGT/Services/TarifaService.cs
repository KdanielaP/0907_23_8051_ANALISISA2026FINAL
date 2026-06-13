namespace EnviosRapidosGT.Services;

public class TarifaService
{
    // HU-02: Calcular tarifa segun peso
    public decimal CalcularTarifaBase(decimal peso)
    {
        return peso switch
        {
            <= 1m      => 25.00m,
            <= 5m      => 45.00m,
            <= 10m     => 75.00m,
            _          => 100.00m
        };
    }

    public string ObtenerRango(decimal peso)
    {
        return peso switch
        {
            <= 1m  => "<= 1 kg",
            <= 5m  => "1.01 kg - 5 kg",
            <= 10m => "5.01 kg - 10 kg",
            _      => "> 10 kg"
        };
    }

    // HU-07: Aplicar descuento si NIT valido
    public decimal AplicarDescuento(decimal tarifaBase, bool nitValido)
    {
        if (!nitValido) return tarifaBase;
        return Math.Round(tarifaBase * 0.95m, 2);
    }

    // HU-07: Validar NIT guatemalteco
    public bool ValidarNit(string? nit)
    {
        if (string.IsNullOrWhiteSpace(nit)) return false;
        var nitLimpio = nit.Trim().Replace("-", "");
        return nitLimpio.Length >= 6 &&
               nitLimpio.Length <= 12 &&
               nitLimpio.All(c => char.IsLetterOrDigit(c));
    }
}
