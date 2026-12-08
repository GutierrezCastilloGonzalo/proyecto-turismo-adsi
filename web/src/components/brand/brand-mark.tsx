import { cn } from "@/lib/utils";

type BrandMarkProps = {
  className?: string;
  title?: string;
};

/**
 * Emblema oficial de Tourism Hub: rosa de los vientos / brújula geométrica
 * alineada con el icono del Header y los íconos PWA.
 */
export function BrandMark({
  className,
  title = "Tourism Hub",
}: BrandMarkProps) {
  return (
    <svg
      viewBox="0 0 48 48"
      fill="none"
      role="img"
      aria-label={title}
      className={cn("shrink-0 text-current", className)}
    >
      <title>{title}</title>
      {/* Aro exterior de la brújula */}
      <circle cx="24" cy="24" r="19" stroke="currentColor" strokeWidth="2.5" />
      {/* Marcas cardinales sutiles */}
      <path
        d="M24 5v3.5M24 39.5V43M5 24h3.5M39.5 24H43"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinecap="round"
      />
      {/* Aguja Noreste (sólida) */}
      <path d="M33.2 14.8L27.4 27.4L20.6 20.6L33.2 14.8Z" fill="currentColor" />
      {/* Aguja Suroeste (contorno) */}
      <path
        d="M14.8 33.2L20.6 20.6L27.4 27.4L14.8 33.2Z"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinejoin="round"
      />
      {/* Pivote central */}
      <circle cx="24" cy="24" r="1.8" fill="currentColor" />
    </svg>
  );
}
