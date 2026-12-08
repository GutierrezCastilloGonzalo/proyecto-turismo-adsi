import { z } from "zod";

export const mailServerSchema = z.object({
  emailAddress: z
    .string()
    .min(1, "El correo es obligatorio")
    .email("Correo inválido"),
  appPassword: z
    .string()
    .min(1, "La contraseña de aplicación es obligatoria")
    .min(8, "La contraseña de aplicación debe tener al menos 8 caracteres"),
});

export type MailServerFormValues = z.infer<typeof mailServerSchema>;
