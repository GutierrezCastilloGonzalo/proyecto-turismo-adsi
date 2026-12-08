import { type ClassValue, clsx } from "clsx";
import { twMerge } from "tailwind-merge";

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

/**
 * Iniciales a partir de un nombre completo.
 * - `"firstLast"` (default): primera letra del nombre + apellido paterno
 *   (con 3+ partes toma el penúltimo token como paterno).
 * - `"all"`: una letra por palabra.
 */
export function getInitials(
  str: string,
  opts?: { mode?: "all" | "firstLast" },
): string {
  if (typeof str !== "string" || !str.trim()) return "?";

  const parts = str.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return "?";

  if (opts?.mode === "all") {
    return (
      parts
        .map((w) => w[0])
        .join("")
        .toUpperCase() || "?"
    );
  }

  const first = parts[0]?.[0] ?? "";
  const surnameIndex = parts.length >= 3 ? parts.length - 2 : parts.length - 1;
  const surname = parts.length > 1 ? (parts[surnameIndex]?.[0] ?? "") : "";
  return (first + surname).toUpperCase() || "?";
}

/**
 * Nombre visible para UI a partir de perfil / email.
 */
export function getDisplayName(input: {
  displayName?: string | null;
  email?: string | null;
  fallback?: string;
}): string {
  const fromProfile = input.displayName?.trim();
  if (fromProfile) return fromProfile;

  const fromEmail = input.email?.split("@")[0]?.trim();
  if (fromEmail) return fromEmail;

  return input.fallback ?? "Usuario";
}

/**
 * Paleta determinística de colores para avatares. Mantén el orden:
 * `getAvatarColor` indexa por hash y un reorden cambia colores ya asignados.
 */
const AVATAR_PALETTE_ENTRIES = [
  {
    gradient:
      "bg-gradient-to-r from-orange-500 to-orange-600 dark:from-orange-500/50 dark:to-orange-600/50",
    icon: "bg-orange-500/20 text-orange-500",
  },
  {
    gradient:
      "bg-gradient-to-r from-blue-500 to-blue-600 dark:from-blue-500/50 dark:to-blue-600/50",
    icon: "bg-blue-500/20 text-blue-500",
  },
  {
    gradient:
      "bg-gradient-to-r from-emerald-500 to-emerald-600 dark:from-emerald-500/50 dark:to-emerald-600/50",
    icon: "bg-emerald-500/20 text-emerald-500",
  },
  {
    gradient:
      "bg-gradient-to-r from-violet-500 to-violet-600 dark:from-violet-500/50 dark:to-violet-600/50",
    icon: "bg-violet-500/20 text-violet-500",
  },
  {
    gradient:
      "bg-gradient-to-r from-rose-500 to-rose-600 dark:from-rose-500/50 dark:to-rose-600/50",
    icon: "bg-rose-500/20 text-rose-500",
  },
  {
    gradient:
      "bg-gradient-to-r from-amber-500 to-amber-600 dark:from-amber-500/50 dark:to-amber-600/50",
    icon: "bg-amber-500/20 text-amber-500",
  },
  {
    gradient:
      "bg-gradient-to-r from-cyan-500 to-cyan-600 dark:from-cyan-500/50 dark:to-cyan-600/50",
    icon: "bg-cyan-500/20 text-cyan-500",
  },
  {
    gradient:
      "bg-gradient-to-r from-pink-500 to-pink-600 dark:from-pink-500/50 dark:to-pink-600/50",
    icon: "bg-pink-500/20 text-pink-500",
  },
] as const;

export type AvatarPaletteGradient =
  (typeof AVATAR_PALETTE_ENTRIES)[number]["gradient"];
export type AvatarPaletteClassName =
  (typeof AVATAR_PALETTE_ENTRIES)[number]["icon"];

function getAvatarPaletteIndex(seed: string): number {
  let hash = 0;
  for (let i = 0; i < seed.length; i++) {
    hash = (hash * 31 + seed.charCodeAt(i)) & 0xffffffff;
  }
  return Math.abs(hash) % AVATAR_PALETTE_ENTRIES.length;
}

/** Color degradado estable según `seed` (nombre o id). */
export function getAvatarColor(seed: string): AvatarPaletteGradient {
  return AVATAR_PALETTE_ENTRIES[getAvatarPaletteIndex(seed)].gradient;
}

/** Fondo/texto plano estable según `seed`. */
export function getAvatarColorClassName(seed: string): AvatarPaletteClassName {
  return AVATAR_PALETTE_ENTRIES[getAvatarPaletteIndex(seed)].icon;
}
