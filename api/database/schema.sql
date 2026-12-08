-- ============================================================
-- SISTEMA DE AGENCIA DE VIAJES — MODELO DE DATOS UNIFICADO
-- Arquitectura Modular por Esquemas (PostgreSQL) con Auth e i18n
-- ============================================================
--
-- GUÍA Y MANIFIESTO PARA EL EQUIPO DE DESARROLLO
-- ------------------------------------------------------------
-- Este script define la estructura completa de base de datos para
-- PostgreSQL, con tablas, columnas e identificadores en INGLÉS
-- (estándar para Entity Framework Core y .NET) y comentarios
-- explicativos en ESPAÑOL para el entendimiento del negocio.
--
-- 1. ESTRUCTURA EN 10 ESQUEMAS MODULARES:
--      · auth          -> Cuentas, roles, permisos RBAC, sesiones, tokens y preferencias UI.
--      · people        -> Directorio civil/comercial (TPT natural/jurídica) + direcciones y contactos 1:N.
--      · catalog       -> Idiomas (ISO 639-1 / BCP 47), Monedas (ISO 4217), Tours, Servicios e Itinerarios.
--      · pricing       -> Tarifario de venta, tipos de cambio y suplementos.
--      · suppliers     -> Rol de proveedor (1:1 sobre people) + categorías y plantilla teórica de costos.
--      · sales         -> Clientes, Vendedores (ligados a auth.accounts) y Cotizaciones/Ventas congeladas.
--      · billing       -> Titulares de pago y Abonos recibidos.
--      · passengers    -> Fichas nominativas de viajeros y control de vencimiento de documentos.
--      · operations    -> Salidas grupales, compras reales por servicio, incidencias y reportes analíticos.
--      · i18n          -> Traducciones polimórficas de los catálogos para las landing pages.
--
-- 2. REGLAS ARQUITECTÓNICAS CLAVE:
--    - Dependencias unidireccionales (DAG): Ningún módulo superior sabe de la existencia de ventas u operaciones.
--    - Internacionalización polimórfica: una sola tabla i18n.entity_translations con
--      UNIQUE (entity_type, entity_id, locale, field). El registry del módulo I18n es el SSOT
--      de qué entidades y campos son traducibles. Todo el texto vive ahí, el español incluido:
--      las tablas base no tienen columnas de texto.
--    - Inmutabilidad comercial: Las líneas de venta congelan descripción y precio unitario al momento de cotizar.
--    - Molde vs. Ejecución (eliminado nov 2026, migración RemoveBookingServices):
--      suppliers.itinerary_costs era la plantilla y operations.booking_services (la Central)
--      la ejecución real. Sin Central ya no hay clonado al confirmar.
-- ============================================================

CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- ============================================================
-- CREACIÓN DE LOS ESQUEMAS
-- ============================================================
CREATE SCHEMA IF NOT EXISTS "auth";
CREATE SCHEMA IF NOT EXISTS "people";
CREATE SCHEMA IF NOT EXISTS "catalog";
CREATE SCHEMA IF NOT EXISTS "pricing";
CREATE SCHEMA IF NOT EXISTS "suppliers";
CREATE SCHEMA IF NOT EXISTS "sales";
CREATE SCHEMA IF NOT EXISTS "billing";
CREATE SCHEMA IF NOT EXISTS "passengers";
CREATE SCHEMA IF NOT EXISTS "operations";
CREATE SCHEMA IF NOT EXISTS "i18n";


-- ############################################################
-- I18N: traducciones polimórficas
-- ############################################################

-- Traducción de cualquier entidad traducible, identificada por (entity_type, entity_id, locale, field).
-- No hay FK a entity_id: la tabla es polimórfica a propósito.
-- 'locale' usa los mismos códigos que catalog.languages.code (ISO 639-1 / BCP 47).
-- Acá vive TODO el texto de los catálogos, el español incluido: las tablas base no tienen
-- columnas de texto. El SSOT de qué es traducible es el TranslatableRegistry del módulo I18n.
CREATE TABLE i18n."entity_translations" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "entity_type" VARCHAR(64) NOT NULL,        -- 'Tour', 'Service', 'Itinerary', …
    "entity_id" UUID NOT NULL,
    "locale" VARCHAR(5) NOT NULL,              -- 'es', 'en', 'pt-BR'
    "field" VARCHAR(64) NOT NULL,              -- 'name', 'description', 'title', 'variantName'
    "value" VARCHAR(2000) NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NULL,
    "deleted_at" TIMESTAMPTZ NULL,
    CONSTRAINT "entity_translations_unique"
        UNIQUE ("entity_type", "entity_id", "locale", "field")
);


-- ############################################################
-- ##  MÓDULO: auth
-- ##  Propósito: Autenticación, control de acceso RBAC,
-- ##             sesiones activas, tokens y preferencias de UI.
-- ############################################################

-- Cuentas de autenticación (Login). Separada de cualquier ficha comercial o civil.
CREATE TABLE auth."accounts" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "email" VARCHAR(256) NOT NULL,
    "password_hash" VARCHAR(500) NOT NULL,
    "must_change_password" BOOLEAN NOT NULL DEFAULT TRUE,
    "is_system_seed" BOOLEAN NOT NULL DEFAULT FALSE,
    "password_reset_nonce" VARCHAR(64),
    "person_id" UUID,                          -- enlace lógico a people.people (sin FK EF: Auth no depende de People)
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ
);

CREATE UNIQUE INDEX "accounts_email_active_idx"
    ON auth."accounts" ("email")
    WHERE "is_active" = TRUE;

CREATE INDEX "accounts_is_active_idx" ON auth."accounts" ("is_active");
CREATE UNIQUE INDEX "accounts_person_id_active_idx"
    ON auth."accounts" ("person_id")
    WHERE "person_id" IS NOT NULL AND "is_active" = TRUE;


-- Preferencias de usuario (Persistencia del Tema, orden de App Launcher y Dock)
CREATE TABLE auth."account_preferences" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "account_id" UUID NOT NULL,
    "theme" VARCHAR(20) NOT NULL DEFAULT 'light',
    "is_dock_visible" BOOLEAN NOT NULL DEFAULT TRUE,
    "max_pinned_dock_apps" INTEGER NOT NULL DEFAULT 8,
    "launcher_app_order" JSONB NOT NULL DEFAULT '[]'::jsonb,
    "pinned_dock_app_ids" JSONB NOT NULL DEFAULT '[]'::jsonb,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ,
    CONSTRAINT "account_preferences_account_fkey"
        FOREIGN KEY ("account_id") REFERENCES auth."accounts"("id") ON DELETE CASCADE,
    CONSTRAINT "account_preferences_account_unique"
        UNIQUE ("account_id")
);


-- Roles de seguridad del sistema
CREATE TABLE auth."roles" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "name" VARCHAR(100) NOT NULL,
    "description" VARCHAR(500),
    "created_by" UUID,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ
);

CREATE UNIQUE INDEX "roles_name_active_idx"
    ON auth."roles" ("name")
    WHERE "is_active" = TRUE;


-- Asignación de Roles a Cuentas (N:M)
CREATE TABLE auth."account_roles" (
    "account_id" UUID NOT NULL,
    "role_id" UUID NOT NULL,
    CONSTRAINT "account_roles_pkey" PRIMARY KEY ("account_id", "role_id"),
    CONSTRAINT "account_roles_account_fkey"
        FOREIGN KEY ("account_id") REFERENCES auth."accounts"("id") ON DELETE CASCADE,
    CONSTRAINT "account_roles_role_fkey"
        FOREIGN KEY ("role_id") REFERENCES auth."roles"("id") ON DELETE CASCADE
);


-- Permisos granulares por Rol (Recurso + Acción)
CREATE TABLE auth."role_permissions" (
    "role_id" UUID NOT NULL,
    "resource" VARCHAR(100) NOT NULL,
    "action" VARCHAR(100) NOT NULL,
    CONSTRAINT "role_permissions_pkey" PRIMARY KEY ("role_id", "resource", "action"),
    CONSTRAINT "role_permissions_role_fkey"
        FOREIGN KEY ("role_id") REFERENCES auth."roles"("id") ON DELETE CASCADE
);


