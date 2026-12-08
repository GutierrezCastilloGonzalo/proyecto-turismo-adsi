import { z } from "zod";

const passwordFields = {
  password: z.string(),
  confirmPassword: z.string(),
};

function applyPasswordRules(
  values: { password: string; confirmPassword: string },
  ctx: z.RefinementCtx,
) {
  const password = values.password.trim();
  const confirm = values.confirmPassword.trim();
  if (!password && !confirm) return;

  if (password.length < 8) {
    ctx.addIssue({
      code: "custom",
      message: "La contraseña debe tener al menos 8 caracteres",
      path: ["password"],
    });
  }
  if (password.length > 128) {
    ctx.addIssue({
      code: "custom",
      message: "Máximo 128 caracteres",
      path: ["password"],
    });
  }
  if (password !== confirm) {
    ctx.addIssue({
      code: "custom",
      message: "Las contraseñas no coinciden",
      path: ["confirmPassword"],
    });
  }
}

const emailField = z
  .string()
  .trim()
  .min(1, "El correo es obligatorio")
  .email("Correo electrónico inválido")
  .max(256, "Máximo 256 caracteres");

export function createEditUserSchema(requireRoles: boolean) {
  return z
    .object({
      email: emailField,
      roleIds: requireRoles
        ? z
            .array(z.string().uuid("Rol inválido"))
            .min(1, "Selecciona al menos un rol")
        : z.array(z.string().uuid("Rol inválido")),
      ...passwordFields,
    })
    .superRefine(applyPasswordRules);
}

export type EditUserFormValues = z.infer<
  ReturnType<typeof createEditUserSchema>
>;
