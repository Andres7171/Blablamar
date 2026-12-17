# BlaBlaMar

API REST desarrollada con **ASP.NET Core**, **Entity Framework Core** y **SQL Server** para gestionar eventos, asistencia, viajes compartidos, solicitudes de plaza y notificaciones.

El backend permite a los usuarios crear eventos, apuntarse a ellos, ofrecer plazas de viaje y solicitar o aceptar plazas como pasajeros.

---

## Características principales

- Gestión de eventos y asistencia.
- Creación y cancelación de viajes.
- Solicitudes de plaza con estados:
  - `PENDIENTE`
  - `ACEPTADA`
  - `RECHAZADA`
  - `CANCELADA`
- Control de plazas disponibles y aforo.
- Sistema de notificaciones internas.
- Filtrado de viajes por características.
- Identificación de usuarios mediante la API externa de Tajamar.
- Validación de permisos y estados mediante HTTP.
- Operaciones concurrentes protegidas mediante transacciones SQL.

---

## Tecnologías

- .NET 10
- ASP.NET Core Web API
- Entity Framework Core 10
- SQL Server
- LINQ
- REST API
- OpenAPI
- Scalar
- CORS
- `HttpClient`
- Async/Await

---

## Arquitectura

La aplicación sigue una arquitectura organizada por responsabilidades:

```text
Cliente Angular
       |
       | HTTP / JSON
       v
ASP.NET Core Controllers
       |
       | DTOs
       v
Repositories
       |
       | Entity Framework Core
       v
BlaBlaMarContext
       |
       v
SQL Server
```

### Flujo de una operación

1. El cliente Angular envía una petición HTTP.
2. El Controller recibe el DTO de entrada.
3. ASP.NET Core aplica las validaciones de datos.
4. Se obtiene y valida el usuario mediante el token de autorización.
5. El Controller aplica las reglas de autorización y negocio.
6. El Repository consulta o modifica las entidades mediante EF Core.
7. EF Core traduce las operaciones LINQ a SQL.
8. El Repository devuelve DTOs preparados para el cliente.

### Estructura del proyecto

```text
ApiBlablamar/
├── Controllers/         Endpoints REST y autorización
├── DTOs/                Contratos de entrada y salida
├── Models/              Entidades y estructura de tablas
├── Repositories/        Consultas y operaciones de base de datos
├── Data/                DbContext y conversiones personalizadas
├── Helpers/             Resolución del usuario autenticado
├── Services/            Integración con la API externa
├── Properties/          Configuración de ejecución
├── appsettings.json     Configuración de la aplicación
└── Program.cs           Registro de servicios y middleware
```

---

## Autenticación

El backend no procesa credenciales ni genera sus propios JWT.

Para los endpoints protegidos:

1. El cliente envía el token en el encabezado `Authorization`.
2. `HelperUsuarioToken` obtiene el contexto HTTP.
3. `ServiceTajamar` consulta el perfil de usuario en la API externa.
4. La API valida que exista un usuario asociado a un curso.
5. Se obtiene su `IdCursoUsuario`.
6. Ese identificador se utiliza como identidad del alumno dentro del backend.

### Respuesta de usuario actual

```json
{
  "idCursosUsuarios": 1,
  "idUsuario": 10,
  "nombre": "Nombre",
  "apellidos": "Apellidos",
  "email": "correo@ejemplo.com",
  "imagen": "url-imagen"
}
```

Esta identificación evita guardar contraseñas o credenciales propias.

---

## Capa de controladores

Los controladores exponen operaciones REST y devuelven códigos HTTP coherentes.

| Controlador | Responsabilidad |
| :--- | :--- |
| `EventosController` | Eventos y asistencia |
| `ViajesController` | Viajes y sus características |
| `SolicitudesController` | Solicitudes de plaza |
| `NotificacionesController` | Gestión de notificaciones |
| `CaracteristicasController` | Catálogo de características |
| `PerfilController` | Usuario autenticado |

### Códigos HTTP utilizados

| Código | Significado |
| :--- | :--- |
| `200 OK` | Operación completada correctamente |
| `201 Created` | Recurso creado |
| `204 No Content` | Operación completada sin contenido |
| `400 Bad Request` | Datos o estado inválido |
| `401 Unauthorized` | Usuario no autenticado |
| `403 Forbidden` | Usuario sin permisos |
| `404 Not Found` | Recurso no encontrado |
| `409 Conflict` | Recurso o operación en conflicto |

---

## Dominio y reglas de negocio

### Eventos

Los eventos tienen los siguientes estados:
- `PUBLICADO`
- `CANCELADO`

También disponen de un estado real calculado:
- `PUBLICADO`
- `FINALIZADO`
- `CANCELADO`

