/** Cuenta seed de sistema: no se desactiva ni se editan credenciales críticas. */
export function isSystemSeedUser(user: {
  isSystemSeed?: boolean | null;
}): boolean {
  return Boolean(user.isSystemSeed);
}