-- Sesiones activas de usuario
CREATE TABLE auth."sessions" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "account_id" UUID NOT NULL,
    "ip_address" VARCHAR(64) NOT NULL,
    "user_agent" VARCHAR(512),
    "is_persistent" BOOLEAN NOT NULL DEFAULT FALSE,
    "expires_at" TIMESTAMPTZ NOT NULL,
    "revoked_at" TIMESTAMPTZ,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ,
    CONSTRAINT "sessions_account_fkey"
        FOREIGN KEY ("account_id") REFERENCES auth."accounts"("id") ON DELETE CASCADE
);

CREATE INDEX "sessions_account_idx" ON auth."sessions" ("account_id");
CREATE INDEX "sessions_id_expires_idx" ON auth."sessions" ("id", "expires_at");


-- Tokens de API / Refresh tokens por sesión
CREATE TABLE auth."api_tokens" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "account_id" UUID NOT NULL,
    "session_id" UUID NOT NULL,
    "kind" VARCHAR(16) NOT NULL,
    "token_hash" VARCHAR(128) NOT NULL,
    "expires_at" TIMESTAMPTZ NOT NULL,
    "revoked_at" TIMESTAMPTZ,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ,
    CONSTRAINT "api_tokens_account_fkey"
        FOREIGN KEY ("account_id") REFERENCES auth."accounts"("id") ON DELETE CASCADE,
    CONSTRAINT "api_tokens_session_fkey"
        FOREIGN KEY ("session_id") REFERENCES auth."sessions"("id") ON DELETE CASCADE
);

CREATE INDEX "api_tokens_token_hash_idx" ON auth."api_tokens" ("token_hash");
CREATE INDEX "api_tokens_account_kind_idx" ON auth."api_tokens" ("account_id", "kind");
CREATE INDEX "api_tokens_session_idx" ON auth."api_tokens" ("session_id");


-- ############################################################
-- ##  MÓDULO: people
-- ##  Propósito: Identidad de persona natural o jurídica (TPT)
-- ##             y contactos 1:N (dirección, teléfono, email).
-- ##  Lo reutilizan suppliers (rol) y auth.accounts (enlace
-- ##  lógico, sin FK).
-- ############################################################

CREATE TABLE people."people" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ
);

CREATE INDEX "people_is_active_idx" ON people."people" ("is_active");

CREATE TABLE people."natural_persons" (
    "id" UUID PRIMARY KEY,
    "first_name" VARCHAR(255) NOT NULL,        -- nombre visible (puede ir nombres+apellidos juntos)
    "first_last_name" VARCHAR(100),
    "second_last_name" VARCHAR(100),
    "document_type" VARCHAR(20) NOT NULL,      -- 'Dni' | 'Passport'
    "document_number" VARCHAR(50) NOT NULL,
    "normalized_document_number" VARCHAR(50) NOT NULL,
    CONSTRAINT "natural_persons_people_fkey"
        FOREIGN KEY ("id") REFERENCES people."people"("id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "natural_persons_document_unique"
    ON people."natural_persons" ("document_type", "normalized_document_number");

CREATE TABLE people."legal_entities" (
    "id" UUID PRIMARY KEY,
    "legal_name" VARCHAR(255) NOT NULL,
    "ruc" VARCHAR(11) NOT NULL,
    CONSTRAINT "legal_entities_people_fkey"
        FOREIGN KEY ("id") REFERENCES people."people"("id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "legal_entities_ruc_unique" ON people."legal_entities" ("ruc");
CREATE INDEX "legal_entities_legal_name_idx" ON people."legal_entities" ("legal_name");

CREATE TABLE people."addresses" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "person_id" UUID NOT NULL,
    "label" VARCHAR(80),
    "line" VARCHAR(500) NOT NULL,
    "reference" VARCHAR(300),
    "postal_code" VARCHAR(20),
    "ubigeo_sunat" VARCHAR(6),
    "is_default" BOOLEAN NOT NULL DEFAULT FALSE,
    "is_document_address" BOOLEAN NOT NULL DEFAULT FALSE,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ,
    CONSTRAINT "addresses_person_fkey"
        FOREIGN KEY ("person_id") REFERENCES people."people"("id") ON DELETE CASCADE
);

CREATE INDEX "addresses_person_id_idx" ON people."addresses" ("person_id");
CREATE INDEX "addresses_is_active_idx" ON people."addresses" ("is_active");

CREATE TABLE people."phones" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "person_id" UUID NOT NULL,
    "number" VARCHAR(50) NOT NULL,
    "type" VARCHAR(20) NOT NULL,               -- Mobile, Landline, WhatsApp, Other
    "is_primary" BOOLEAN NOT NULL DEFAULT FALSE,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ,
    CONSTRAINT "phones_person_fkey"
        FOREIGN KEY ("person_id") REFERENCES people."people"("id") ON DELETE CASCADE
);

CREATE INDEX "phones_person_id_idx" ON people."phones" ("person_id");
CREATE INDEX "phones_is_active_idx" ON people."phones" ("is_active");

CREATE TABLE people."contact_emails" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "person_id" UUID NOT NULL,
    "email" VARCHAR(255) NOT NULL,
    "type" VARCHAR(20) NOT NULL,               -- Personal, Work, Other
    "is_primary" BOOLEAN NOT NULL DEFAULT FALSE,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ,
    CONSTRAINT "contact_emails_person_fkey"
        FOREIGN KEY ("person_id") REFERENCES people."people"("id") ON DELETE CASCADE
);

CREATE INDEX "contact_emails_person_id_idx" ON people."contact_emails" ("person_id");
CREATE INDEX "contact_emails_is_active_idx" ON people."contact_emails" ("is_active");


-- ############################################################
-- ##  MÓDULO 1: catalog
-- ##  Propósito: Definición de Idiomas, Monedas maestras, Tours,
-- ##             Servicios, Itinerarios y traducciones (i18n).
-- ############################################################

-- [ISO 639-1 / BCP 47] Catálogo maestro de Idiomas soportados por el sistema
CREATE TABLE catalog."languages" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "code" VARCHAR(5) NOT NULL,                -- 'es', 'en', 'pt-BR', 'fr', 'de'
    "name" VARCHAR(50) NOT NULL,               -- 'Español', 'English'
    "is_default" BOOLEAN NOT NULL DEFAULT FALSE,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "languages_code_unique" UNIQUE ("code")
);

-- Solo un idioma predeterminado del sistema a la vez (índice parcial único)
CREATE UNIQUE INDEX "languages_single_default_idx"
    ON catalog."languages" ("is_default")
    WHERE "is_default" = TRUE;


-- [ISO 4217] Catálogo maestro de Monedas oficiales (para nombres, símbolos y selects UI)
CREATE TABLE catalog."currencies" (
    "id" UUID PRIMARY KEY,                     -- Guid de cliente (AggregateRoot)
    "code" VARCHAR(3) NOT NULL,                -- 'USD', 'PEN', 'EUR', 'BRL', 'GBP' (único si activo)
    "name" VARCHAR(50) NOT NULL,               -- 'US Dollar', 'Peruvian Sol', 'Euro'
    "symbol" VARCHAR(5) NOT NULL,             -- '$', 'S/', '€', 'R$', '£'
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ
);

CREATE UNIQUE INDEX "currencies_code_active_idx"
    ON catalog."currencies" ("code")
    WHERE "is_active" = TRUE;

CREATE INDEX "currencies_is_active_idx" ON catalog."currencies" ("is_active");


-- Servicios atómicos reutilizables (entradas, guiados, traslados, alimentación)
-- Nota: La tabla base solo guarda lo estructural; el nombre vive en i18n.entity_translations
--       (entity_type = 'Service', field = 'name'), en todos los idiomas incluido el español.
CREATE TABLE catalog."services" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);


-- Recomendaciones maestras ("Llevar bloqueador solar", "Zapatos de trekking")
CREATE TABLE catalog."recommendations" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);


-- Categorías maestras de tour ("Trekking", "Cultural", "Aventura")
CREATE TABLE catalog."tour_categories" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);


-- Destinos maestros ("Cusco", "Valle Sagrado", "Arequipa") — catálogo plano, sin jerarquía
CREATE TABLE catalog."destinations" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);


-- Etiquetas libres, creables al vuelo desde el picker del tour
CREATE TABLE catalog."tags" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);


-- Paquete o Tour turístico
-- Nota: La duración (días/noches) es estructural; el nombre y la descripción viven en
--       i18n.entity_translations (entity_type = 'Tour'), en todos los idiomas incluido el español.
CREATE TABLE catalog."tours" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "days" INTEGER NOT NULL,
    "nights" INTEGER NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NULL,
    "deleted_at" TIMESTAMPTZ NULL,
    CONSTRAINT "tours_days_check" CHECK ("days" > 0),
    CONSTRAINT "tours_nights_check" CHECK ("nights" >= 0)
);


