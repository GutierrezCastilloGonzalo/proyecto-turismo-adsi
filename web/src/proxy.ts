import type { NextRequest } from "next/server";
import { NextResponse } from "next/server";

import { AUTH_COOKIE_NAME } from "@/lib/constants";

const PUBLIC_AUTH_PATHS = [
  "/login",
  "/forgot-password",
  "/reset-password",
] as const;

/** Destino por defecto tras iniciar sesión. */
const DEFAULT_APP_PATH = "/";

function isPublicAuthPage(pathname: string): boolean {
  return PUBLIC_AUTH_PATHS.some((path) => pathname.startsWith(path));
}

function backendBaseUrl(): string | null {
  const envUrl = process.env.NEXT_PUBLIC_BACKEND_URL;
  if (!envUrl) return null;
  return envUrl.replace(/\/$/, "");
}

/** Valida la cookie de sesión contra /api/auth/me (fuente de verdad del backend). */
type SessionStatus = true | false | "unknown";

async function sessionIsValid(request: NextRequest): Promise<SessionStatus> {
  const base = backendBaseUrl();
  if (!base) return false;

  const cookieHeader = request.headers.get("cookie");
  if (!cookieHeader) return false;

  try {
    const me = await fetch(`${base}/api/auth/me`, {
      method: "GET",
      headers: { cookie: cookieHeader, accept: "application/json" },
      cache: "no-store",
      signal: AbortSignal.timeout(2500),
    });
    if (me.ok) return true;
    if (me.status === 401 || me.status === 403) return false;
    // Otro estado (5xx, etc.): no concluyente, no expulsar.
    return "unknown";
  } catch {
    // Timeout / error de red / fetch throw: backend caído, no expulsar.
    // El layout cliente maneja el reintento o spinner.
    return "unknown";
  }
}

export async function proxy(request: NextRequest) {
  const authCookie = request.cookies.get(AUTH_COOKIE_NAME);
  const { pathname } = request.nextUrl;

  if (pathname === "/") {
    if (!authCookie) {
      return NextResponse.redirect(new URL("/login", request.url));
    }
    const sessionStatus = await sessionIsValid(request);
    if (sessionStatus === "unknown") {
      return NextResponse.next();
    }
    if (sessionStatus === false) {
      const loginUrl = new URL("/login", request.url);
      const res = NextResponse.redirect(loginUrl);
      res.cookies.delete(AUTH_COOKIE_NAME);
      return res;
    }
    return NextResponse.next();
  }

  if (!authCookie && !isPublicAuthPage(pathname)) {
    const loginUrl = new URL("/login", request.url);
    loginUrl.searchParams.set("returnUrl", pathname);
    return NextResponse.redirect(loginUrl);
  }

  if (authCookie && !isPublicAuthPage(pathname)) {
    const sessionStatus = await sessionIsValid(request);
    if (sessionStatus === "unknown") {
      return NextResponse.next();
    }
    if (sessionStatus === false) {
      const loginUrl = new URL("/login", request.url);
      loginUrl.searchParams.set("returnUrl", pathname);
      const res = NextResponse.redirect(loginUrl);
      res.cookies.delete(AUTH_COOKIE_NAME);
      return res;
    }
  }

  if (authCookie && isPublicAuthPage(pathname)) {
    const sessionStatus = await sessionIsValid(request);
    if (sessionStatus === true) {
      return NextResponse.redirect(new URL(DEFAULT_APP_PATH, request.url));
    }
    if (sessionStatus === false) {
      const res = NextResponse.next();
      res.cookies.delete(AUTH_COOKIE_NAME);
      return res;
    }
    return NextResponse.next();
  }

  return NextResponse.next();
}

export const config = {
  matcher: [
    "/((?!api|_next/static|_next/image|favicon.ico|sitemap.xml|robots.txt|manifest.webmanifest|sw.js|icons/|images/|geo/).*)",
  ],
};
