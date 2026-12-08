# API Tourism Hub

Servidor backend central del ecosistema **Tourism Hub**, desarrollado en .NET bajo una arquitectura de Monolito Modular con Clean Architecture y Domain-Driven Design (DDD), con persistencia multiesquema en PostgreSQL.

Proporciona los servicios y APIs fundamentales para la gestión del catálogo de tours, motores de tarifas y suplementos, directorio de proveedores, gestión de ventas y clientes, notificaciones y control de acceso basado en roles y permisos.

## Entornos y Despliegue

- **Staging (Backend):** https://staging.example.com

## Documentación del Proyecto

Toda la especificación técnica, modelo de datos, arquitectura del sistema y guías de desarrollo están documentados en los siguientes recursos:

- **[AGENTS.md](AGENTS.md)** — Fuente de Verdad Principal (SSOT) del backend: stack tecnológico, aislamiento por esquemas PostgreSQL, convención "1 Caso de Uso = 1 Archivo" y reglas de desarrollo.
- **[docs/architecture.md](docs/architecture.md)** — Estructura de módulos (`common` y `business`), capas de la Clean Architecture y patrones de integración.
- **[docs/database.md](docs/database.md)** — Modelo relacional multiesquema (`auth`, `catalog`, `pricing`, `suppliers`, `sales`, `setup`, `i18n`), migraciones y diagramas ER.
- **[docs/auth.md](docs/auth.md)** — Esquema de autenticación, emisión de tokens API, sesiones y autorización por permisos (`Resource:Action`).
- **[docs/documents.md](docs/documents.md)** — Cómo exportar a PDF, Excel y CSV desde un módulo con `libs/Documents`.
- **[.claude/skills/](.claude/skills/)** — Recetas e instrucciones estandarizadas para la creación de módulos, entidades, comandos, consultas y controladores.
