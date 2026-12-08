import type { components } from "@/lib/api-types";

export type { RoleDto } from "../roles/_types/role";

export type PanelUserListItemDto =
  components["schemas"]["PanelUserListItemDto"];
export type AccountResponse = components["schemas"]["AccountResponse"];
export type CreatePanelUserRequest =
  components["schemas"]["CreatePanelUserRequest"];
export type ChangeAccountEmailRequest =
  components["schemas"]["ChangeAccountEmailRequest"];
export type SetAccountPasswordRequest =
  components["schemas"]["SetAccountPasswordRequest"];
export type SetUserRolesRequest = components["schemas"]["SetUserRolesRequest"];
export type AccountRolesResponse =
  components["schemas"]["AccountRolesResponse"];

export type PanelUser = PanelUserListItemDto;
