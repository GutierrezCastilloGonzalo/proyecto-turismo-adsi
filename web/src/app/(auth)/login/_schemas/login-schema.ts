import { z } from "zod";

export const loginSchema = z.object({
  email: z
    .string()
    .min(1, "El correo es requerido")
    .email("Correo electrónico inválido"),
  password: z.string().min(1, "La contraseña es requerida"),
  remember: z.boolean().default(false),
});

/** Tipo de salida (transformado por Zod — usado para el submit). */
export type LoginFormValues = z.output<typeof loginSchema>;
/** Tipo de entrada (usado por react-hook-form + zodResolver). */
export type LoginFormInput = z.input<typeof loginSchema>;
