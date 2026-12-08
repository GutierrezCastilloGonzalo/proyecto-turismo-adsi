# Tourism Hub — aplicativo del Proyecto Final de ADSI

Copia del aplicativo **Tourism Hub**, un sistema de gestión para una agencia de viajes
receptiva, publicada como evidencia del Proyecto Final del curso **Análisis y Diseño de
Sistemas de Información** (Universidad Tecnológica del Perú, 2026-2).

Es una versión de demostración y no está terminada: el informe del proyecto indica qué
casos de uso del análisis ya están implementados y cuáles quedan como trabajo futuro.

| Carpeta | Contenido |
|---|---|
| `api/` | Backend en .NET 10: monolito modular con Clean Architecture (capas Api, Application, Domain e Infrastructure por módulo), PostgreSQL y pruebas unitarias y de integración en `api/tests/`. |
| `web/` | Frontend web (Next.js + TypeScript) del panel de administración. |

Cada carpeta tiene su propio `README.md` con cómo levantarla en local.

Los datos de muestra (clientes, proveedores, correos) son ficticios. Esta copia no incluye
la configuración de despliegue ni ninguna credencial real.

Autor: Gonzalo Enrique Gutiérrez Castillo.