-- Galería de imágenes del tour
CREATE TABLE catalog."tour_images" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "tour_id" UUID NOT NULL,
    "url" TEXT NOT NULL,
    "is_cover" BOOLEAN NOT NULL DEFAULT FALSE,
    "sort_order" INTEGER NOT NULL DEFAULT 0,
    "alt_text" TEXT,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "tour_images_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE
);


-- Servicios que incluye o no incluye un tour (Inclusiones / Exclusiones)
CREATE TABLE catalog."tour_services" (
    "tour_id" UUID NOT NULL,
    "service_id" UUID NOT NULL,
    "is_included" BOOLEAN NOT NULL,            -- TRUE = Incluido, FALSE = No incluido
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "tour_services_pkey" PRIMARY KEY ("tour_id", "service_id"),
    CONSTRAINT "tour_services_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE,
    -- Nota: en runtime EF aplica RESTRICT para esta FK, no CASCADE como dice acá. Ver docs/database.md.
    CONSTRAINT "tour_services_service_fkey"
        FOREIGN KEY ("service_id") REFERENCES catalog."services"("id") ON DELETE CASCADE
);


-- Recomendaciones asociadas a un tour
CREATE TABLE catalog."tour_recommendations" (
    "tour_id" UUID NOT NULL,
    "recommendation_id" UUID NOT NULL,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "tour_recommendations_pkey" PRIMARY KEY ("tour_id", "recommendation_id"),
    CONSTRAINT "tour_recommendations_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE,
    -- Nota: en runtime EF aplica RESTRICT para esta FK, no CASCADE como dice acá. Ver docs/database.md.
    CONSTRAINT "tour_recommendations_recommendation_fkey"
        FOREIGN KEY ("recommendation_id") REFERENCES catalog."recommendations"("id") ON DELETE CASCADE
);


-- Categorías asociadas a un tour
-- Nota: sin created_at/updated_at — a diferencia de tour_services/tour_recommendations arriba,
--       esta tabla no hereda BaseEntity en EF (mismo patrón que TourRecommendation): el vínculo
--       es el dato, sin auditoría propia.
CREATE TABLE catalog."tour_category_links" (
    "tour_id" UUID NOT NULL,
    "tour_category_id" UUID NOT NULL,
    CONSTRAINT "tour_category_links_pkey" PRIMARY KEY ("tour_id", "tour_category_id"),
    CONSTRAINT "tour_category_links_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE,
    -- Nota: en runtime EF aplica RESTRICT para esta FK, no CASCADE como dice acá. Ver docs/database.md.
    CONSTRAINT "tour_category_links_tour_category_fkey"
        FOREIGN KEY ("tour_category_id") REFERENCES catalog."tour_categories"("id") ON DELETE CASCADE
);


-- Destinos asociados a un tour (sin created_at/updated_at, ver nota arriba)
CREATE TABLE catalog."tour_destination_links" (
    "tour_id" UUID NOT NULL,
    "destination_id" UUID NOT NULL,
    CONSTRAINT "tour_destination_links_pkey" PRIMARY KEY ("tour_id", "destination_id"),
    CONSTRAINT "tour_destination_links_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE,
    -- Nota: en runtime EF aplica RESTRICT para esta FK, no CASCADE como dice acá. Ver docs/database.md.
    CONSTRAINT "tour_destination_links_destination_fkey"
        FOREIGN KEY ("destination_id") REFERENCES catalog."destinations"("id") ON DELETE CASCADE
);


-- Tags asociados a un tour (sin created_at/updated_at, ver nota arriba)
CREATE TABLE catalog."tour_tag_links" (
    "tour_id" UUID NOT NULL,
    "tag_id" UUID NOT NULL,
    CONSTRAINT "tour_tag_links_pkey" PRIMARY KEY ("tour_id", "tag_id"),
    CONSTRAINT "tour_tag_links_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE,
    -- Nota: en runtime EF aplica RESTRICT para esta FK, no CASCADE como dice acá. Ver docs/database.md.
    CONSTRAINT "tour_tag_links_tag_fkey"
        FOREIGN KEY ("tag_id") REFERENCES catalog."tags"("id") ON DELETE CASCADE
);


-- Días del itinerario (Día 1: City Tour, Día 2: Valle Sagrado, etc.)
CREATE TABLE catalog."itineraries" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "tour_id" UUID NOT NULL,
    "day_number" INTEGER NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "itineraries_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE,
    CONSTRAINT "itineraries_day_number_check" CHECK ("day_number" > 0),
    CONSTRAINT "itineraries_tour_day_unique" UNIQUE ("tour_id", "day_number")
);


-- ############################################################
-- ##  MÓDULO 2: pricing
-- ##  Propósito: Definir precios de venta, vigencias y suplementos.
-- ##  Depende de: catalog (currencies, tours).
-- ############################################################

-- Registro histórico de tipos de cambio diarios
CREATE TABLE pricing."exchange_rates" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "rate_date" DATE NOT NULL,
    "base_currency_id" UUID NOT NULL,
    "target_currency_id" UUID NOT NULL,
    "buy_rate" DECIMAL(12,6) NOT NULL,
    "sell_rate" DECIMAL(12,6) NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ,
    CONSTRAINT "exchange_rates_currencies_check" CHECK ("base_currency_id" <> "target_currency_id"),
    CONSTRAINT "exchange_rates_buy_rate_check" CHECK ("buy_rate" > 0),
    CONSTRAINT "exchange_rates_sell_rate_check" CHECK ("sell_rate" > 0),
    CONSTRAINT "exchange_rates_base_currency_fkey"
        FOREIGN KEY ("base_currency_id") REFERENCES catalog."currencies"("id") ON DELETE RESTRICT,
    CONSTRAINT "exchange_rates_target_currency_fkey"
        FOREIGN KEY ("target_currency_id") REFERENCES catalog."currencies"("id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "exchange_rates_active_idx"
    ON pricing."exchange_rates" ("rate_date", "base_currency_id", "target_currency_id")
    WHERE "is_active" = TRUE;

CREATE INDEX "exchange_rates_base_currency_idx" ON pricing."exchange_rates" ("base_currency_id");
CREATE INDEX "exchange_rates_target_currency_idx" ON pricing."exchange_rates" ("target_currency_id");
CREATE INDEX "exchange_rates_rate_date_idx" ON pricing."exchange_rates" ("rate_date" DESC);


-- ------------------------------------------------------------------
-- Tarifario por variantes (modelo de variantes de producto, tipo Odoo)
-- Reemplaza la matriz plana `rates`: en vez de una fila por combinación,
-- se declara por qué ejes varía el tour y cuánto suma cada valor.
-- Todos los precios son POR PASAJERO. Ver docs/pricing-variants.md.
-- ------------------------------------------------------------------

-- Vocabulario global de ejes. El nombre visible vive en i18n.entity_translations.
CREATE TABLE pricing."variant_attributes" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "code" VARCHAR(50) NOT NULL,               -- 'SERVICE_MODALITY', 'PASSENGER_TYPE', 'NATIONALITY_TYPE', 'ROOM_TYPE'
    "sort_order" INTEGER NOT NULL DEFAULT 0,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE UNIQUE INDEX "variant_attributes_code_uidx"
    ON pricing."variant_attributes" ("code") WHERE "is_active" = TRUE;


-- Valores posibles de cada eje ('SHARED', 'ADULT'…). Nombre visible en i18n.
CREATE TABLE pricing."variant_attribute_values" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "variant_attribute_id" UUID NOT NULL,
    "code" VARCHAR(50) NOT NULL,
    "sort_order" INTEGER NOT NULL DEFAULT 0,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "variant_attribute_values_attribute_fkey"
        FOREIGN KEY ("variant_attribute_id") REFERENCES pricing."variant_attributes"("id") ON DELETE CASCADE
);
CREATE UNIQUE INDEX "variant_attribute_values_code_uidx"
    ON pricing."variant_attribute_values" ("variant_attribute_id", "code") WHERE "is_active" = TRUE;


