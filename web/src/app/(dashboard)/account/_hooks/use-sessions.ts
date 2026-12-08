"use client";

import { backend } from "@/lib/api";

export function useSessions() {
  return backend.useQuery("get", "/api/auth/sessions");
}
