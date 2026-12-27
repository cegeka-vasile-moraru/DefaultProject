// What the API's Booking module sends (its Contracts folder). Times are local to the Organization.
export interface Organization {
  readonly id: string;
  readonly name: string;
  readonly logoLink: string | null;
  readonly primaryColor: string | null;
  readonly accentColor: string | null;
  readonly address: string | null;
  readonly phone: string | null;
  readonly email: string | null;
  readonly website: string | null;
  // Whether the customer chooses these when booking.
  readonly showsServices: boolean;
  readonly showsSpecialists: boolean;
  readonly isActive: boolean;
}

export interface Service {
  readonly id: string;
  readonly name: string;
  readonly price: number;
  readonly currency: string;
  readonly durationMinutes: number;
  readonly isDefault: boolean;
  readonly isActive: boolean;
}

export interface Specialist {
  readonly id: string;
  readonly name: string;
  readonly serviceIds: readonly string[];
  readonly isActive: boolean;
}

export interface FreeTimes {
  readonly week: string;
  readonly isConfirmed: boolean;
  readonly times: readonly string[];
}

export interface FreeTime {
  readonly startsAt: string;
  // One of them must be chosen. Without any, the booking is made without a Specialist.
  readonly specialistIds: readonly string[];
}

export interface BookedTime {
  readonly startsAt: string;
  readonly endsAt: string;
  readonly specialistId: string;
}

export interface FreeDay {
  readonly date: string;
  readonly isConfirmed: boolean;
  readonly times: readonly FreeTime[];
  // Of every Specialist, also those who do not perform the Service. Empty where nobody can be chosen.
  readonly booked: readonly BookedTime[];
}

export type BookingStatus = 'Requested' | 'Confirmed' | 'Declined' | 'Cancelled';

export interface Booking {
  readonly id: string;
  readonly organizationId: string;
  readonly organizationName: string;
  readonly customerId: string;
  readonly serviceId: string;
  readonly serviceName: string;
  readonly price: number;
  readonly currency: string;
  readonly status: BookingStatus;
  readonly specialistId: string | null;
  readonly specialistName: string | null;
  readonly startsAt: string;
  readonly endsAt: string;
}

export interface HoursRange {
  readonly date: string;
  readonly from: string;
  readonly to: string;
}

export interface SpecialistHours {
  readonly specialistId: string;
  readonly name: string;
  readonly hours: readonly HoursRange[];
}

export interface WorkWeek {
  readonly week: string;
  readonly monday: string;
  readonly isConfirmed: boolean;
  readonly specialists: readonly SpecialistHours[];
  readonly bookings: readonly Booking[];
}