-- Cabecera del tarifario: precio base por pasajero y moneda de TODO el tarifario.
CREATE TABLE pricing."tour_tariffs" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "tour_id" UUID NOT NULL,
    "base_price" DECIMAL(12,2) NOT NULL,       -- por pasajero, antes de los extras de los valores
    "currency_id" UUID NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "tour_tariffs_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE,
    CONSTRAINT "tour_tariffs_currency_fkey"
        FOREIGN KEY ("currency_id") REFERENCES catalog."currencies"("id") ON DELETE RESTRICT,
    CONSTRAINT "tour_tariffs_base_price_check" CHECK ("base_price" >= 0)
);
CREATE UNIQUE INDEX "tour_tariffs_tour_uidx"
    ON pricing."tour_tariffs" ("tour_id") WHERE "is_active" = TRUE;


-- Por qué ejes varía ESTE tour. Un full day simplemente no tiene línea de acomodación.
CREATE TABLE pricing."tour_attribute_lines" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "tour_id" UUID NOT NULL,
    "variant_attribute_id" UUID NOT NULL,
    "creation_mode" VARCHAR(20) NOT NULL,      -- 'Dynamic' | 'Always' | 'Never'
    "sort_order" INTEGER NOT NULL DEFAULT 0,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "tour_attribute_lines_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE,
    CONSTRAINT "tour_attribute_lines_attribute_fkey"
        FOREIGN KEY ("variant_attribute_id") REFERENCES pricing."variant_attributes"("id") ON DELETE RESTRICT
);
CREATE UNIQUE INDEX "tour_attribute_lines_uidx"
    ON pricing."tour_attribute_lines" ("tour_id", "variant_attribute_id") WHERE "is_active" = TRUE;


-- Valores habilitados para el tour + cuánto suma (o resta) cada uno, por pasajero.
CREATE TABLE pricing."tour_attribute_values" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "tour_attribute_line_id" UUID NOT NULL,
    "variant_attribute_value_id" UUID NOT NULL,
    "price_extra" DECIMAL(12,2) NOT NULL DEFAULT 0,  -- ADMITE NEGATIVOS: 'estudiante -89'
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "tour_attribute_values_line_fkey"
        FOREIGN KEY ("tour_attribute_line_id") REFERENCES pricing."tour_attribute_lines"("id") ON DELETE CASCADE,
    CONSTRAINT "tour_attribute_values_value_fkey"
        FOREIGN KEY ("variant_attribute_value_id") REFERENCES pricing."variant_attribute_values"("id") ON DELETE RESTRICT
);
CREATE UNIQUE INDEX "tour_attribute_values_uidx"
    ON pricing."tour_attribute_values" ("tour_attribute_line_id", "variant_attribute_value_id") WHERE "is_active" = TRUE;


-- La combinación concreta y vendible. Con modo Dynamic nace al vender, no antes.
CREATE TABLE pricing."tour_variants" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "tour_id" UUID NOT NULL,
    -- Ids de tour_attribute_values ordenados. Es la identidad de la combinación: un conjunto
    -- de filas hijas no se puede indexar como único, y sin esto dos ventas simultáneas de una
    -- combinación nueva la duplicarían. Vacía = el tour no varía por nada.
    "combination_signature" VARCHAR(512) NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "tour_variants_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE
);
CREATE UNIQUE INDEX "tour_variants_signature_uidx"
    ON pricing."tour_variants" ("tour_id", "combination_signature") WHERE "is_active" = TRUE;


-- Los valores que componen la combinación.
CREATE TABLE pricing."tour_variant_values" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "tour_variant_id" UUID NOT NULL,
    "tour_attribute_value_id" UUID NOT NULL,
    -- Desnormalizado desde la línea, solo para poder poner único (variante, eje): sin él nada
    -- impediría una variante que declare SHARED y PRIVATE a la vez.
    "variant_attribute_id" UUID NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "tour_variant_values_variant_fkey"
        FOREIGN KEY ("tour_variant_id") REFERENCES pricing."tour_variants"("id") ON DELETE CASCADE,
    CONSTRAINT "tour_variant_values_tour_value_fkey"
        FOREIGN KEY ("tour_attribute_value_id") REFERENCES pricing."tour_attribute_values"("id") ON DELETE RESTRICT,
    CONSTRAINT "tour_variant_values_attribute_fkey"
        FOREIGN KEY ("variant_attribute_id") REFERENCES pricing."variant_attributes"("id") ON DELETE RESTRICT
);
CREATE UNIQUE INDEX "tour_variant_values_uidx"
    ON pricing."tour_variant_values" ("tour_variant_id", "variant_attribute_id") WHERE "is_active" = TRUE;


-- Tramos por volumen: un privado para 2 pax no cuesta lo mismo por cabeza que para 8, y esa
-- diferencia NO es separable por atributo. No se modela como eje porque es un rango numérico.
CREATE TABLE pricing."variant_price_tiers" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "tour_variant_id" UUID NOT NULL,
    "min_pax" INTEGER NOT NULL,
    "max_pax" INTEGER NOT NULL,
    "price_per_pax" DECIMAL(12,2) NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "variant_price_tiers_variant_fkey"
        FOREIGN KEY ("tour_variant_id") REFERENCES pricing."tour_variants"("id") ON DELETE CASCADE,
    CONSTRAINT "variant_price_tiers_pax_check" CHECK ("min_pax" > 0 AND "max_pax" >= "min_pax"),
    CONSTRAINT "variant_price_tiers_price_check" CHECK ("price_per_pax" >= 0)
);
CREATE INDEX "variant_price_tiers_variant_idx"
    ON pricing."variant_price_tiers" ("tour_variant_id", "min_pax");
-- El solapamiento de tramos de una misma variante se valida en la capa de aplicación: dos tramos
-- que cubran el mismo nº de pax harían que el precio dependa de cuál lea primero la consulta.


-- Extras cobrables del tour (almuerzo, entrada opcional, tren Vistadome). NO son ejes de
-- variante: se venden como línea aparte de la reserva. Nombre visible en i18n.
CREATE TABLE pricing."tour_add_ons" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "tour_id" UUID NOT NULL,
    "code" VARCHAR(50) NOT NULL,               -- 'SINGLE_ROOM', 'TRAIN_VISTADOME'
    "unit_price" DECIMAL(12,2) NOT NULL,
    "currency_id" UUID NOT NULL,
    "metadata" JSONB,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "tour_add_ons_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE CASCADE,
    CONSTRAINT "tour_add_ons_currency_fkey"
        FOREIGN KEY ("currency_id") REFERENCES catalog."currencies"("id") ON DELETE RESTRICT
);


-- ############################################################
-- ##  MÓDULO 3: suppliers
-- ##  Propósito: Rol de proveedor (1:1 sobre people.people) y
-- ##             plantilla teórica de costos.
-- ##  Depende de: people, catalog (services, itineraries, currencies).
-- ############################################################

-- Categorías de proveedores (Hoteles, Guías, Transportes, Trenes, Restaurantes)
CREATE TABLE suppliers."supplier_categories" (
    "id" UUID PRIMARY KEY,                     -- Guid de cliente (AggregateRoot)
    "name" VARCHAR(150) NOT NULL,              -- único si activo
    "color_hex" VARCHAR(7),                    -- '#RRGGBB' opcional
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ
);

CREATE UNIQUE INDEX "supplier_categories_name_active_idx"
    ON suppliers."supplier_categories" ("name")
    WHERE "is_active" = TRUE;

CREATE INDEX "supplier_categories_is_active_idx"
    ON suppliers."supplier_categories" ("is_active");


-- Rol de proveedor: identidad y contactos viven en people.*
CREATE TABLE suppliers."suppliers" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "person_id" UUID NOT NULL,
    "category_id" UUID NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ,
    "deleted_at" TIMESTAMPTZ,
    CONSTRAINT "suppliers_person_fkey"
        FOREIGN KEY ("person_id") REFERENCES people."people"("id")
        ON DELETE RESTRICT,
    CONSTRAINT "suppliers_category_fkey"
        FOREIGN KEY ("category_id") REFERENCES suppliers."supplier_categories"("id")
        ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "suppliers_person_id_unique" ON suppliers."suppliers" ("person_id");


