/**
 * Validates a returnUrl to prevent open redirect attacks.
 * Only allows relative paths within the same origin.
 */
export function getSafeReturnUrl(returnUrl: string | null | undefined): string {
  if (!returnUrl) return "/";

  // Must be a relative path starting with /
  if (!returnUrl.startsWith("/") || returnUrl.startsWith("//")) {
    return "/";
  }

  // Disallow redirect to auth pages
  const authPaths = ["/login", "/forgot-password", "/reset-password"];
  if (authPaths.some((p) => returnUrl.startsWith(p))) {
    return "/";
  }

  return returnUrl;
}
