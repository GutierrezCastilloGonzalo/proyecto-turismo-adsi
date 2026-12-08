import { defineGuides } from "../define";

export const customersGuides = defineGuides({
  "customers.list": {
    module: "Clientes",
    title: "Directorio de Clientes",
    summary:
      "Base de datos de clientes titulares (personas naturales o agencias/empresas) que contratan reservas.",
    steps: [
      "Busca clientes por nombre, apellido, correo electrónico, teléfono o documento.",
      "Haz clic en 'Nuevo cliente' para dar de alta un comprador antes o durante una cotización.",
      "Abre la ficha de cualquier cliente para consultar su información completa o editar sus datos de contacto.",
    ],
    rules: [
      "El cliente registrado aquí es el titular comercial de la reserva; al confirmar la venta, puedes copiar sus datos con 1 clic como pasajero líder.",
    ],
  },
  "customers.form": {
    module: "Clientes",
    title: "Ficha de Cliente",
    summary:
      "Registro y actualización de datos personales, documento de identidad, nacionalidad y contacto del cliente.",
    steps: [
      "Completa nombres, correo electrónico, teléfono con código de país, tipo/número de documento y nacionalidad.",
      "Guarda los cambios para mantener actualizados los datos en futuras cotizaciones y comunicaciones por correo.",
    ],
  },
  "sellers.list": {
    module: "Vendedores",
    title: "Equipo de Vendedores y Asesores",
    summary:
      "Padrón de ejecutivos comerciales responsables de gestionar cotizaciones y cerrar reservas.",
    steps: [
      "Filtra o busca asesores comerciales por nombre, código o estado.",
      "Registra nuevos vendedores para asignarlos como responsables en las reservas y medir sus resultados en el Dashboard.",
    ],
  },
  "sellers.form": {
    module: "Vendedores",
    title: "Ficha de Vendedor",
    summary:
      "Datos de identificación, contacto y estado operativo del ejecutivo de ventas.",
    steps: [
      "Completa los datos del vendedor y asegúrate de mantenerlo activo para que aparezca en el selector de nuevas reservas.",
    ],
  },
});
