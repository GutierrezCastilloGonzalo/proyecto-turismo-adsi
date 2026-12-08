import { z } from "zod";

export const closeAccountSchema = z.object({
  password: z.string().min(1, "La contraseña es obligatoria"),
});

export type CloseAccountFormValues = z.infer<typeof closeAccountSchema>;