-- Tarifario de compra acordado con cada proveedor para un servicio
CREATE TABLE suppliers."supplier_services" (
    "supplier_id" UUID NOT NULL,
    "service_id" UUID NOT NULL,
    "net_cost" DECIMAL(12,2) NOT NULL,
    "currency_id" UUID NOT NULL,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "supplier_services_pkey" PRIMARY KEY ("supplier_id", "service_id"),
    CONSTRAINT "supplier_services_supplier_fkey"
        FOREIGN KEY ("supplier_id") REFERENCES suppliers."suppliers"("id") ON DELETE CASCADE,
    CONSTRAINT "supplier_services_service_fkey"
        FOREIGN KEY ("service_id") REFERENCES catalog."services"("id") ON DELETE CASCADE,
    CONSTRAINT "supplier_services_currency_fkey"
        FOREIGN KEY ("currency_id") REFERENCES catalog."currencies"("id") ON DELETE RESTRICT,
    CONSTRAINT "supplier_services_cost_check" CHECK ("net_cost" >= 0)
);


-- PLANTILLA / MOLDE DE COSTOS TEÓRICOS:
-- Define cuánto cuesta ESTIMADAMENTE operar un día de este tour.
-- (nov 2026: el clonado a operations.booking_services se eliminó con la Central,
-- migración RemoveBookingServices; estas filas ya no alimentan ninguna ejecución).
CREATE TABLE suppliers."itinerary_costs" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "itinerary_id" UUID NOT NULL,
    "service_id" UUID NOT NULL,
    "supplier_id" UUID,                        -- Proveedor sugerido por defecto
    "charge_type" VARCHAR(30) NOT NULL,        -- 'PER_PERSON', 'PER_GROUP', 'FREE'
    "cost_amount" DECIMAL(12,2) NOT NULL,
    "currency_id" UUID NOT NULL,
    "max_capacity" INTEGER,                    -- Capacidad máx si es por grupo (ej: van para 15)
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "itinerary_costs_itinerary_fkey"
        FOREIGN KEY ("itinerary_id") REFERENCES catalog."itineraries"("id") ON DELETE CASCADE,
    CONSTRAINT "itinerary_costs_service_fkey"
        FOREIGN KEY ("service_id") REFERENCES catalog."services"("id") ON DELETE CASCADE,
    CONSTRAINT "itinerary_costs_supplier_fkey"
        FOREIGN KEY ("supplier_id") REFERENCES suppliers."suppliers"("id") ON DELETE SET NULL,
    CONSTRAINT "itinerary_costs_currency_fkey"
        FOREIGN KEY ("currency_id") REFERENCES catalog."currencies"("id") ON DELETE RESTRICT,
    CONSTRAINT "itinerary_costs_charge_type_check"
        CHECK ("charge_type" IN ('PER_PERSON', 'PER_GROUP', 'FREE')),
    CONSTRAINT "itinerary_costs_amount_check" CHECK ("cost_amount" >= 0),
    CONSTRAINT "itinerary_costs_capacity_check"
        CHECK ("max_capacity" IS NULL OR "max_capacity" > 0)
);


-- ############################################################
-- ##  MÓDULO 4: sales
-- ##  Propósito: Clientes, Vendedores (unidos a auth.accounts)
-- ##             y Cotizaciones/Ventas con snapshots inmutables.
-- ##  Depende de: auth, catalog, pricing.
-- ############################################################

-- Persona o empresa que solicita la cotización / compra
CREATE TABLE sales."customers" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "full_name" VARCHAR(255) NOT NULL,
    "document_type" VARCHAR(20),
    "document_number" VARCHAR(50),
    "phone" VARCHAR(50),
    "email" VARCHAR(255),
    "origin_channel" VARCHAR(50),              -- 'WEB', 'WHATSAPP', 'AGENCY_PARTNER'
    "language_id" UUID,                        -- Preferencia guardada del cliente (nullable)
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "customers_language_fkey"
        FOREIGN KEY ("language_id") REFERENCES catalog."languages"("id") ON DELETE SET NULL
);


-- [+] VENDEDOR UNIDO A CUENTA DE AUTH:
-- Representa el perfil comercial de un usuario del sistema (auth.accounts).
CREATE TABLE sales."sellers" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "account_id" UUID UNIQUE,                  -- Enlace 1:1 con la cuenta de login
    "full_name" VARCHAR(255) NOT NULL,
    "email" VARCHAR(255),
    "phone" VARCHAR(50),
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "sellers_account_fkey"
        FOREIGN KEY ("account_id") REFERENCES auth."accounts"("id") ON DELETE SET NULL
);


-- COTIZACIÓN / RESERVA (CABECERA) — el "paquete"
-- Registra el trato comercial, su estado y snapshots inmutables. NO lleva tour: un paquete
-- puede cotizar varios, y cada uno va en su línea (booking_items.tour_id).
CREATE TABLE sales."bookings" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "code" VARCHAR(50),                        -- Código legible para personas: "BK-2026-0845"
    -- Nombre del paquete: lo escribe el asesor (name_is_custom) o se arma con los tours de
    -- las líneas ("Cusco + Arequipa"); sin líneas es el código. Nunca vacío.
    "name" VARCHAR(200) NOT NULL,
    "name_is_custom" BOOLEAN NOT NULL DEFAULT FALSE,
    "customer_id" UUID NOT NULL,
    "seller_id" UUID,                          -- Asesor comercial asignado
    "language_id" UUID NOT NULL,               -- [Snapshot i18n] Idioma exacto en que se emitió
    "travel_date" DATE,                        -- Tentativa en cotización; obligatoria al confirmar
    "status" VARCHAR(30) NOT NULL DEFAULT 'QUOTE', -- 'QUOTE', 'CONFIRMED', 'CANCELLED'
    -- PAX rector: total de viajeros del paquete. Rige los cálculos de las líneas; una línea
    -- puede llevar menos pax, y si lo excede se avisa (no se bloquea).
    "pax_count" INTEGER NOT NULL DEFAULT 1,

    -- Snapshot financiero del momento de la venta (ISO congelado, no FK). El tipo de cambio
    -- se congela por línea (booking_items.exchange_rate_used), porque cada tour puede venir
    -- en una moneda distinta.
    "main_currency" VARCHAR(3) NOT NULL DEFAULT 'USD',

    "total_amount" DECIMAL(12,2) NOT NULL DEFAULT 0, -- Sumatoria calculada de booking_items
    "cancellation_reason" VARCHAR(100),        -- Si status = 'CANCELLED'
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT "bookings_customer_fkey"
        FOREIGN KEY ("customer_id") REFERENCES sales."customers"("id") ON DELETE RESTRICT,

    CONSTRAINT "bookings_seller_fkey"
        FOREIGN KEY ("seller_id") REFERENCES sales."sellers"("id") ON DELETE SET NULL,

    CONSTRAINT "bookings_language_fkey"
        FOREIGN KEY ("language_id") REFERENCES catalog."languages"("id") ON DELETE RESTRICT,

    CONSTRAINT "bookings_code_unique" UNIQUE ("code"),
    CONSTRAINT "bookings_status_check"
        CHECK ("status" IN ('QUOTE', 'CONFIRMED', 'CANCELLED')),
    CONSTRAINT "bookings_pax_count_check" CHECK ("pax_count" > 0),
    CONSTRAINT "bookings_total_amount_check" CHECK ("total_amount" >= 0)
);


