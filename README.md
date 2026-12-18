# Librería API

API REST de inventario y ventas para una librería pequeña, hecha con ASP.NET Core y PostgreSQL.
Registra ventas, compras a proveedores y ajustes de inventario moviendo el stock en una sola transacción,
avisa cuando un libro está por agotarse, entrega reportes y gestiona usuarios y sesiones.

**In English:** inventory and sales REST API for a small bookstore, built with ASP.NET Core and PostgreSQL.
Sales, supplier purchases and stock adjustments move stock in a single transaction, with JWT authentication,
refresh tokens, Swagger docs and integration tests against a real PostgreSQL. Try it without installing
anything in GitHub Codespaces (needs a GitHub account).

[![Abrir en GitHub Codespaces](https://github.com/codespaces/badge.svg)](https://codespaces.new/Rodx99/libreria-api?quickstart=1)

**Pruébala sin instalar nada:** el botón abre la API en GitHub Codespaces (hace falta una cuenta de GitHub).
En unos minutos la terminal muestra el link a Swagger y los usuarios para iniciar sesión.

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
  Proveedor ||--o{ Compra : surte
  Compra ||--|{ DetalleCompra : contiene
  Libro ||--o{ DetalleCompra : repone
  Usuario ||--o{ Compra : registra
  Usuario ||--o{ RefreshToken : mantiene
  Libro ||--o{ AjusteInventario : corrige
  Usuario ||--o{ AjusteInventario : registra
```

## Requisitos

- Docker con Docker Compose (en Codespaces ya viene incluido).
- Para desarrollar y correr las pruebas: SDK de .NET 10.

## Instalación

### En GitHub Codespaces

1. Toca el botón **Abrir en GitHub Codespaces** y luego **Create codespace**.
2. Espera a que la terminal diga «Librería API lista». La primera vez tarda unos minutos: crea contraseñas
   aleatorias, levanta PostgreSQL y la API con Docker Compose y carga los datos de ejemplo.
3. Abre el link de Swagger que aparece ahí e inicia sesión con uno de los usuarios que muestra.

El puerto es privado: solo lo ve tu cuenta. El Codespace usa las horas gratis de tu cuenta de GitHub;
cuando termines, bórralo en <https://github.com/codespaces>. La configuración está en `.devcontainer/`.

### En tu computadora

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

## Documentación de la API

Con la API corriendo, Swagger está en <http://localhost:8080/swagger>. Para probar los endpoints protegidos,
inicia sesión en `/api/auth/login`, copia el token y pégalo en **Authorize**.

Todo requiere token salvo `login`, `refresh`, `logout` y `/health`.

| Método | Ruta | Rol | Descripción |
|---|---|---|---|
| POST | `/api/auth/login` | — | Devuelve el JWT y un refresh token |
| POST | `/api/auth/refresh` | — | Cambia el refresh token por una sesión nueva |
| POST | `/api/auth/logout` | — | Revoca el refresh token |
| GET / POST | `/api/usuarios` | Admin | Listar y crear usuarios |
| PUT | `/api/usuarios/{id}/estado` | Admin | Activar o desactivar |
| PUT | `/api/usuarios/{id}/password` | Admin | Restablecer contraseña |
| PUT | `/api/usuarios/me/password` | cualquiera | Cambiar la propia |
| GET | `/api/libros?categoria=&q=&page=&pageSize=` | cualquiera | Lista paginada con filtros |
| GET | `/api/libros/{id}` | cualquiera | Detalle |
| POST / PUT / DELETE | `/api/libros` | Admin | Crear, actualizar, baja lógica |
| GET | `/api/inventario/alertas` | cualquiera | Libros en o bajo el stock mínimo |
| GET / POST | `/api/autores`, `/api/categorias` | POST: Admin | Catálogos |
| GET / POST | `/api/clientes` | cualquiera | Clientes |
| POST | `/api/ventas` | cualquiera | Registra una venta y descuenta stock |
| GET | `/api/ventas/{id}` | cualquiera | Detalle de una venta |
| GET / POST | `/api/proveedores` | Admin | Proveedores |
| POST | `/api/compras` | Admin | Registra una compra y repone stock |
| GET | `/api/compras?proveedorId=&page=&pageSize=` | Admin | Historial de compras |
| GET | `/api/compras/{id}` | Admin | Detalle de una compra |
| POST | `/api/inventario/ajustes` | Admin | Corrige stock por daño, pérdida o conteo físico |
| GET | `/api/inventario/ajustes?libroId=&page=&pageSize=` | Admin | Historial de ajustes |
| GET | `/api/reportes/ventas?desde=&hasta=` | Admin | Total vendido por período |
| GET | `/api/reportes/top-libros?n=10` | Admin | Más vendidos |
| GET | `/api/reportes/clientes-frecuentes?n=10` | Admin | Mejores clientes |

Los errores siguen [RFC 9457 (Problem Details)](https://www.rfc-editor.org/rfc/rfc9457): 400 datos
inválidos, 401, 403, 404, 409 conflicto, 422 regla de negocio, 429 demasiadas peticiones.

La colección para [Bruno](https://www.usebruno.com/) está en `docs/bruno`: elige el entorno `local`,
define `adminPassword` y ejecuta `01-login`; guarda solo el token y el refresh token.

## Pruebas

```bash
dotnet test
```

- **Unitarias:** reglas de stock, ventas, compras y ajustes, sin base de datos.
- **Integración:** la API completa contra un PostgreSQL real levantado con Testcontainers (necesita Docker):
  autenticación, sesiones y roles, usuarios, CRUD, ventas, compras, ajustes de inventario, concurrencia, reportes y límite de
  peticiones.

## Decisiones técnicas

- **Sin ventas dobles:** `Libro` usa la columna `xmin` de PostgreSQL como token de concurrencia. Si dos
  ventas compiten por el último ejemplar, una se guarda y la otra recibe 409 o 422. Además la base tiene
  la restricción `Stock >= 0`.
- **Una venta es atómica:** venta, detalles y descuento de stock se guardan con un único `SaveChanges`
  (Unit of Work).
- **Sesiones:** el JWT dura 15 minutos y el refresh token 7 días. Cada refresco entrega un token nuevo;
  si se presenta uno ya rotado, se asume que fue copiado y se cierran todas las sesiones del usuario. En la
  base solo se guarda el hash SHA-256.
- **Usuarios:** desactivar una cuenta o cambiar su contraseña cierra sus sesiones. Además, en cada petición
  se comprueba que el usuario siga activo, así que una cuenta desactivada pierde el acceso al instante aunque
  su JWT no haya vencido. Un administrador no puede desactivarse a sí mismo.
- **Stock:** después del alta, el stock solo cambia con ventas (descuentan), compras (reponen) y ajustes
  de inventario, así cada movimiento queda en el historial. `PUT /api/libros/{id}` edita los datos del libro
  pero no acepta stock.
- **Ajustes de inventario:** cada uno guarda motivo (`Danado`, `Perdida`, `ConteoFisico` u `Otro`), quién lo
  hizo y el stock de antes y de después. Un daño o una pérdida solo puede restar; `Otro` exige una
  observación; ningún ajuste deja el stock en negativo.
- **Precio histórico:** cada detalle guarda el precio del momento de la venta.
- **Baja lógica:** un libro dado de baja no se lista ni se vende, pero el historial lo conserva.
- **Fechas:** se guardan en UTC; los reportes interpretan los días en hora de Bolivia (UTC-4).
- **Seguridad:** autenticación obligatoria por defecto, contraseñas con hash PBKDF2, el login no revela
  si el correo existe. Login, refresh, logout y cambio de contraseña comparten un límite de 10 peticiones
  por minuto por IP.

## Próximos pasos

- Ofertas por libro y anulación de ventas y compras.
- TLS mediante un proxy inverso para despliegue público.
- Integración continua con GitHub Actions.

## Autor

Rodrigo Robles López · [Portafolio](https://rodx99.github.io/Rodx/) · [GitHub](https://github.com/Rodx99)

## Licencia

[MIT](LICENSE)
