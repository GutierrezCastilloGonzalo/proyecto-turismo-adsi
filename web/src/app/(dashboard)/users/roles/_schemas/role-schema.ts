import { z } from "zod";

export const rolePermissionSchema = z.object({
  resource: z.string().min(1),
  action: z.string().min(1),
});

export const roleSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "El nombre es obligatorio")
    .max(100, "El nombre no puede superar 100 caracteres"),
  description: z
    .string()
    .max(500, "La descripción no puede superar 500 caracteres"),
  permissions: z.array(rolePermissionSchema),
});

export type RoleFormValues = z.infer<typeof roleSchema>;

export function toRoleRequestBody(values: RoleFormValues) {
  const description = values.description?.trim() || null;
  return {
    name: values.name.trim(),
    description,
    permissions: values.permissions,
  };
}