#### Operaciones disponibles
- Obtener todos los eventos publicados y futuros.
- Obtener un evento por ID.
- Crear un evento.
- Editar un evento.
- Cancelar un evento.
- Apuntarse a un evento.
- Desapuntarse de un evento.
- Consultar eventos creados o a los que asiste el usuario actual.

#### Reglas principales
- Solo se pueden crear eventos con fecha futura.
- Solo el creador puede editar o cancelar el evento.
- No se puede modificar un evento cancelado o pasado.
- El aforo no puede ser menor que el número de asistentes actuales.
- Un usuario no puede apuntarse dos veces al mismo evento.
- Un usuario no puede desapuntarse si tiene un viaje activo o una solicitud activa en ese evento.
- La cancelación de un evento:
  - Cambia el estado del evento.
  - Cancela sus viajes programados.
  - Genera notificaciones a los usuarios afectados.
  - Se ejecuta como una única operación transaccional.

---

### Viajes

Un viaje pertenece a un evento y tiene un usuario conductor.

#### Datos principales
- Evento asociado.
- Conductor.
- Fecha y hora de salida.
- Fecha estimada de llegada.
- Plazas totales.
- Punto de salida.
- Punto de recogida opcional.
- Punto de llegada.
- Descripción.
- Precio opcional.
- Características del viaje.
- Estado.

#### Estados
- `PROGRAMADO`
- `CANCELADO`

Los viajes pueden tener además un estado real calculado:
- `PROGRAMADO`
- `FINALIZADO`
- `CANCELADO`

#### Operaciones disponibles
- Obtener viajes asociados a un evento.
- Filtrar viajes por características.
- Consultar viajes propios como conductor.
- Consultar viajes propios como pasajero.
- Obtener el detalle de un viaje.
- Crear un viaje.
- Editar datos permitidos.
- Cancelar un viaje.

#### Reglas principales
- El conductor debe estar apuntado al evento.
- No se permiten viajes en eventos cancelados o pasados.
- La salida debe ser futura.
- La llegada estimada debe ser posterior a la salida.
- Las características deben existir en el catálogo.
- Las plazas deben estar entre 1 y 8.
- Un conductor no puede pedir plaza en su propio viaje.
- Solo se pueden aumentar las plazas totales del viaje.
- No se puede editar un viaje cancelado o iniciado.
- Solo el conductor puede cancelar su viaje.
- La cancelación genera notificaciones para los pasajeros pendientes o aceptados.

---

### Solicitudes de viaje

Las solicitudes representan la petición de un pasajero para ocupar una plaza.

#### Estados
- `PENDIENTE`: solicitud en espera o lista de espera.
- `ACEPTADA`: plaza confirmada.
- `RECHAZADA`: solicitud rechazada por el conductor.
- `CANCELADA`: solicitud cancelada por el pasajero.

#### Operaciones disponibles
- Consultar las solicitudes de un viaje.
- Crear una solicitud.
- Aceptar una solicitud.
- Rechazar una solicitud.
- Cancelar una solicitud propia.

#### Reglas principales
- El pasajero debe estar apuntado al evento.
- No puede pedir plaza en su propio viaje.
- No puede tener dos solicitudes activas para el mismo viaje.
- El conductor controla manualmente la aceptación de solicitudes.
- Si el conductor acepta una solicitud:
  - Se verifica que exista plaza disponible.
  - Se cambia el estado a `ACEPTADA`.
  - Se registra la fecha de respuesta.
  - Se crea una notificación para el pasajero.
- Si el pasajero cancela una plaza aceptada:
  - Se libera automáticamente en la vista de plazas disponibles.
  - El conductor no acepta automáticamente a otro pasajero.
  - Se crea una notificación para el conductor.

---

### Características de viaje

Las características permiten clasificar y filtrar los viajes.

Ejemplos conceptuales:
- Equipaje permitido.
- Mascotas.
- Aire acondicionado.
- Música.
- Salida flexible.

Cada viaje puede tener varias características y cada característica puede pertenecer a varios viajes. Esta relación se representa mediante una entidad intermedia:

```text
VIAJES -- N:N -- VIAJECARACTERISTICAS -- N:N -- CARACTERISTICAS
```

La clave primaria de `VIAJECARACTERISTICAS` está formada por:
- `IDVIAJE`
- `IDCARACTERISTICA`

---

### Notificaciones

Las notificaciones informan al usuario de cambios relacionados con eventos y viajes.

#### Tipos
- `SOLICITUD_NUEVA`
- `SOLICITUD_CANCELADA`
- `SOLICITUD_ACEPTADA`
- `SOLICITUD_RECHAZADA`
- `VIAJE_CANCELADO`
- `EVENTO_CANCELADO`

