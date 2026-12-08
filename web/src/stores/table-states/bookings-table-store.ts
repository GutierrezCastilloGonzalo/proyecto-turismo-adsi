import { createTableStore } from "./factory";

export type BookingListFilters = {
  status?: string;
};

export const useBookingsTableStore = createTableStore<BookingListFilters>(
  "bookings",
  {},
  20,
);
