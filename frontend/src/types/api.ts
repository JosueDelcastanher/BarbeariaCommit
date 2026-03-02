export type UserRole = "Admin" | "Barber" | "Customer";

export interface UserProfile {
  userId: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  role: UserRole;
  notes?: string | null;
  photoDataUrl?: string | null;
  barberId?: string | null;
  customerId?: string | null;
  loyaltyPoints: number;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface ServiceItem {
  id: string;
  name: string;
  description: string;
  price: number;
  durationMinutes: number;
  isActive: boolean;
}

export interface ComboItem {
  serviceId: string;
  serviceName: string;
  quantity: number;
}

export interface ComboOption {
  id: string;
  name: string;
  description: string;
  finalPrice: number;
  totalDurationMinutes: number;
  isActive: boolean;
  items: ComboItem[];
}

export interface BarberItem {
  barberId: string;
  userId: string;
  fullName: string;
  displayName: string;
  email: string;
  phoneNumber: string;
  specialty: string;
  bio: string;
  photoDataUrl?: string | null;
  isActive: boolean;
  appointmentBufferMinutes: number;
  averageRating: number;
  totalReviews: number;
}

export interface TimeBlockItem {
  id: string;
  barberId?: string | null;
  startsAtUtc: string;
  endsAtUtc: string;
  reason: string;
  isAllDay: boolean;
  type: string | number;
}

export interface AvailabilitySlot {
  barberId: string;
  barberName: string;
  startsAtLocal: string;
  endsAtLocal: string;
}

export interface AppointmentItem {
  id: string;
  referenceCode: string;
  customerId: string;
  customerName: string;
  barberId: string;
  barberName: string;
  serviceId?: string | null;
  serviceName?: string | null;
  comboId?: string | null;
  comboName?: string | null;
  status: string | number;
  paymentStatus: string | number;
  startsAtUtc: string;
  endsAtUtc: string;
  grossPrice: number;
  discountAmount: number;
  netPrice: number;
  notes?: string | null;
  cancellationReason?: string | null;
}

export interface DashboardReport {
  totalAppointments: number;
  estimatedRevenue: number;
  statusBreakdown: Array<{ status: string | number; count: number }>;
  topBarbers: Array<{
    barberId: string;
    barberName: string;
    totalAppointments: number;
    revenue: number;
  }>;
}