#### Operaciones disponibles
- Obtener las últimas 50 notificaciones.
- Filtrar solo las no leídas.
- Obtener el número de notificaciones no leídas.
- Marcar una notificación como leída.
- Marcar todas las notificaciones como leídas.

Las notificaciones se generan desde los repositorios de eventos, viajes y solicitudes. El texto mostrado al usuario se crea en el backend a partir del tipo de notificación y de los datos relacionados.

---

## DTOs

Los DTOs separan el contrato HTTP de las entidades internas de Entity Framework.

### Ejemplos
- `EventoCreateDto`
- `EventoDto`
- `ViajeCreateDto`
- `ViajeUpdateDto`
- `ViajeDto`
- `ViajeDetalleDto`
- `SolicitudCreateDto`
- `SolicitudDto`
- `NotificacionDto`
- `UsuarioActualDto`
- `CaracteristicaDto`

Las entidades de base de datos no se devuelven directamente al cliente. Esto permite:
- Ocultar datos internos.
- Mantener contraseñas fuera del JSON.
- Adaptar la respuesta a Angular.
- Validar la entrada antes de procesarla.
- Evolucionar el modelo de datos sin romper directamente el contrato de la API.

---

## Base de datos

### Entidades propias
- `EVENTOS`
- `ASISTENCIASEVENTO`
- `VIAJES`
- `CARACTERISTICAS`
- `VIAJECARACTERISTICAS`
- `SOLICITUDESVIAJE`
- `NOTIFICACIONES`

### Entidades externas existentes
- `USUARIOSTAJAMAR`
- `CURSOSTAJAMAR`
- `CURSOSUSUARIOSTAJAMAR`

Estas tablas pertenecen al sistema externo de Tajamar y se utilizan mediante EF Core, pero no se crean ni modifican desde esta API.

### Vista SQL: `VW_VIAJES`

La vista `VW_VIAJES` proporciona información calculada sobre los viajes:
- `PLAZASDISPONIBLES`
- `ESTADOREAL`

La vista se utiliza mediante:

```csharp
modelBuilder.Entity<VistaViaje>()
    .HasNoKey()
    .ToView("VW_VIAJES");
```

`VistaViaje` se configura como solo lectura.

---

## Entity Framework Core

### DbContext

`BlaBlaMarContext` registra las entidades y define:
- Tablas propias.
- Tablas externas de Tajamar.
- Claves compuestas.
- Configuración de la vista.
- Conversiones de fechas UTC.
- Mapeo de entidades mediante atributos.

### Relaciones configuradas
- Un viaje contiene varias características.
- Una característica puede estar asociada a varios viajes.
- Las solicitudes pertenecen a un viaje y a un pasajero.
- Las notificaciones se relacionan con eventos, viajes y solicitudes.
- Las asistencias relacionan usuarios y eventos.

### Gestión de fechas

Todas las fechas se trabajan en formato UTC. La aplicación:
- Convierte las fechas recibidas mediante `ToUniversalTime()`.
- Utiliza `DateTime.UtcNow`.
- Convierte los resultados de SQL Server a `DateTimeKind.Utc`.
- Devuelve JSON con el sufijo `Z`.

Esto evita dependencias de la zona horaria del servidor y permite a Angular convertir las fechas a la hora local del usuario.

---

## Concurrencia e integridad

La aplicación utiliza varias estrategias para evitar estados inconsistentes.

### Índices únicos
La base de datos contiene restricciones únicas para impedir duplicados de solicitudes activas y asistencias duplicadas. Cuando dos peticiones simultáneas intentan insertar el mismo registro, EF Core puede lanzar `DbUpdateException`, que el controlador convierte en una respuesta `409 Conflict`.

### Transacciones `Serializable`
Se utilizan transacciones con nivel de aislamiento `Serializable` para operaciones sensibles:
- Apuntarse a un evento.
- Aceptar una solicitud de viaje.

Esto evita que dos peticiones simultáneas superen el aforo o las plazas disponibles.

### Transacciones explícitas
Se usan transacciones explícitas cuando varias operaciones dependen del ID generado por una inserción anterior:
- Crear viaje y sus características.
- Crear solicitud y su notificación.

### Transacciones implícitas
Un único `SaveChangesAsync()` produce una operación atomizada por EF Core:
- Cancelar evento.
- Cancelar viajes.
- Generar notificaciones.
- Actualizar eventos o solicitudes.

---

## Repositorios

Los repositorios encapsulan las operaciones de base de datos.

