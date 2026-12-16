# 🧸 TiendaFunko

Tienda online de Funkos hecha en C# con .NET 10. Tiene un catálogo, carrito de la compra, usuarios con dos roles (usuario y administrador), contador de visitas por Funko y un CRUD para que el administrador gestione los productos.

🚀 **Desplegada en Render:** https://tiendafunko-api.onrender.com/funkos

> Usa el plan gratuito de Render, así que la primera carga puede tardar un poco si la aplicación estaba dormida.

## ✨ Funcionalidades

| Quién | Qué puede hacer |
|---|---|
| Visitante | Ver el catálogo, buscar por nombre, filtrar por categoría, ver la ficha de cada Funko, registrarse e iniciar sesión |
| Usuario (`USER`) | Además, añadir Funkos al carrito, quitarlos, vaciarlo y comprar |
| Administrador (`ADMIN`) | Crear, editar y eliminar Funkos, incluida su imagen |

- **Contador de visitas:** cada vez que se abre la ficha de un Funko, suma una visita.
- **Control de stock:** no se puede añadir al carrito más unidades de las disponibles. Al comprar se descuenta el stock y, si llega a cero, el Funko sale del catálogo.
- **Borrado lógico:** los Funkos eliminados se marcan como borrados, pero siguen en la base de datos.

## 🏗️ Arquitectura

```
Navegador ──► Razor Pages (:5094) ──► API REST (:5203) ──► PostgreSQL + MongoDB
                     │
                     └──► PostgreSQL (usuarios y roles)
```

| Proyecto | Contenido |
|---|---|
| `TiendaFunko.Api` | API REST de Funkos |
| `TiendaFunko.RazorPages` | Web, autenticación y carrito |
| `TiendaFunko.Shared` | Modelos, servicios, repositorios, validadores y datos iniciales |
| `TiendaFunko.Test` | Tests del back |
| `TiendaFunko.Test.E2E` | Tests del front con Playwright |

**Tecnologías:** ASP.NET Core, Razor Pages, Entity Framework Core, ASP.NET Core Identity, PostgreSQL (Funkos, categorías y usuarios), MongoDB (proveedores), caché en memoria, FluentValidation y Docker.

## ⚙️ Instalación en local

### Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/) con Docker Compose
- Git

### 1. Clonar el repositorio

```bash
git clone https://github.com/nicolasorteg/DWES-TiendaFunko.git
cd DWES-TiendaFunko/TiendaFunko
```

### 2. Levantar las bases de datos

```bash
docker compose up -d
```

Arranca PostgreSQL (puerto `5433`), MongoDB (`27017`) y Redis (`6380`). Con `docker compose ps` puedes comprobar que están en estado `healthy`.

### 3. Arrancar la API

```bash
dotnet run --project TiendaFunko.Api
```

Queda en http://localhost:5203. Al arrancar crea las tablas y carga categorías, proveedores y Funkos de ejemplo.

### 4. Arrancar la web

En **otra terminal**, desde la misma carpeta:

```bash
dotnet run --project TiendaFunko.RazorPages
```

Abre http://localhost:5094/funkos. La API tiene que seguir en marcha.

### Usuarios de prueba

Se crean solos al arrancar la web:

| Rol | Email | Contraseña |
|---|---|---|
| Administrador | `admin@admin.com` | `Admin123@` |
| Usuario | `user@user.com` | `User123@` |

### Parar todo

Pulsa `Ctrl + C` en las dos terminales y ejecuta:

```bash
docker compose down      # conserva los datos
docker compose down -v   # borra también los datos
```

## 🔌 API

| Método | Ruta | Descripción |
|---|---|---|
| `GET` | `/api/funko` | Lista todos los Funkos |
| `GET` | `/api/funko/{id}` | Obtiene un Funko |
| `POST` | `/api/funko` | Crea un Funko |
| `PUT` | `/api/funko/{id}` | Actualiza un Funko |
| `DELETE` | `/api/funko/{id}` | Elimina un Funko |
| `POST` | `/api/funko/{id}/visita` | Suma una visita |

En la carpeta [`Bruno/`](Bruno) hay una colección para probar las peticiones con [Bruno](https://www.usebruno.com/).

## 🧪 Tests

Los comandos se ejecutan desde la carpeta `TiendaFunko`.

### Back

Están hechos con NUnit y FluentAssertions:

- **Unitarios:** prueban una pieza concreta por separado (validadores, mappers, servicios).
- **Parametrizados:** el mismo test se repite con distintos datos usando `[TestCase]`.
- **Con dobles de prueba:** con Moq se sustituyen las dependencias (por ejemplo, los repositorios) por objetos simulados.
- **De integración:** los repositorios y los datos iniciales se prueban contra bases de datos reales en contenedores (Testcontainers), así que Docker tiene que estar encendido.

```bash
dotnet test TiendaFunko.Test
```

### Front

Con Playwright, que abre un navegador y usa la web como lo haría una persona: entra en el catálogo, busca, abre una ficha, se registra y añade un Funko al carrito.

Antes hay que tener **la API y la web arrancadas**. La primera vez, además, hay que instalar el navegador (necesita [PowerShell](https://learn.microsoft.com/powershell/), comando `pwsh`):

```bash
dotnet build TiendaFunko.Test.E2E
pwsh TiendaFunko.Test.E2E/bin/Debug/net10.0/playwright.ps1 install chromium
```

Y después:

```bash
dotnet test TiendaFunko.Test.E2E
```

Se guardan trazas de las pruebas y un vídeo del registro y el carrito dentro de `TiendaFunko.Test.E2E/bin/Debug/net10.0/`.

## ☁️ Despliegue

El proyecto incluye un `Dockerfile` para la API, otro para la web y la configuración de Render en [`render.yaml`](TiendaFunko/render.yaml). Las cadenas de conexión y las URLs se configuran como variables de entorno.

## 👥 Autores

- **Nicolás** · [@nicolasorteg](https://github.com/nicolasorteg)
- **Aitor** · [@Aitoraros](https://github.com/Aitoraros)
