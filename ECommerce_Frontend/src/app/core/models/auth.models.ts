export interface AuthResponse {
  token: string;
  userId: number;
  name: string;
  email: string;
  role: 'Admin' | 'Customer';
  expiresAt: string;
}

export interface RegisterRequest {
  name: string;
  email: string;
  password: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}