-- LÍNEAS DE VENTA (DETALLE)
-- Congela los conceptos facturados al cliente en texto plano en el idioma del booking.
CREATE TABLE sales."booking_items" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "booking_id" UUID NOT NULL,
    -- El tour de la línea (variante o extra). Redundante con tour_variants.tour_id, pero evita
    -- el join en listados, Operaciones y el nombre del paquete. Se congela con su nombre en el
    -- idioma de la cotización.
    "tour_id" UUID NOT NULL,
    "tour_name" VARCHAR(200) NOT NULL,
    -- Posición del tour dentro del paquete; los extras llevan el de su tour. Define el orden de
    -- los días del itinerario del paquete y del nombre autogenerado.
    "sort_order" INTEGER NOT NULL DEFAULT 0,
    "tour_variant_id" UUID,                    -- Combinación vendida (si la línea es de tour)
    "tour_add_on_id" UUID,                     -- Extra vendido (si la línea es de extra)
    -- Combinación congelada tal como se vendió ('PRIVATE · ADULT'). Los valores del tarifario
    -- se pueden renombrar o archivar después; sin esto la reserva vieja pierde su explicación.
    "variant_label" VARCHAR(300),
    "description" VARCHAR(255) NOT NULL,      -- Descripción congelada en el idioma de la venta
    "quantity" INTEGER NOT NULL,               -- Nº de pasajeros: el precio unitario es por pax
    "unit_price" DECIMAL(12,2) NOT NULL,
    "subtotal" DECIMAL(12,2) NOT NULL,
    -- Tasa y fecha con las que se convirtió a main_currency, a fecha de cotización (no de
    -- viaje). NULL cuando la moneda del tarifario ya era la del paquete.
    "exchange_rate_used" DECIMAL(18,6),
    "rate_date" DATE,
    -- Marca de modificado: cualquier edición del snapshot la enciende. Los reportes agrupan por
    -- este flag para no vender un tour modificado como el tour base. No se apaga sola.
    "is_customized" BOOLEAN NOT NULL DEFAULT FALSE,
    "customization_notes" VARCHAR(1000),       -- Notas del asesor ("sin tren a pedido del cliente")
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "booking_items_booking_fkey"
        FOREIGN KEY ("booking_id") REFERENCES sales."bookings"("id") ON DELETE CASCADE,
    -- No se puede borrar un tour si está cotizado en alguna reserva
    CONSTRAINT "booking_items_tour_fkey"
        FOREIGN KEY ("tour_id") REFERENCES catalog."tours"("id") ON DELETE RESTRICT,
    CONSTRAINT "booking_items_tour_variant_fkey"
        FOREIGN KEY ("tour_variant_id") REFERENCES pricing."tour_variants"("id") ON DELETE RESTRICT,
    CONSTRAINT "booking_items_tour_add_on_fkey"
        FOREIGN KEY ("tour_add_on_id") REFERENCES pricing."tour_add_ons"("id") ON DELETE RESTRICT,
    -- Una línea es una variante O un extra, nunca ambos ni ninguno.
    CONSTRAINT "booking_items_line_xor_check"
        CHECK ((("tour_variant_id" IS NOT NULL)::int + ("tour_add_on_id" IS NOT NULL)::int) = 1),
    CONSTRAINT "booking_items_quantity_check" CHECK ("quantity" > 0),
    CONSTRAINT "booking_items_unit_price_check" CHECK ("unit_price" >= 0),
    CONSTRAINT "booking_items_subtotal_check" CHECK ("subtotal" >= 0)
);


-- Opciones elegidas al reservar de ejes marcados 'Never' en el tarifario (restricción
-- alimentaria, punto de recojo). No cambian el precio ni la variante — por eso no son parte de
-- la combinación — pero operaciones las necesita, así que viajan como dato de la línea.
CREATE TABLE sales."booking_item_values" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "booking_item_id" UUID NOT NULL,
    "tour_attribute_value_id" UUID NOT NULL,
    -- Desnormalizado, solo para poder poner único (línea, eje): sin él nada impediría elegir
    -- 'vegano' y 'celíaco' a la vez en el mismo eje.
    "variant_attribute_id" UUID NOT NULL,
    "value_label" VARCHAR(150) NOT NULL,       -- Congelado, como variant_label
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NULL,
    CONSTRAINT "booking_item_values_item_fkey"
        FOREIGN KEY ("booking_item_id") REFERENCES sales."booking_items"("id") ON DELETE CASCADE,
    CONSTRAINT "booking_item_values_value_fkey"
        FOREIGN KEY ("tour_attribute_value_id") REFERENCES pricing."tour_attribute_values"("id") ON DELETE RESTRICT
);
CREATE UNIQUE INDEX "booking_item_values_axis_uidx"
    ON sales."booking_item_values" ("booking_item_id", "variant_attribute_id") WHERE "is_active" = TRUE;


-- Motivos de reversión/revivido de reservas (catálogo global). El motivo es obligatorio en toda
-- reversión junto al detalle libre.
CREATE TABLE sales."reversal_reasons" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "name" VARCHAR(120) NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NULL,
    CONSTRAINT "reversal_reasons_name_unique" UNIQUE ("name")
);


-- Historial append-only de TODA transición de estado de una reserva (confirmar, cancelar,
-- revertir, revivir). Sin update ni delete: sólo se inserta.
CREATE TABLE sales."booking_status_transitions" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "booking_id" UUID NOT NULL,
    "from_status" VARCHAR(20) NOT NULL,
    "to_status" VARCHAR(20) NOT NULL,
    "reason_id" UUID,                          -- Motivo (sólo reversiones/revividos)
    "detail" VARCHAR(1000),                    -- Detalle libre obligatorio en reversiones
    "created_by_account_id" UUID NOT NULL,     -- Quién hizo la transición
    -- Foto de la cascada (conteos anulados, requiresManualRefund). JSON libre.
    "snapshot_json" TEXT,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NULL,
    CONSTRAINT "booking_status_transitions_booking_fkey"
        FOREIGN KEY ("booking_id") REFERENCES sales."bookings"("id") ON DELETE RESTRICT,
    CONSTRAINT "booking_status_transitions_reason_fkey"
        FOREIGN KEY ("reason_id") REFERENCES sales."reversal_reasons"("id") ON DELETE RESTRICT
);
CREATE INDEX "booking_status_transitions_booking_idx"
    ON sales."booking_status_transitions" ("booking_id");


-- ############################################################
-- ##  MÓDULO 5: billing
-- ##  Propósito: Titulares de pago y abonos fraccionados.
-- ##  Depende de: sales.
-- ############################################################

-- Titular de pago: la cuenta por cobrar real de la agencia sobre esa reserva.
-- El caso normal es UN titular con el 100% del total, creado automáticamente cuando la reserva
-- pasa a tener algo que cobrar. Varios titulares existen sólo si la agencia va a cobrarle por
-- separado a cada uno; repartir el gasto entre amigos es información comercial, no una cuenta
-- por cobrar, y se maneja en los ítems de la reserva.
CREATE TABLE billing."payment_holders" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "booking_id" UUID NOT NULL,
    "full_name" VARCHAR(255) NOT NULL,
    -- Responsabilidad financiera, SIEMPRE en la moneda principal de la reserva.
    -- La suma de los titulares activos no puede superar bookings.total_amount.
    "assigned_amount" DECIMAL(12,2) NOT NULL,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "payment_holders_booking_fkey"
        FOREIGN KEY ("booking_id") REFERENCES sales."bookings"("id") ON DELETE CASCADE,
    CONSTRAINT "payment_holders_assigned_amount_check" CHECK ("assigned_amount" > 0)
);


-- Movimientos de dinero de un titular: abonos y devoluciones.
--
-- Guarda las dos caras de la operación porque en turismo las tarifas están dolarizadas pero el
-- cliente paga en moneda local: "amount"/"currency" es lo que entró de verdad (380 PEN) y
-- "converted_amount" su equivalente en la moneda de la reserva (100 USD), con "exchange_rate"
-- congelado. La tasa se congela porque una auditoría tiene que poder reconstruir por qué esos 380
-- soles liquidaron 100 dólares, y la tasa de hoy no explica un abono de hace seis meses.
--
-- SÓLO "converted_amount" mueve el saldo: sumar montos en monedas distintas daría un número sin
-- sentido.
--
-- Una devolución es otra fila de esta misma tabla con "reverses_payment_id" apuntando al abono que
-- revierte, y su monto va en POSITIVO — lo que la vuelve negativa para el saldo es el vínculo, no
-- el signo. No se edita ni se borra el original: la cuenta se corrige sumando un movimiento en
-- contra, que es como se corrige una cuenta por cobrar sin perder el rastro.
CREATE TABLE billing."payments" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "payment_holder_id" UUID NOT NULL,
    -- No nulo = esta fila es una devolución del abono al que apunta.
    "reverses_payment_id" UUID,
    "amount" DECIMAL(12,2) NOT NULL,           -- Lo que entró o salió, en su moneda real
    "currency" VARCHAR(3) NOT NULL DEFAULT 'USD',  -- ISO snapshot, sin FK (igual que booking_items)
    -- Tasa tal como la dice el voucher (3.80 soles por dólar) y se DIVIDE: 380/3.80 = 100.
    -- Al revés que booking_items, que guarda multiplicador. Es a propósito: este número tiene que
    -- poder compararse a simple vista con el comprobante del banco. 1 si es la moneda de la reserva.
    "exchange_rate" DECIMAL(18,6) NOT NULL DEFAULT 1,
    "converted_amount" DECIMAL(12,2) NOT NULL, -- En la moneda de la reserva; es lo que mueve el saldo
    "payment_date" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "payment_method" VARCHAR(30) NOT NULL,     -- 'Card', 'Transfer', 'Cash'
    "reference" VARCHAR(255),                  -- Nro operación bancaria / Stripe ID
    -- Voucher del banco o del POS, como StoredFile en jsonb (igual que catalog.tour_images.file):
    -- url, nombre, content-type y tamaño. Se sube DESPUÉS de crear el movimiento, porque el
    -- archivo vive bajo payments/{id}/receipt. Obligatorio para aprobar Card y Transfer.
    "receipt" JSONB,
    "status" VARCHAR(30) NOT NULL DEFAULT 'Verifying', -- 'Verifying', 'Approved', 'Rejected'
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "payments_payment_holder_fkey"
        FOREIGN KEY ("payment_holder_id") REFERENCES billing."payment_holders"("id") ON DELETE CASCADE,
    -- Restrict y no Cascade: borrar un abono que ya tiene devolución dejaría el movimiento en
    -- contra sin explicación. El original se archiva, no se borra.
    CONSTRAINT "payments_reverses_payment_fkey"
        FOREIGN KEY ("reverses_payment_id") REFERENCES billing."payments"("id") ON DELETE RESTRICT,
    CONSTRAINT "payments_amount_check" CHECK ("amount" > 0),
    CONSTRAINT "payments_exchange_rate_check" CHECK ("exchange_rate" > 0),
    CONSTRAINT "payments_reverses_self_check"
        CHECK ("reverses_payment_id" IS NULL OR "reverses_payment_id" <> "id"),
    CONSTRAINT "payments_method_check"
        CHECK ("payment_method" IN ('Card', 'Transfer', 'Cash')),
    CONSTRAINT "payments_status_check"
        CHECK ("status" IN ('Verifying', 'Approved', 'Rejected'))
);


