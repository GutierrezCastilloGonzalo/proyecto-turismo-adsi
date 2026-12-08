.PHONY: build test test-unit run clean restore up down db-logs ef-add ef-update ef-drop ef-reset

# Bash para los guards interactivos (read -p en ef-reset).
SHELL := /bin/bash

build:
	dotnet build TourismHub.slnx

test:
	dotnet test TourismHub.slnx

test-unit:
	dotnet test tests/Catalog.UnitTests/Catalog.UnitTests.csproj

run:
	dotnet watch run --project src/TourismHub.Api

up:
	docker compose up -d

down:
	docker compose down

db-logs:
	docker compose logs -f db-tourism-hub

clean:
	dotnet clean TourismHub.slnx
	find . -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +

restore:
	dotnet tool restore
	dotnet restore TourismHub.slnx

ef-add:
	@test -n "$(NAME)" || (echo 'Uso: make ef-add NAME="MigrationName"' && exit 1)
	dotnet dotnet-ef migrations add $(NAME) \
		--project src/TourismHub.Infrastructure \
		--startup-project src/TourismHub.Api \
		--output-dir Persistence/Migrations

ef-update:
	dotnet dotnet-ef database update \
		--project src/TourismHub.Infrastructure \
		--startup-project src/TourismHub.Api

ef-drop:
	dotnet dotnet-ef database drop --force \
		--project src/TourismHub.Infrastructure \
		--startup-project src/TourismHub.Api

ef-reset:
	@read -p "¿borrar BD? [y/N] " ans; \
	if [ "$$ans" != "y" ] && [ "$$ans" != "Y" ]; then echo "Cancelado."; exit 1; fi
	@conn=$$(grep -rhoE '"DefaultConnection"[[:space:]]*:[[:space:]]*"[^"]*"' src/TourismHub.Api/appsettings*.json 2>/dev/null || true); \
	if echo "$$conn" | grep -Eiq 'prod|staging'; then echo "Bloqueado: DefaultConnection apunta a prod/staging."; exit 1; fi
	@$(MAKE) ef-drop ef-update