| Repositorio | Responsabilidad |
| :--- | :--- |
| `RepositoryEventos` | Eventos, asistencias y aforo |
| `RepositoryViajes` | Viajes, detalle y características |
| `RepositorySolicitudes` | Solicitudes y plazas |
| `RepositoryNotificaciones` | Notificaciones leídas y no leídas |
| `RepositoryCaracteristicas` | Catálogo de características |
| `RepositoryUsuarios` | Relación entre usuario y curso |

Los controladores no contienen consultas EF Core complejas. Delegan la persistencia a los repositorios.

---

## Integración con Tajamar

`ServiceTajamar` realiza una petición HTTP a:

```http
GET /api/Usuarios/Perfil
Authorization: Bearer <token>
```

Si la API externa:
- **Responde correctamente:** se obtiene el perfil.
- **Devuelve error:** se considera usuario no autenticado.
- **No está disponible:** se devuelve `null`.

---

## Configuración

### Ejemplo de `appsettings.json`

```json
{
  "ConnectionStrings": {
    "SqlBlaBlaMar": "Server=...;Database=...;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "ApiTajamar": {
    "BaseUrl": "https://api-tajamar.example/"
  }
}
```

### Ejemplo de configuración CORS

```text
http://localhost:4200
```

Solo se permite el origen local del frontend Angular configurado en `Program.cs`.

Para evitar almacenar credenciales en el repositorio:
- Utiliza secretos de usuario en desarrollo.
- Utiliza variables de entorno en producción.
- Utiliza un sistema de gestión de secretos en despliegues reales.

### Servicio de la aplicación

`Program.cs` configura:
- SQL Server y EF Core.
- Repositorios mediante DI.
- `DbContext` y `HttpContextAccessor`.
- `ServiceTajamar` como `HttpClient`.
- Controladores.
- OpenAPI.
- Scalar en entorno de desarrollo.
- CORS.
- Redirección HTTPS.
- Autorización.
- Endpoints de controladores.

### Documentación de la API

En entorno de desarrollo están disponibles:
- OpenAPI.
- Scalar API Reference.

La documentación permite visualizar los endpoints, modelos DTO, parámetros y respuestas HTTP.

---

## Ejecución local

### Requisitos
- SDK .NET 10.
- SQL Server.
- Acceso a la API externa de Tajamar.

### Pasos

1. Clona el repositorio:
   ```bash
   git clone <url-del-repositorio>
   cd <directorio-del-repositorio>
   ```

2. Configura la cadena de conexión:
   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:SqlBlaBlaMar" "<cadena-de-conexion>"
   dotnet user-secrets set "ApiTajamar:BaseUrl" "<url-de-la-api>"
   ```

3. Restaura las dependencias:
   ```bash
   dotnet restore
   ```

4. Ejecuta la aplicación:
   ```bash
   dotnet run
   ```

5. Accede a la documentación disponible en el entorno de desarrollo.

---

## Seguridad

El proyecto implementa:
- Validación de datos de entrada.
- Identificación de usuarios mediante una API externa.
- Autorización basada en propiedad de recursos.
- Validación de estados antes de modificar recursos.
- Uso de parámetros mediante EF Core/LINQ.
- Separación entre entidades y DTOs.
- Exclusión de contraseñas en las respuestas.
- CORS limitado al frontend configurado.
- Uso de HTTPS.

No se incluye autenticación avanzada propia ni autorización mediante políticas o roles, ya que la identidad se delega a la API externa.

---

## Posibles mejoras futuras

- Implementar JWT propio y autenticación centralizada.
- Añadir roles y políticas de autorización.
- Incorporar migraciones EF Core versionadas.
- Añadir tests unitarios e integración.
- Implementar un sistema de caché.
- Añadir paginación a endpoints con grandes volúmenes de datos.
- Añadir logging estructurado.
- Incorporar observabilidad con métricas y trazas.
- Implementar almacenamiento de imágenes.
- Añadir Retry y Circuit Breaker para la API externa.
- Documentar explícitamente los códigos de error.
- Añadir CI/CD mediante GitHub Actions.
- Añadir Docker y Docker Compose.
- Separar aún más controladores y servicios mediante casos de uso.

---

## Resumen técnico

BlaBlaMar es una API REST en .NET 10 donde:
- Los controladores reciben peticiones HTTP.
- Los DTOs validan y transportan datos.
- Los repositorios encapsulan EF Core.
- EF Core genera SQL desde LINQ.
- SQL Server almacena y protege los datos.
- Tajamar proporciona la identidad del usuario.
- Las transacciones garantizan operaciones consistentes.
- Las vistas SQL calculan plazas y estados.
- Las notificaciones mantienen informados a los participantes.
- El control de permisos protege eventos, viajes y solicitudes.

---

## Autor

Proyecto **BlaBlaMar** desarrollado para la gestión de viajes compartidos asociados a eventos académicos.
