# 📦 Envios Rapidos GT — API REST

Sistema de gestion de logistica y paqueteria nacional desarrollado en C# con ASP.NET Core y SQLite.

---

## 🗂️ Estructura del Proyecto

```
EnviosRapidosGT/
├── EnviosRapidosGT/
│   ├── Controllers/
│   │   ├── EnviosController.cs       # CRUD de envios, historial, intentos fallidos
│   │   └── OtrosControllers.cs       # Tarifas, NIT, Reportes
│   ├── Data/
│   │   └── AppDbContext.cs           # SQLite con Entity Framework Core
│   ├── DTOs/
│   │   └── Dtos.cs                   # Objetos de request/response
│   ├── Models/
│   │   ├── Envio.cs                  # Modelo principal + enum EstadoEnvio
│   │   └── HistorialEstado.cs        # Historial de cambios
│   ├── Services/
│   │   ├── TarifaService.cs          # Calculo de tarifas y validacion NIT
│   │   ├── CodigoRastreoService.cs   # Generacion de codigo ENV-YYYYMMDD-XXXX
│   │   └── EstadoService.cs          # Maquina de estados y historial
│   ├── Program.cs                    # Configuracion y arranque
│   └── appsettings.json
└── EnviosRapidosGT.Tests/
    └── EnviosTests.cs                # Pruebas unitarias con xUnit (25+ tests)
```

---

## 🚀 Como ejecutar el proyecto

### Requisitos
- .NET 8 SDK: https://dotnet.microsoft.com/download
- VS Code con extension C# Dev Kit

### Pasos

```bash
# 1. Clonar o descomprimir el proyecto
cd EnviosRapidosGT

# 2. Restaurar dependencias
dotnet restore

# 3. Ejecutar la API
dotnet run

# 4. Abrir Swagger en el navegador
# http://localhost:5000
```

### Ejecutar pruebas

```bash
cd EnviosRapidosGT.Tests
dotnet test --verbosity normal
```

---

## 🔄 Diagrama de Flujo de Estados

```
                    ┌─────────────┐
                    │  Registrado │  <-- Estado inicial al crear envio
                    └──────┬──────┘
                           │
                           ▼
                    ┌─────────────┐
                    │  EnTransito │  <-- Paquete en camino
                    └──────┬──────┘
                           │
                           ▼
                    ┌─────────────┐
                    │  EnReparto  │  <-- En ruta de entrega
                    └──────┬──────┘
                           │
               ┌───────────┴───────────┐
               │                       │
               ▼                       ▼
        ┌────────────┐         ┌──────────────┐
        │ Entregado  │         │ EnDevolucion │
        │ (FINAL)    │         └──────┬───────┘
        └────────────┘                │
                                      ▼
                               ┌────────────┐
                               │  Devuelto  │
                               │  (FINAL)   │
                               └────────────┘

REGLA: Al tercer intento fallido en "EnReparto",
       el sistema cambia AUTOMATICAMENTE a "EnDevolucion"
```

---

## 📡 Endpoints de la API

| Metodo | Endpoint                              | Historia | Descripcion                     |
|--------|---------------------------------------|----------|---------------------------------|
| POST   | /api/envios                           | HU-01    | Registrar nuevo envio           |
| GET    | /api/envios/{codigo}                  | HU-04    | Consultar estado de un envio    |
| GET    | /api/envios                           | HU-10    | Buscar envios con filtros       |
| PUT    | /api/envios/{codigo}/estado           | HU-05    | Actualizar estado               |
| GET    | /api/envios/{codigo}/historial        | HU-06    | Ver historial de cambios        |
| POST   | /api/envios/{codigo}/intento-fallido  | HU-08    | Registrar intento fallido       |
| GET    | /api/tarifas/{peso}                   | HU-02    | Consultar tarifa por peso       |
| GET    | /api/tarifas                          | HU-02    | Listar todas las tarifas        |
| GET    | /api/validar-nit/{nit}               | HU-07    | Validar NIT del cliente         |
| GET    | /api/reportes/eficiencia              | HU-09    | Reporte de eficiencia           |

---

## 💰 Reglas de Tarifas

| Peso           | Tarifa Base | Con Descuento NIT (5%) |
|----------------|-------------|------------------------|
| <= 1 kg        | Q 25.00     | Q 23.75                |
| 1.01 - 5 kg   | Q 45.00     | Q 42.75                |
| 5.01 - 10 kg  | Q 75.00     | Q 71.25                |
| > 10 kg        | Q 100.00    | Q 95.00                |

---

## 🧪 Pruebas Unitarias (xUnit)

- **TarifaServiceTests** (6 pruebas): Calculo de tarifas por todos los rangos
- **NitValidacionTests** (7 pruebas): Validacion de NIT y aplicacion de descuento
- **CodigoRastreoTests** (3 pruebas): Generacion de codigo ENV-YYYYMMDD-XXXX
- **EstadoFlujoPTests** (9 pruebas): Transiciones validas e invalidas del flujo
- **IntentosFallidosTests** (4 pruebas): Logica de 3 intentos y devolucion automatica

**Total: 29 pruebas unitarias**

---

## 🌐 Despliegue en Render.com

1. Crear cuenta en https://render.com
2. New > Web Service > conectar repositorio GitHub
3. Build Command: `dotnet publish -c Release -o out`
4. Start Command: `dotnet out/EnviosRapidosGT.dll`
5. Environment: `ASPNETCORE_URLS=http://0.0.0.0:$PORT`

---

## 📝 Reflexion

Este proyecto implementa un sistema real de logistica aplicando principios de arquitectura REST,
separacion de responsabilidades (Controllers/Services/Data), y validacion de reglas de negocio
complejas como el flujo de estados y la deteccion automatica de entregas fallidas.

La base de datos SQLite permite un despliegue simple sin infraestructura adicional, ideal para
un MVP de un sistema de paqueteria nacional.

**Carnet:** CARNET_ANALISISA2026FINAL
