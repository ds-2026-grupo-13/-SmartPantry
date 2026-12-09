# SmartPantry

Repositorio del Trabajo Práctico Integrador de Desarrollo de Software 2026.

## Integrantes

- Korell Benedetti Agustín, agustinkorellB
- Orcellet Octavio, OctavioOrcellet
- Lencina Mateo, MateoLencina
- Silva Akeem, akeem-dev36

## Organización

- ds-2026-grupo-13

## Proyecto

- Desarrollo de Software 2026

## Cómo ejecutar

### Requisitos previos
- [.NET 10.0+ SDK](https://dotnet.microsoft.com/download/dotnet)
- [Node.js 20+](https://nodejs.org/) y `yarn`
- Base de datos configurada en `ConnectionStrings:Default` (`src/SmartPantry.HttpApi.Host/appsettings.json` y `src/SmartPantry.DbMigrator/appsettings.json`)

### Pasos de ejecución local
1. Aplicar migraciones y cargar semillas iniciales (incluyendo el permiso `SmartPantry.Metrics` para el rol `admin`):
   ```bash
   cd src/SmartPantry.DbMigrator
   dotnet run
   ```
2. Iniciar el BackEnd (`https://localhost:44333`):
   ```bash
   cd src/SmartPantry.HttpApi.Host
   dotnet run
   ```
3. Instalar dependencias e iniciar el FrontEnd Angular (`http://localhost:4200`):
   ```bash
   cd angular
   yarn install
   yarn start
   ```

### Pruebas automatizadas y cobertura unitaria
- **BackEnd (.NET / xUnit — Dominio, Aplicación e Integración EF Core):**
  ```bash
  dotnet test SmartPantry.slnx --configuration Release
  ```
- **Cobertura unitaria de `Domain` y `Application` (objetivo ≥ 70 % con `CodeCoverage.runsettings`):**
  ```bash
  dotnet test test/SmartPantry.Domain.Tests/SmartPantry.Domain.Tests.csproj --settings CodeCoverage.runsettings --collect:"Code Coverage;Format=Cobertura"
  dotnet test test/SmartPantry.Application.Tests/SmartPantry.Application.Tests.csproj --settings CodeCoverage.runsettings --collect:"Code Coverage;Format=Cobertura"
  ```
  `CodeCoverage.runsettings` incluye únicamente `SmartPantry.Domain.dll` y `SmartPantry.Application.dll` (`IncludeTestAssembly=False`) y excluye DTOs, migraciones, código generado y clases de configuración/arranque. La cobertura consolidada verificada alcanza **96,08 % (`833 / 867` líneas ejecutables)**.
- **FrontEnd (Angular / Vitest):**
  ```bash
  cd angular
  yarn test --watch=false
  yarn build
  ```

### Variables y parámetros de configuración relevantes
| Archivo / Clave | Propósito |
| :--- | :--- |
| `src/SmartPantry.HttpApi.Host/appsettings.json` → `ConnectionStrings:Default` | Cadena de conexión a la base de datos principal. |
| `src/SmartPantry.HttpApi.Host/appsettings.json` → `App:SelfUrl` / `App:AngularUrl` / `App:CorsOrigins` | URLs del host API, cliente Angular y orígenes CORS permitidos. |
| `src/SmartPantry.HttpApi.Host/appsettings.json` → `AuthServer:Authority` | Emisor OpenIddict para autenticación OAuth2/OIDC. |
| `SmartPantryHttpApiHostModule.ConfigureExternalProductCatalog` | Cliente HTTP hacia Open Food Facts (`https://world.openfoodfacts.org/api/v3/`, timeout 10s, `User-Agent` identificando a SmartPantry). |

---

## Cierre del TP Integrador — Métricas (HU-05), Perfil (RF-02), Aviso Ético (RN-01) y Privacidad (RN-05)

### 1. Observabilidad y métricas de API externa (`HU-05` / `RN-05`)
- Cada invocación a Open Food Facts desde `OpenFoodFactsProductCatalogClient` mide su duración con `Stopwatch` y registra un `ExternalApiMetricLog` mediante `IExternalApiMetricRecorder` en una unidad de trabajo independiente (`requiresNew: true`), de modo que un fallo de observabilidad nunca interrumpe la búsqueda del usuario.
- **Privacidad (`RN-05`):** solo se persisten metadatos técnicos (`OccurredAtUtc`, `Provider`, `QueryType`, `DurationMs`, `Outcome`, `HttpStatusCode`, `ErrorCategory`). **Nunca** se almacenan tokens, credenciales ni el cuerpo completo de la respuesta externa.
- **Acceso restringido (`HU-05`):** `IntegrationMetricsAppService` (`GET /api/app/integration-metrics/summary`) y la pantalla Angular `/admin/metrics` están protegidos con el permiso `SmartPantry.Metrics` (asignado al rol Administrador).

### 2. Foto de perfil opcional (`RF-02`)
- Se extendió la entidad `IdentityUser` de ABP mediante `SmartPantryModuleExtensionConfigurator` y `SmartPantryEfCoreEntityExtensionMappings` con la propiedad opcional `ProfilePhotoUrl` (máximo 512 caracteres).
- `UserProfileAppService` (`GET /api/app/user-profile`, `PUT /api/app/user-profile/profile-photo`) valida que la URL ingresada sea HTTP/HTTPS válida (o vacía para eliminarla) y la pantalla `/profile` permite previsualizar, actualizar o quitar la foto.

### 3. Aviso ético y origen de datos (`RN-01`)
- El footer global (`angular/src/app/footer/footer.component.ts`) y el componente reutilizable `EthicalNoticeBannerComponent` muestran de forma permanente y localizada (`es` / `en`) que:
  1. Los datos de productos provienen de **Open Food Facts** (fuente externa colaborativa).
  2. Las preferencias y alertas son meramente informativas y **no equivalen a un diagnóstico ni a un consejo médico**.

### 4. Integración externa con Open Food Facts y recorrido conectado (`RF-05` a `RF-12`)
- **Desacoplamiento (`IExternalProductCatalogClient`):** `ExternalProductAppService` consume únicamente la interfaz propia; `OpenFoodFactsProductCatalogClient` se inyecta con `HttpClient` administrado por `IHttpClientFactory` (`Timeout = 10s`, encabezado `User-Agent: SmartPantry/1.0 (+https://github.com/ds-2026-grupo-13/-SmartPantry)`).
- **Dos endpoints externos diferenciados:**
  1. **Por código de barras (`RF-05` / `RF-07`):** `GET https://world.openfoodfacts.org/api/v3/product/{barcode}?fields=code,product_name,product_name_es,brands,quantity,image_front_url,categories,ingredients_text,allergens,nutriscore_grade,nova_group`.
  2. **Por texto libre paginado (`RF-06`):** `POST https://search.openfoodfacts.org/search` (*Search-a-licious*) con `{ q, page, page_size, fields }`, normalizando etiquetas de taxonomía (`en:milk` → `milk`) y mapeando a DTOs propios sin exponer el JSON crudo del proveedor ni inventar datos faltantes (`RF-09`).
- **Recorrido de punta a punta en Angular:**
  - Desde `/product-search`, al abrir la ficha de detalle de cualquier producto encontrado por código o texto se evalúa automáticamente su compatibilidad con las preferencias del usuario (`<app-compatibility-badge>`, `RF-12` / `RN-02`) y se ofrece el botón **"Agregar a mi despensa"**, que redirige a `/pantry` precargando el producto y sus metadatos en el formulario de alta (`HU-03`).
  - Al guardar en `/pantry`, `ProductAppService.CreateAsync` persiste el producto en `AppProducts` reutilizando el registro existente si el `Barcode` ya está registrado (`RF-08` / `RN-04`, reforzado con índice único `IX_AppProducts_Barcode`), y `PantryAppService.CreateAsync` crea el ítem personal con cantidad, unidad, fecha de vencimiento y nota privada (`RF-10` / `RF-14`).

### 5. Diagrama de Dominio Final

```mermaid
classDiagram
    class IdentityUser {
        +Guid Id
        +string UserName
        +string Email
        +string Name
        +string Surname
        +string? ProfilePhotoUrl
    }

    class Product {
        +Guid Id
        +string Name
        +string Brand
        +string Barcode
        +string? Categories
        +string? IngredientsText
        +List~string~ Allergens
        +string? ImageUrl
        +string? NutriScore
        +int? NovaGroup
    }

    class PantryItem {
        +Guid Id
        +Guid OwnerId
        +Guid ProductId
        +DateTime? ExpirationDate
        +PantryItemStatus Status
        +decimal? Quantity
        +string? Unit
        +string? Notes
    }

    class ExpirationWarning {
        +Guid Id
        +Guid PantryItemId
        +ExpirationWarningType WarningType
        +bool IsActive
        +DateTime? ExpirationDate
        +DateTime LastEvaluatedAt
        +string Message
    }

    class UserDietaryPreference {
        +Guid Id
        +Guid OwnerId
        +string WatchedTermsValue
        +bool ShowAlertsOnScreen
    }

    class ExternalApiMetricLog {
        +Guid Id
        +DateTime OccurredAtUtc
        +string Provider
        +ExternalApiQueryType QueryType
        +long DurationMs
        +ExternalApiCallOutcome Outcome
        +int? HttpStatusCode
        +string? ErrorCategory
    }

    IdentityUser "1" --> "0..*" PantryItem : owns (OwnerId)
    IdentityUser "1" --> "0..1" UserDietaryPreference : configures (OwnerId)
    Product "1" --> "0..*" PantryItem : referenced by (ProductId)
    PantryItem "1" --> "0..*" ExpirationWarning : generates (PantryItemId)
```

---

## TP 10 — Decisiones de Diseño e Implementación ("Mi despensa")

### 1. Aislamiento por usuario y código de respuesta ante ítems ajenos (`404 Not Found`)
Todas las operaciones de `PantryAppService` requieren autenticación (`[Authorize]`) y obtienen el propietario desde la sesión activa mediante `ICurrentUser.GetId()`.
Antes de leer (`GetAsync`), modificar (`UpdateAsync`), marcar como consumido (`MarkAsConsumedAsync`) o eliminar (`DeleteAsync`) un ítem de despensa, el servidor verifica `item != null && item.OwnerId == currentUserId`. Si el ítem no existe o pertenece a otro usuario, se lanza `EntityNotFoundException(typeof(PantryItem), id)`, respondiendo **HTTP 404 Not Found** en todas las operaciones para no revelar la existencia de identificadores de recursos ajenos.

### 2. Gestión de ítems consumidos (Regla de Negocio 6)
Al marcar un ítem como consumido (`PantryItemStatus.Consumed`), **no se elimina automáticamente**. El equipo decidió conservar los ítems consumidos como **historial visible de forma diferenciada** en la lista (con insignia `Consumido` / `Consumed`), incorporando un selector de filtro por estado (*Todos los ítems*, *Solo activos*, *Historial de consumidos*) y permitiendo su **eliminación explícita** mediante el botón *Eliminar* con confirmación previa.

### 3. Uso de `ListService` y paginación
La operación de listado `PantryAppService.GetListAsync(GetPantryItemsInput)` es paginada (`PagedResultDto<PantryItemDto>`). Por ello, `PantryComponent` inyecta y provee `ListService` de `@abp/ng.core`, vinculando la consulta mediante `list.hookToQuery(...)` y refrescando los datos tras cada operación con `list.get()`.

### 4. Criterio de fechas (`UTC`) y alineación con el Worker del TP 08
Tanto la entidad `PantryItem.SetExpirationDate` como el `ExpirationWarningManager` del worker periódico (TP 08) normalizan las fechas de vencimiento a **`DateTimeKind.Utc` sin componente horario (`00:00:00Z`)**. En la interfaz Angular (`PantryComponent`), las fechas se formatean con el `DatePipe` regional de la aplicación especificando explícitamente la zona `'UTC'` (`item.expirationDate | date:'mediumDate':'UTC'`), garantizando coincidencia exacta con el criterio del worker sin desfases por huso horario local.

### 5. Manejo de errores HTTP y uso de `skipHandleError`
En las llamadas del proxy `PantryService` desde `PantryComponent` se utiliza `{ skipHandleError: true }` por el siguiente motivo documentado:
- **En `getList`:** permite que el componente capture la falla y renderice su propio **estado de error en línea** con mensaje comprensible localizado (`::Pantry:Error`) y el botón **Reintentar** (`::Pantry:Retry`), evitando abrir un modal genérico superpuesto de ABP.
- **En `update`:** permite mostrar el mensaje localizado (`::Pantry:UpdateError`) dentro del propio formulario reactivo de edición sin cerrarlo ni perder los datos ingresados por el usuario.
- En ningún caso se exponen detalles técnicos ni códigos de estado crudos como único mensaje al usuario.

### 6. Correspondencia RF-10 / RF-11, BackEnd y Proxy Angular

| Requerimiento | Método `PantryAppService` | Endpoint HTTP | Método `PantryService` (`@proxy/pantry`) | Uso en `PantryComponent` |
| :--- | :--- | :--- | :--- | :--- |
| **RF-10** Agregar a despensa | `CreateAsync(CreatePantryItemDto)` | `POST /api/app/pantry` | `create(input, config)` | `saveCreate()` (Modal de alta + precarga desde `/product-search`) |
| **RF-11** Listar propios (paginado) | `GetListAsync(GetPantryItemsInput)` | `GET /api/app/pantry` | `getList(input, config)` | `ngOnInit` (`list.hookToQuery`) / `retry()` |
| **RF-11** Consultar ítem propio | `GetAsync(Guid id)` | `GET /api/app/pantry/{id}` | `get(id, config)` | Contrato disponible en proxy |
| **RF-11** Editar cantidad, unidad y fecha | `UpdateAsync(Guid id, UpdatePantryItemDto)` | `PUT /api/app/pantry/{id}` | `update(id, input, config)` | `saveEdit()` (Formulario reactivo) |
| **RF-11** Marcar como consumido | `MarkAsConsumedAsync(Guid id)` | `POST /api/app/pantry/{id}/mark-as-consumed` | `markAsConsumed(id, config)` | `markAsConsumed(item)` |
| **RF-11** Eliminar ítem propio | `DeleteAsync(Guid id)` | `DELETE /api/app/pantry/{id}` | `delete(id, config)` | `deleteItem(item)` (previa confirmación) |

# ----------------------------------------
# Reglas generadas por ABP Studio
# ----------------------------------------
# SmartPantry

## About this solution

This is a layered startup solution based on [Domain Driven Design (DDD)](https://abp.io/docs/latest/framework/architecture/domain-driven-design) practises. All the fundamental ABP modules are already installed. Check the [Application Startup Template](https://abp.io/docs/latest/solution-templates/layered-web-application) documentation for more info.

### Pre-requirements

* [.NET10.0+ SDK](https://dotnet.microsoft.com/download/dotnet)
* [Node v18 or 20](https://nodejs.org/en)

### Configurations

The solution comes with a default configuration that works out of the box. However, you may consider to change the following configuration before running your solution:

* Check the `ConnectionStrings` in `appsettings.json` files under the `SmartPantry.HttpApi.Host` and `SmartPantry.DbMigrator` projects and change it if you need.

### Before running the application

* Run `abp install-libs` command on your solution folder to install client-side package dependencies. This step is automatically done when you create a new solution, if you didn't especially disabled it. However, you should run it yourself if you have first cloned this solution from your source control, or added a new client-side package dependency to your solution.
* Run `SmartPantry.DbMigrator` to create the initial database. This step is also automatically done when you create a new solution, if you didn't especially disabled it. This should be done in the first run. It is also needed if a new database migration is added to the solution later.

#### Generating a Signing Certificate

In the production environment, you need to use a production signing certificate. ABP Framework sets up signing and encryption certificates in your application and expects an `openiddict.pfx` file in your application.

To generate a signing certificate, you can use the following command:

```bash
dotnet dev-certs https -v -ep openiddict.pfx -p 82dff62a-db7b-4f57-8be1-97ecb0ff89a0
```

> `82dff62a-db7b-4f57-8be1-97ecb0ff89a0` is the password of the certificate, you can change it to any password you want.

It is recommended to use **two** RSA certificates, distinct from the certificate(s) used for HTTPS: one for encryption, one for signing.

For more information, please refer to: [OpenIddict Certificate Configuration](https://documentation.openiddict.com/configuration/encryption-and-signing-credentials.html#registering-a-certificate-recommended-for-production-ready-scenarios)

> Also, see the [Configuring OpenIddict](https://abp.io/docs/latest/Deployment/Configuring-OpenIddict#production-environment) documentation for more information.

### Solution structure

This is a layered monolith application that consists of the following applications:

* `angular`: Angular application.
* `SmartPantry.DbMigrator`: A console application which applies the migrations and also seeds the initial data. It is useful on development as well as on production environment.
* `SmartPantry.HttpApi.Host`: ASP.NET Core API application that is used to expose the APIs to the clients.

#### Test Projects

The `test` folder contains the following test projects:

* `SmartPantry.Application.Tests`: Application layer tests.
* `SmartPantry.Domain.Tests`: Domain layer tests.
* `SmartPantry.EntityFrameworkCore.Tests`: Entity Framework Core integration tests.



## Deploying the application

Deploying an ABP application follows the same process as deploying any .NET or ASP.NET Core application. However, there are important considerations to keep in mind. For detailed guidance, refer to ABP's [deployment documentation](https://abp.io/docs/latest/Deployment/Index).

### Additional resources


#### Internal Resources

You can find detailed setup and configuration guide(s) for your solution below:

* [Angular](./angular/README.md)

#### External Resources
You can see the following resources to learn more about your solution and the ABP Framework:

* [Web Application Development Tutorial](https://abp.io/docs/latest/tutorials/book-store/part-1)
* [Application Startup Template](https://abp.io/docs/latest/startup-templates/application/index)
