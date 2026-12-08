import { defineGuides, defineTabsHelp } from "../define";

export const ACCOUNT_TABS_HELP = defineTabsHelp({
  profile: {
    summary:
      "Datos personales de tu cuenta de usuario, nombre visible y fotografía de perfil.",
    steps: [
      "Actualiza tu información personal y guarda los cambios para que se reflejen en tus reservas y correos.",
    ],
  },
  preferences: {
    summary:
      "Personalización de tu experiencia de uso, idioma de interfaz y preferencias del lanzador de aplicaciones.",
    steps: [
      "Ajusta tus preferencias visuales y operativas; se sincronizan automáticamente con tu sesión.",
    ],
  },
  "mail-server": {
    summary:
      "Conexión de tu buzón de correo corporativo (IMAP/SMTP) para enviar y recibir emails desde el módulo Correspondencia.",
    steps: [
      "Ingresa las credenciales y puertos de tu proveedor de correo y verifica el estado de sincronización.",
    ],
  },
  security: {
    summary: "Actualización de contraseña y protección de acceso de tu cuenta.",
    steps: [
      "Ingresa tu contraseña actual y define una nueva contraseña segura cumpliendo los requisitos mínimos.",
    ],
  },
  sessions: {
    summary:
      "Control de dispositivos y navegadores donde tu cuenta tiene una sesión abierta actualmente.",
    steps: [
      "Revisa la dirección IP, navegador y última actividad de cada sesión y cierra remotamente cualquier dispositivo que no reconozcas.",
    ],
  },
});

export const accountGuides = defineGuides({
  "account.profile": {
    module: "Mi Cuenta",
    title: "Perfil Personal",
    summary:
      "Gestión de tus datos personales, nombre visible y avatar en la plataforma.",
    steps: [
      "Actualiza tu información personal o foto de perfil y presiona Guardar.",
      "Usa las pestañas superiores para navegar a Preferencias, Servidor de correos, Seguridad o Sesiones.",
    ],
  },
  "account.preferences": {
    module: "Mi Cuenta",
    title: "Preferencias de Cuenta",
    summary:
      "Configuración personalizada de visualización, tema y orden de aplicaciones.",
    steps: [
      "Ajusta tus preferencias personales; se aplican de inmediato a tu cuenta en cualquier dispositivo.",
    ],
  },
  "account.mail-server": {
    module: "Mi Cuenta",
    title: "Configuración de Servidor de Correos",
    summary:
      "Vinculación de tu cuenta de correo electrónico (IMAP / SMTP) para habilitar el módulo de Correspondencia.",
    steps: [
      "Ingresa el servidor entrante (IMAP), servidor saliente (SMTP), puertos y credenciales de tu buzón.",
      "Guarda y prueba la conexión para empezar a sincronizar tus correos con clientes.",
    ],
  },
  "account.security": {
    module: "Mi Cuenta",
    title: "Seguridad y Contraseña",
    summary:
      "Cambio de contraseña de acceso y medidas de seguridad de tu cuenta.",
    steps: [
      "Ingresa tu contraseña actual y tu nueva contraseña segura.",
      "Al actualizarla, tu sesión actual se mantendrá protegida.",
    ],
  },
  "account.sessions": {
    module: "Mi Cuenta",
    title: "Dispositivos y Sesiones Activas",
    summary:
      "Monitoreo de todos los navegadores y equipos donde has iniciado sesión.",
    steps: [
      "Verifica la lista de sesiones activas y revoca el acceso de cualquier dispositivo antiguo o desconocido.",
    ],
  },
});
