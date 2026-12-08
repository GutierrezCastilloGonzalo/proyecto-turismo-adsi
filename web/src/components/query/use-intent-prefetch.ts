"use client";

import { useQueryClient } from "@tanstack/react-query";
import { backend } from "@/lib/api";

/**
 * Hook para prefetch anticipado de consultas en eventos hover/focus.
 * Logra transiciones de navegación instantáneas hacia vistas de edición/detalle.
 */
export function useIntentPrefetch() {
  const queryClient = useQueryClient();

  return {
    user: (accountId: string) => {
      if (!accountId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/accounts/{accountId}", {
          params: { path: { accountId } },
        }),
      );
    },
    role: (roleId: string) => {
      if (!roleId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/roles/{roleId}", {
          params: { path: { roleId } },
        }),
      );
    },
    currency: (currencyId: string) => {
      if (!currencyId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/currencies/{currencyId}", {
          params: { path: { currencyId } },
        }),
      );
    },
    exchangeRate: (exchangeRateId: string) => {
      if (!exchangeRateId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions(
          "get",
          "/api/pricing/exchange-rates/{exchangeRateId}",
          {
            params: { path: { exchangeRateId } },
          },
        ),
      );
    },
    language: (languageId: string) => {
      if (!languageId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/languages/{languageId}", {
          params: { path: { languageId } },
        }),
      );
    },
    tour: (tourId: string) => {
      if (!tourId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/tours/{tourId}", {
          params: { path: { tourId } },
        }),
      );
    },
    service: (serviceId: string) => {
      if (!serviceId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/services/{serviceId}", {
          params: { path: { serviceId } },
        }),
      );
    },
    recommendation: (recommendationId: string) => {
      if (!recommendationId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/recommendations/{recommendationId}", {
          params: { path: { recommendationId } },
        }),
      );
    },
    tourCategory: (tourCategoryId: string) => {
      if (!tourCategoryId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/tour-categories/{tourCategoryId}", {
          params: { path: { tourCategoryId } },
        }),
      );
    },
    destination: (destinationId: string) => {
      if (!destinationId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/destinations/{destinationId}", {
          params: { path: { destinationId } },
        }),
      );
    },
    tag: (tagId: string) => {
      if (!tagId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/tags/{tagId}", {
          params: { path: { tagId } },
        }),
      );
    },
    supplierCategory: (supplierCategoryId: string) => {
      if (!supplierCategoryId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions(
          "get",
          "/api/supplier-categories/{supplierCategoryId}",
          {
            params: { path: { supplierCategoryId } },
          },
        ),
      );
    },
    supplier: (supplierId: string) => {
      if (!supplierId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/suppliers/{supplierId}", {
          params: { path: { supplierId } },
        }),
      );
    },
    customer: (customerId: string) => {
      if (!customerId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/customers/{customerId}", {
          params: { path: { customerId } },
        }),
      );
    },
    seller: (sellerId: string) => {
      if (!sellerId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/sellers/{sellerId}", {
          params: { path: { sellerId } },
        }),
      );
    },
    booking: (bookingId: string) => {
      if (!bookingId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/bookings/{id}", {
          params: { path: { id: bookingId } },
        }),
      );
    },
    userRoles: (accountId: string) => {
      if (!accountId) return;
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/accounts/{accountId}/roles", {
          params: { path: { accountId } },
        }),
      );
    },
    permissionsCatalog: () => {
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/permissions"),
      );
      void queryClient.prefetchQuery(
        backend.queryOptions("get", "/api/permissions/modules"),
      );
    },
  };
}
