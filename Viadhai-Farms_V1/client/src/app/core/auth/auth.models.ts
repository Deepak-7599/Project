export type UserRole = 'Admin' | 'Customer';

export interface AuthUser {
  id: number;
  fullName: string;
  email: string;
  role: UserRole;
  companyName: string | null;
  country: string | null;
  mobile: string | null;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: AuthUser;
}

export interface RegisterRequest {
  fullName: string;
  email: string;
  password: string;
  companyName: string;
  country: string;
  mobile: string;
  marketingConsent: boolean;
}

export interface RegisterAdminRequest {
  fullName: string;
  email: string;
  password: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}
