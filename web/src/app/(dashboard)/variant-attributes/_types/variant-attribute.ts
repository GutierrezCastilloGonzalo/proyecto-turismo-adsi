import type { components } from "@/lib/api-types";

export type VariantAttributeResponse =
  components["schemas"]["VariantAttributeResponse"];
export type VariantAttributeValueResponse =
  components["schemas"]["VariantAttributeValueResponse"];

export function variantAttributeDisplayName(
  attribute: Pick<VariantAttributeResponse, "name" | "code">,
) {
  return attribute.name ?? attribute.code;
}
