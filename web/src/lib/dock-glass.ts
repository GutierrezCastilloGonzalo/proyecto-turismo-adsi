export const DEFAULT_DOCK_TRANSPARENCY = 20;

/** 0 = sólido, 20 = aspecto actual (fondo 90% + blur-2xl), 100 = cristal muy visible. */
export function dockGlassStyle(percent: number): {
  backgroundColor: string;
  backdropFilter: string;
  WebkitBackdropFilter: string;
} {
  const t = Math.min(100, Math.max(0, percent));
  let alpha: number;
  let blurPx: number;
  if (t <= DEFAULT_DOCK_TRANSPARENCY) {
    const k = t / DEFAULT_DOCK_TRANSPARENCY;
    alpha = 1 - 0.1 * k;
    blurPx = 40 * k;
  } else {
    const k =
      (t - DEFAULT_DOCK_TRANSPARENCY) / (100 - DEFAULT_DOCK_TRANSPARENCY);
    alpha = 0.9 - 0.78 * k;
    blurPx = 40 + 8 * k;
  }
  const mix = `${Math.round(alpha * 100)}%`;
  const blur = `blur(${blurPx.toFixed(1)}px) saturate(1.4)`;
  return {
    backgroundColor: `color-mix(in srgb, var(--background) ${mix}, transparent)`,
    backdropFilter: blur,
    WebkitBackdropFilter: blur,
  };
}