-- ############################################################
-- ##  MÓDULO 6: passengers
-- ##  Propósito: Ficha nominativa de viajeros y auditoría de documentos.
-- ##  Depende de: sales (cuelga de la línea vendida que el pasajero consume).
-- ############################################################

-- Pasajero que viajará físicamente en el tour.
--
-- Cuelga de `booking_items` y no del titular de pago: quién viaja y quién paga son cosas
-- distintas, y atarlas obligaba a mover pasajeros cada vez que cambiaba el responsable del
-- cobro. Además el vínculo con la línea dice qué asiento consume cada uno — si la reserva
-- vendió 1 adulto y 2 estudiantes, se sabe cuál de los tres usa el boleto de estudiante.
-- El tipo de pasajero no se guarda acá: sale de `booking_items.variant_label`, que ya
-- congeló la combinación tal como se vendió ('PRIVATE · ADULT').
CREATE TABLE passengers."passengers" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "booking_item_id" UUID NOT NULL,
    "full_name" VARCHAR(255) NOT NULL,

    -- Datos obligatorios para emisión de boletos (trenes, tickets de ingreso). Opcionales en
    -- la base a propósito: el asesor anota el nombre cuando el titular se lo dicta y completa
    -- los pasaportes días después, así que la reserva no puede quedar trabada esperándolos.
    -- "Pendiente de datos" se deriva de estas columnas; no se guarda como estado.
    "nationality" VARCHAR(50),
    "document_type" VARCHAR(20),
    "document_number" VARCHAR(50),
    "birth_date" DATE,

    -- Logística y salud: no cambian el precio, pero el guía de ruta los necesita.
    "pickup_location" VARCHAR(255),
    "dietary_restrictions" TEXT,
    "medical_notes" TEXT,
    "emergency_contact_name" VARCHAR(255),
    "emergency_contact_phone" VARCHAR(50),

    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT "passengers_booking_item_fkey"
        FOREIGN KEY ("booking_item_id") REFERENCES sales."booking_items"("id") ON DELETE CASCADE,

    CONSTRAINT "passengers_birth_date_check"
        CHECK ("birth_date" IS NULL OR "birth_date" <= CURRENT_DATE),

    -- Un número de documento sin tipo no sirve para emitir nada, y al revés tampoco.
    CONSTRAINT "passengers_document_pair_check"
        CHECK (
            ("document_type" IS NULL AND "document_number" IS NULL)
            OR ("document_type" IS NOT NULL AND "document_number" IS NOT NULL)
        )
);

-- Dos reglas más que la base no puede expresar y valida la aplicación:
--   1. Sólo se nomina sobre líneas de tour. Un extra (`tour_add_on_id`) no lleva pasajero:
--      quien almuerza ya viaja, y duplicarlo obliga a cargar a la misma persona dos veces.
--   2. No puede haber más pasajeros activos que `booking_items.quantity` de esa línea. Si
--      viaja uno más, primero se corrige la venta — el manifiesto y lo cobrado no pueden
--      contar cosas distintas.


-- Archivos y pasaportes del pasajero con control de fecha de vencimiento
CREATE TABLE passengers."passenger_documents" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "passenger_id" UUID NOT NULL,
    "document_type" VARCHAR(40) NOT NULL,      -- 'PASSPORT', 'DNI', 'STUDENT_CARD', 'INSURANCE'
    "document_number" VARCHAR(50),
    "expiration_date" DATE,                    -- Clave para alertar pasaportes vencidos antes del viaje
    "file_url" TEXT,
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "passenger_documents_passenger_fkey"
        FOREIGN KEY ("passenger_id") REFERENCES passengers."passengers"("id") ON DELETE CASCADE,
    CONSTRAINT "passenger_documents_type_check"
        CHECK ("document_type" IN ('PASSPORT', 'DNI', 'STUDENT_CARD', 'INSURANCE', 'MINOR_AUTHORIZATION', 'OTHER'))
);


-- ############################################################
-- ##  MÓDULO 7: operations
-- ##  Propósito: Salidas grupales, compras reales por servicio,
-- ##             incidencias y vistas analíticas.
-- ##  Depende de: catalog, suppliers, sales, passengers.
-- ############################################################

-- ELIMINADO en chore/remove-salidas (nov 2026, migración RemoveTourDepartures):
-- operations.tour_departures y operations.passenger_departures ya no existen.
-- Sin salidas ni manifiesto en API ni admin.


-- EL CORAZÓN OPERATIVO (ELIMINADO nov 2026, migración RemoveBookingServices):
-- operations."booking_services" ya no existe. Representaba la compra y ejecución real de cada
-- servicio individual para una venta (costo estimado vs. real, localizadores, 10 estados).
-- Se dropearon sus FKs propias (booking, itinerary, service, supplier, passenger + índice
-- huérfano DepartureId), la tabla y los permisos BookingService:* de auth.role_permissions.
-- Ninguna otra tabla la referenciaba.


-- Registro de imprevistos, quejas o problemas en ruta y su costo financiero
CREATE TABLE operations."incidents" (
    "id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "booking_id" UUID NOT NULL,
    "departure_id" UUID, -- Histórico sin FK (salidas eliminadas)
    "passenger_id" UUID,
    "incident_type" VARCHAR(50) NOT NULL,      -- 'TRANSPORT_DELAY', 'NO_SHOW', 'HOTEL_COMPLAINT', 'WEATHER'
    "description" TEXT NOT NULL,
    "incident_date" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "status" VARCHAR(30) NOT NULL DEFAULT 'OPEN', -- 'OPEN', 'IN_PROGRESS', 'RESOLVED', 'CLOSED'
    "action_taken" TEXT,
    "incident_cost" DECIMAL(12,2),             -- Sobrecosto que asumió la agencia para resolverlo
    "currency" VARCHAR(3) DEFAULT 'PEN',
    "responsible_person" VARCHAR(255),
    "created_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "incidents_booking_fkey"
        FOREIGN KEY ("booking_id") REFERENCES sales."bookings"("id") ON DELETE CASCADE,
    -- FK a tour_departures eliminada en chore/remove-salidas (columna histórica sin FK)
    CONSTRAINT "incidents_passenger_fkey"
        FOREIGN KEY ("passenger_id") REFERENCES passengers."passengers"("id") ON DELETE SET NULL,
    CONSTRAINT "incidents_status_check"
        CHECK ("status" IN ('OPEN', 'IN_PROGRESS', 'RESOLVED', 'CLOSED')),
    CONSTRAINT "incidents_cost_check"
        CHECK ("incident_cost" IS NULL OR "incident_cost" >= 0)
);


-- ############################################################
-- ##  ÍNDICES DE RENDIMIENTO (POR ESQUEMA)
-- ############################################################

