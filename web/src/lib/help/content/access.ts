import { defineGuides, defineTabsHelp } from "../define";

export const ACCESS_TABS_HELP = defineTabsHelp({
  users: {
    summary:
      "Cuentas de acceso del personal de la agencia (administradores, vendedores, finanzas, operaciones).",
    steps: [
      "Crea cuentas de usuario, asigna su rol correspondiente y gestiona su estado (Activo / Bloqueado).",
    ],
  },
  roles: {
    summary:
      "Perfiles de seguridad (RBAC) que definen exactamente qué módulos y acciones puede ver o ejecutar cada usuario.",
    steps: [
      "Crea roles por puesto de trabajo (ej. Ventas, Operaciones, Contabilidad) y marca los permisos granulares por recurso.",
    ],
  },
});

export const accessGuides = defineGuides({
  "users.list": {
    module: "Accesos · Usuarios",
    title: "Gestión de Usuarios del Sistema",
    summary:
      "Administración de cuentas del personal de la agencia y asignación de roles de seguridad.",
    steps: [
      "Alterna entre 'Usuarios' y 'Roles y permisos' usando las pestañas superiores.",
      "Crea un nuevo usuario, asígnale uno o más roles y administra el estado de su cuenta.",
    ],
  },
  "users.form": {
    module: "Accesos · Usuarios",
    title: "Ficha de Usuario",
    summary:
      "Configuración de credenciales, datos de cuenta y roles asignados a un colaborador.",
    steps: [
      "Completa el nombre, correo de acceso, contraseña inicial (en creación) y selecciona los roles que determinan sus permisos.",
    ],
  },
  "roles.list": {
    module: "Accesos · Roles y Permisos",
    title: "Roles y Matriz de Permisos (RBAC)",
    summary:
      "Definición de perfiles de acceso que controlan qué pantallas y botones puede usar cada miembro del equipo.",
    steps: [
      "Revisa los roles existentes o crea uno nuevo adaptado a un perfil de puesto (ej. Ventas, Operaciones, Finanzas).",
      "Entra a cualquier rol para activar o desactivar permisos módulo por módulo (Ver, Crear, Editar, Archivar, Eliminar).",
    ],
  },
  "roles.form": {
    module: "Accesos · Roles y Permisos",
    title: "Configuración de Rol y Permisos",
    summary:
      "Asignación granular de permisos por módulo y acción para el rol seleccionado.",
    steps: [
      "Define el nombre y descripción del rol.",
      "Marca o desmarca las acciones permitidas en cada módulo y guarda los cambios.",
    ],
  },
});
