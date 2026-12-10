# Librería API

API REST de inventario y ventas para una librería pequeña, hecha con ASP.NET Core y PostgreSQL.
Registra ventas descontando stock en una sola transacción, avisa cuando un libro está por agotarse y
entrega reportes de ventas.

![Documentación Swagger](docs/swagger.png)

## Tecnologías

.NET 10 · ASP.NET Core Web API · EF Core (Code First) · PostgreSQL 15 · JWT · FluentValidation ·
Swagger/OpenAPI · xUnit · Testcontainers · Docker Compose

## Arquitectura

```mermaid
graph LR
  Api[Api<br/>controladores, JWT, errores] --> App[Application<br/>casos de uso, validación, contratos]
  App --> Dom[Domain<br/>entidades y reglas]
  Inf[Infrastructure<br/>EF Core, repositorios] --> App
  Api --> Inf
  Inf --> DB[(PostgreSQL)]
```

## Modelo de datos

```mermaid
erDiagram
  Autor ||--o{ Libro : escribe
  Categoria ||--o{ Libro : agrupa
  Libro ||--o{ DetalleVenta : aparece
  Venta ||--|{ DetalleVenta : contiene
  Cliente |o--o{ Venta : realiza
  Usuario ||--o{ Venta : registra
```

## Requisitos

- Docker con Docker Compose.
- Para desarrollar y correr las pruebas: SDK de .NET 10.

## Instalación

```bash
./setup-env.sh              # crea .env con secretos aleatorios (requiere openssl)
docker compose up -d --build
```

Abre <http://localhost:8080/swagger>. Al arrancar se aplican las migraciones y se cargan datos de ejemplo.

Para iniciar sesión usa `admin@libreria.local` o `vendedor@libreria.local` con la contraseña que quedó en
`.env` (`ADMIN_PASSWORD` / `VENDEDOR_PASSWORD`). Copia el token y pégalo en el botón **Authorize**.

Para borrar los datos y empezar de cero: `docker compose down -v`.

## Variables de entorno

Ver [.env.example](.env.example). El `.env` no se sube al repositorio.

| Variable | Descripción |
|---|---|
| `POSTGRES_PASSWORD` | Contraseña de la base de datos |
| `JWT_KEY` | Clave de firma, mínimo 32 bytes |
| `ADMIN_PASSWORD`, `VENDEDOR_PASSWORD` | Usuarios iniciales, mínimo 12 caracteres |
| `API_PORT` | Puerto local (8080 por defecto) |

## Endpoints

Todo requiere token salvo el login y `/health`.

| Método | Ruta | Rol | Descripción |
|---|---|---|---|
| POST | `/api/auth/login` | — | Devuelve el JWT |
| GET | `/api/libros?categoria=&q=&page=&pageSize=` | cualquiera | Lista paginada con filtros |
| GET | `/api/libros/{id}` | cualquiera | Detalle |
| POST / PUT / DELETE | `/api/libros` | Admin | Crear, actualizar, baja lógica |
| GET | `/api/inventario/alertas` | cualquiera | Libros en o bajo el stock mínimo |
| GET / POST | `/api/autores`, `/api/categorias` | POST: Admin | Catálogos |
| GET / POST | `/api/clientes` | cualquiera | Clientes |
| POST | `/api/ventas` | cualquiera | Registra una venta y descuenta stock |
| GET | `/api/ventas/{id}` | cualquiera | Detalle de una venta |
| GET | `/api/reportes/ventas?desde=&hasta=` | Admin | Total vendido por período |
| GET | `/api/reportes/top-libros?n=10` | Admin | Más vendidos |
| GET | `/api/reportes/clientes-frecuentes?n=10` | Admin | Mejores clientes |

Los errores siguen [RFC 9457 (Problem Details)](https://www.rfc-editor.org/rfc/rfc9457): 400 datos
inválidos, 401, 403, 404, 409 conflicto, 422 regla de negocio, 429 demasiadas peticiones.

La colección para [Bruno](https://www.usebruno.com/) está en `docs/bruno`: elige el entorno `local`,
define `adminPassword` y ejecuta `01-login`.

## Pruebas

```bash
dotnet test
```

- **Unitarias:** reglas de stock y ventas, sin base de datos.
- **Integración:** la API completa contra un PostgreSQL real levantado con Testcontainers (necesita Docker):
  autenticación y roles, CRUD, ventas, concurrencia, reportes y límite de peticiones.

## Decisiones técnicas

- **Sin ventas dobles:** `Libro` usa la columna `xmin` de PostgreSQL como token de concurrencia. Si dos
  ventas compiten por el último ejemplar, una se guarda y la otra recibe 409 o 422. Además la base tiene
  la restricción `Stock >= 0`.
- **Una venta es atómica:** venta, detalles y descuento de stock se guardan con un único `SaveChanges`
  (Unit of Work).
- **Precio histórico:** cada detalle guarda el precio del momento de la venta.
- **Baja lógica:** un libro dado de baja no se lista ni se vende, pero el historial lo conserva.
- **Fechas:** se guardan en UTC; los reportes interpretan los días en hora de Bolivia (UTC-4).
- **Seguridad:** autenticación obligatoria por defecto, contraseñas con hash PBKDF2, el login no revela
  si el correo existe y está limitado a 10 intentos por minuto por IP.

## Próximos pasos

- Gestión de usuarios (alta, cambio de contraseña) y tokens de refresco.
- Compras a proveedores y ofertas por libro.
- TLS mediante un proxy inverso para despliegue público.
- Integración continua con GitHub Actions.

## Licencia

[MIT](LICENSE)
