import type { Metadata, Viewport } from "next";
import { Cormorant_Garamond, Geist, Geist_Mono } from "next/font/google";

import { AppProviders } from "@/components/providers/app-providers";
import { SkipToContent } from "@/components/skip-to-content";

import "./globals.css";

const geistSans = Geist({
  variable: "--font-sans",
  subsets: ["latin"],
});

const geistMono = Geist_Mono({
  variable: "--font-geist-mono",
  subsets: ["latin"],
});

const brandSerif = Cormorant_Garamond({
  variable: "--font-brand",
  subsets: ["latin"],
  weight: ["500", "600", "700"],
});

export const viewport: Viewport = {
  themeColor: [
    { media: "(prefers-color-scheme: light)", color: "#3f5d4a" },
    { media: "(prefers-color-scheme: dark)", color: "#1a1817" },
  ],
  viewportFit: "cover",
};

export const metadata: Metadata = {
  applicationName: "Tourism Hub",
  title: {
    default: "Tourism Hub",
    template: "%s · Tourism Hub",
  },
  description: "Plataforma administrativa de Tourism Hub",
  appleWebApp: {
    capable: true,
    statusBarStyle: "default",
    title: "Tourism Hub",
  },
  icons: {
    icon: [
      { url: "/icons/icon-192x192.png", sizes: "192x192", type: "image/png" },
      { url: "/icons/icon-512x512.png", sizes: "512x512", type: "image/png" },
    ],
    apple: [
      {
        url: "/icons/apple-touch-icon.png",
        sizes: "180x180",
        type: "image/png",
      },
    ],
  },
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html
      lang="es"
      suppressHydrationWarning
      className={`${geistSans.variable} ${geistMono.variable} ${brandSerif.variable} h-full antialiased`}
    >
      <body className="flex min-h-full flex-col font-sans">
        <SkipToContent />
        <AppProviders>{children}</AppProviders>
      </body>
    </html>
  );
}
