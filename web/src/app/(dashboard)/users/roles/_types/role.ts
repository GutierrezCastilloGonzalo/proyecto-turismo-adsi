import type { components } from "@/lib/api-types";

export type RoleDto = components["schemas"]["RoleDto"];
export type RolePermissionDto = components["schemas"]["RolePermissionDto"];
export type CreateRoleRequest = components["schemas"]["CreateRoleRequest"];
export type CreateRoleResponse = components["schemas"]["CreateRoleResponse"];
export type UpdateRoleRequest = components["schemas"]["UpdateRoleRequest"];
export type ResourceDefinitionDto =
  components["schemas"]["ResourceDefinitionDto"];
export type ActionDefinitionDto = components["schemas"]["ActionDefinitionDto"];
export type PermissionModuleDescriptorDto =
  components["schemas"]["PermissionModuleDescriptorDto"];

export type RolePermissionInput = {
  resource: string;
  action: string;
};
