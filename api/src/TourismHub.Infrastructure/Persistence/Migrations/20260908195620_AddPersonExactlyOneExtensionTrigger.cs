using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TourismHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonExactlyOneExtensionTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // TPT (Table-Per-Type) no evita a nivel de esquema que una fila de "people" quede sin
            // ninguna extensión (natural_persons / legal_entities) o con ambas a la vez — hoy eso
            // solo se garantiza en C# (Person es abstracta; NaturalPerson/LegalEntity son las únicas
            // subclases concretas). Un INSERT crudo o un bug podría romper ese invariante.
            //
            // Postgres no permite que un CHECK constraint consulte otra tabla, así que se usa un
            // trigger de restricción (CONSTRAINT TRIGGER) DEFERRABLE INITIALLY DEFERRED: se evalúa
            // recién al hacer COMMIT de la transacción, no de forma inmediata tras cada INSERT.
            // Esto es imprescindible porque el flujo real de creación (ver CommandHandler<>/IUnitOfWork
            // en Setup.Application.Commands.CommandHandler y, p. ej., CreateSupplierCommandHandler en
            // Suppliers.Application) inserta la fila "people" y la fila hija (natural_persons o
            // legal_entities) como dos statements separados dentro de la MISMA transacción, vía un
            // único SaveChanges: un trigger inmediato (no diferido) dispararía una falsa violación
            // entre el INSERT de "people" y el INSERT de la fila hija.
            migrationBuilder.Sql(
                """
                CREATE OR REPLACE FUNCTION people.check_person_has_exactly_one_extension()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $$
                DECLARE
                    v_person_id uuid;
                    v_extension_count int;
                BEGIN
                    v_person_id := COALESCE(NEW."Id", OLD."Id");

                    IF v_person_id IS NULL THEN
                        RETURN NULL;
                    END IF;

                    -- Si la fila padre ya no existe (p. ej. se eliminó por completo dentro de la
                    -- misma transacción, con cascada hacia las tablas hijas), no hay nada que validar.
                    IF NOT EXISTS (
                        SELECT 1 FROM people.people WHERE "Id" = v_person_id
                    ) THEN
                        RETURN NULL;
                    END IF;

                    SELECT
                        (SELECT count(*) FROM people.natural_persons WHERE "Id" = v_person_id)
                      + (SELECT count(*) FROM people.legal_entities WHERE "Id" = v_person_id)
                    INTO v_extension_count;

                    IF v_extension_count <> 1 THEN
                        RAISE EXCEPTION
                            'people.people (Id=%) debe tener exactamente una extensión en natural_persons o legal_entities (encontradas: %).',
                            v_person_id, v_extension_count
                            USING ERRCODE = '23514';
                    END IF;

                    RETURN NULL;
                END;
                $$;

                CREATE CONSTRAINT TRIGGER trg_people_check_extension
                    AFTER INSERT ON people.people
                    DEFERRABLE INITIALLY DEFERRED
                    FOR EACH ROW
                    EXECUTE FUNCTION people.check_person_has_exactly_one_extension();

                CREATE CONSTRAINT TRIGGER trg_natural_persons_check_extension
                    AFTER INSERT OR DELETE ON people.natural_persons
                    DEFERRABLE INITIALLY DEFERRED
                    FOR EACH ROW
                    EXECUTE FUNCTION people.check_person_has_exactly_one_extension();

                CREATE CONSTRAINT TRIGGER trg_legal_entities_check_extension
                    AFTER INSERT OR DELETE ON people.legal_entities
                    DEFERRABLE INITIALLY DEFERRED
                    FOR EACH ROW
                    EXECUTE FUNCTION people.check_person_has_exactly_one_extension();
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TRIGGER IF EXISTS trg_legal_entities_check_extension ON people.legal_entities;
                DROP TRIGGER IF EXISTS trg_natural_persons_check_extension ON people.natural_persons;
                DROP TRIGGER IF EXISTS trg_people_check_extension ON people.people;
                DROP FUNCTION IF EXISTS people.check_person_has_exactly_one_extension();
                """
            );
        }
    }
}