-- ── catalog ─────────────────────────────────────────────────
CREATE INDEX "tour_images_tour_id_idx"         ON catalog."tour_images"("tour_id");
CREATE INDEX "tour_services_service_id_idx"   ON catalog."tour_services"("service_id");
CREATE INDEX "tour_recommendations_rec_id_idx" ON catalog."tour_recommendations"("recommendation_id");
CREATE INDEX "itineraries_tour_id_idx"         ON catalog."itineraries"("tour_id");

-- ── pricing ─────────────────────────────────────────────────
CREATE INDEX "exchange_rates_date_idx"         ON pricing."exchange_rates"("rate_date");
CREATE INDEX "tour_tariffs_currency_id_idx"    ON pricing."tour_tariffs"("currency_id");
CREATE INDEX "tour_attribute_lines_attr_idx"   ON pricing."tour_attribute_lines"("variant_attribute_id");
CREATE INDEX "tour_attribute_values_value_idx" ON pricing."tour_attribute_values"("variant_attribute_value_id");
CREATE INDEX "tour_variant_values_value_idx"   ON pricing."tour_variant_values"("tour_attribute_value_id");
CREATE INDEX "tour_add_ons_tour_id_idx"        ON pricing."tour_add_ons"("tour_id");
CREATE INDEX "tour_add_ons_currency_id_idx"    ON pricing."tour_add_ons"("currency_id");

-- ── suppliers ───────────────────────────────────────────────
CREATE INDEX "suppliers_category_id_idx"       ON suppliers."suppliers"("category_id");
CREATE INDEX "supplier_services_service_id_idx" ON suppliers."supplier_services"("service_id");
CREATE INDEX "supplier_services_currency_id_idx" ON suppliers."supplier_services"("currency_id");
CREATE INDEX "itinerary_costs_itinerary_id_idx" ON suppliers."itinerary_costs"("itinerary_id");
CREATE INDEX "itinerary_costs_currency_id_idx" ON suppliers."itinerary_costs"("currency_id");
CREATE INDEX "itinerary_costs_service_id_idx"  ON suppliers."itinerary_costs"("service_id");
CREATE INDEX "itinerary_costs_supplier_id_idx" ON suppliers."itinerary_costs"("supplier_id");

-- ── sales ───────────────────────────────────────────────────
CREATE INDEX "booking_items_tour_id_idx"       ON sales."booking_items"("tour_id");
CREATE INDEX "booking_items_booking_sort_idx"  ON sales."booking_items"("booking_id", "sort_order");
CREATE INDEX "bookings_customer_id_idx"        ON sales."bookings"("customer_id");
CREATE INDEX "bookings_seller_id_idx"          ON sales."bookings"("seller_id");
CREATE INDEX "bookings_language_id_idx"        ON sales."bookings"("language_id");
CREATE INDEX "bookings_travel_date_idx"        ON sales."bookings"("travel_date");
CREATE INDEX "bookings_status_idx"             ON sales."bookings"("status");
CREATE INDEX "booking_items_booking_id_idx"    ON sales."booking_items"("booking_id");
CREATE INDEX "customers_language_id_idx"       ON sales."customers"("language_id");
CREATE INDEX "sellers_account_id_idx"          ON sales."sellers"("account_id");

-- ── billing ─────────────────────────────────────────────────
CREATE INDEX "payment_holders_booking_id_idx"   ON billing."payment_holders"("booking_id");
CREATE INDEX "payments_payment_holder_id_idx"   ON billing."payments"("payment_holder_id");
CREATE INDEX "payments_payment_date_idx"        ON billing."payments"("payment_date");
CREATE INDEX "payments_reverses_payment_id_idx" ON billing."payments"("reverses_payment_id");

-- ── passengers ──────────────────────────────────────────────
-- El roster de la reserva se arma recorriendo las líneas: es la consulta caliente del módulo.
CREATE INDEX "passengers_booking_item_id_idx" ON passengers."passengers"("booking_item_id");
CREATE INDEX "passenger_documents_passenger_id_idx" ON passengers."passenger_documents"("passenger_id");
CREATE INDEX "passenger_documents_expiration_idx" ON passengers."passenger_documents"("expiration_date");

-- ── operations ──────────────────────────────────────────────
-- Índices de tour_departures/passenger_departures eliminados en chore/remove-salidas.
-- Índices de booking_services eliminados nov 2026 (migración RemoveBookingServices).

CREATE INDEX "incidents_booking_id_idx"        ON operations."incidents"("booking_id");
CREATE INDEX "incidents_departure_id_idx"      ON operations."incidents"("departure_id");
CREATE INDEX "incidents_status_idx"            ON operations."incidents"("status");


-- ############################################################
-- ##  VISTAS DE NEGOCIO (En esquema operations)
-- ############################################################

-- 1. LA BIBLIA OPERATIVA (ELIMINADA nov 2026, migración RemoveBookingServices):
-- operations."vw_operational_schedule" ya no existe. Dependía de operations.booking_services
-- (y de tour_departures, ya eliminado antes): respondía "¿qué servicios tengo que comprar/
-- operar mañana, para quién y en qué estado?". Sin la Central no hay fuente de tareas.


-- 2. RENTABILIDAD POR RESERVA:
-- Responde: "¿Cuánto vendí, cuánto cobré y cuál es mi saldo pendiente?"
-- (nov 2026, migración RemoveBookingServices: la parte de costo real — SUM de actual_cost/
-- estimated_cost sobre operations.booking_services — se eliminó con la Central. "total_cost"
-- y "gross_margin" quedan en 0 hasta que exista una nueva fuente de costos operativos.)
CREATE VIEW operations."vw_booking_profitability" AS
SELECT
    b."id"            AS "booking_id",
    b."code"          AS "booking_code",
    c."full_name"     AS "customer_name",
    b."name"          AS "package_name",
    b."travel_date",
    b."status",
    b."main_currency",
    b."total_amount"  AS "total_sold",
    0                                   AS "total_cost",
    b."total_amount"                    AS "gross_margin",
    COALESCE(payments."total_paid", 0)                AS "total_paid",
    b."total_amount" - COALESCE(payments."total_paid", 0) AS "pending_balance"
FROM sales."bookings" b
    JOIN sales."customers" c ON c."id" = b."customer_id"
    LEFT JOIN (
        -- Neto cobrado en la moneda de la reserva. Se suma "converted_amount" y NUNCA "amount":
        -- un abono en soles y otro en dólares no se pueden sumar entre sí. Las devoluciones
        -- (reverses_payment_id no nulo) restan.
        SELECT
            ph."booking_id",
            SUM(
                CASE WHEN p."reverses_payment_id" IS NULL
                     THEN p."converted_amount"
                     ELSE -p."converted_amount"
                END
            ) AS "total_paid"
        FROM billing."payments" p
            JOIN billing."payment_holders" ph ON ph."id" = p."payment_holder_id"
        WHERE p."status" = 'Approved'
          AND p."is_active" = TRUE
        GROUP BY ph."booking_id"
    ) payments ON payments."booking_id" = b."id"
WHERE b."is_active" = TRUE;

-- ============================================================
-- DATOS SEMILLA BASE (Idiomas y Monedas ISO)
-- ============================================================

-- Idiomas ISO 639-1 / BCP 47
INSERT INTO catalog."languages" ("code", "name", "is_default")
VALUES 
    ('es', 'Español', TRUE),
    ('en', 'English', FALSE),
    ('pt-BR', 'Português (Brasil)', FALSE),
    ('fr', 'Français', FALSE),
    ('de', 'Deutsch', FALSE)
ON CONFLICT ("code") DO NOTHING;

-- Monedas ISO 4217 (Catálogo maestro para UI/Frontend)
INSERT INTO catalog."currencies" ("id", "code", "name", "symbol")
VALUES
    ('11111111-1111-1111-1111-111111111001', 'USD', 'US Dollar', '$'),
    ('11111111-1111-1111-1111-111111111002', 'PEN', 'Peruvian Sol', 'S/'),
    ('11111111-1111-1111-1111-111111111003', 'EUR', 'Euro', '€'),
    ('11111111-1111-1111-1111-111111111004', 'BRL', 'Brazilian Real', 'R$'),
    ('11111111-1111-1111-1111-111111111005', 'GBP', 'British Pound', '£')
ON CONFLICT ("id") DO NOTHING;
