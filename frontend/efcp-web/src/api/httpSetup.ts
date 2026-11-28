import type { AxiosError, AxiosInstance, InternalAxiosRequestConfig } from 'axios';
import type { AuthResponse } from '../types/api';

const AUTH_STORAGE_KEY = 'efcp_auth_session';

export interface StoredSession {
  accessToken: string;
  refreshToken: string;
  user: AuthResponse['user'];
}

export function getStoredSession(): StoredSession | null {
  try {
    const raw = localStorage.getItem(AUTH_STORAGE_KEY);
    return raw ? (JSON.parse(raw) as StoredSession) : null;
  } catch {
    return null;
  }
}

export function setStoredSession(session: StoredSession | null): void {
  if (!session) {
    localStorage.removeItem(AUTH_STORAGE_KEY);
    return;
  }
  localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(session));
}

let refreshPromise: Promise<string | null> | null = null;

export function attachAuthInterceptors(
  client: AxiosInstance,
  identityBaseClient: AxiosInstance,
  onSessionCleared: () => void
): void {
  client.interceptors.request.use((config: InternalAxiosRequestConfig) => {
    const session = getStoredSession();
    if (session?.accessToken) {
      config.headers.Authorization = `Bearer ${session.accessToken}`;
    }
    return config;
  });

  client.interceptors.response.use(
    (response) => response,
    async (error: AxiosError) => {
      const original = error.config as (InternalAxiosRequestConfig & { _retry?: boolean }) | undefined;
      if (!original || error.response?.status !== 401 || original._retry) {
        return Promise.reject(error);
      }

      if (original.url?.includes('/auth/login') || original.url?.includes('/auth/refresh')) {
        return Promise.reject(error);
      }

      const session = getStoredSession();
      if (!session?.refreshToken) {
        onSessionCleared();
        return Promise.reject(error);
      }

      original._retry = true;

      if (!refreshPromise) {
        refreshPromise = identityBaseClient
          .post<AuthResponse>('/auth/refresh', { refreshToken: session.refreshToken })
          .then((res) => {
            const updated: StoredSession = {
              accessToken: res.data.accessToken,
              refreshToken: res.data.refreshToken,
              user: res.data.user
            };
            setStoredSession(updated);
            return updated.accessToken;
          })
          .catch(() => {
            setStoredSession(null);
            onSessionCleared();
            return null;
          })
          .finally(() => {
            refreshPromise = null;
          });
      }

      const newToken = await refreshPromise;
      if (!newToken) {
        return Promise.reject(error);
      }

      original.headers.Authorization = `Bearer ${newToken}`;
      return client(original);
    }
  );
}
