import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import { financeClient } from '../api/financeClient';
import { attachAuthInterceptors, getStoredSession, setStoredSession, type StoredSession } from '../api/httpSetup';
import { identityClient } from '../api/identityClient';
import type { AuthResponse, AuthenticatedUser } from '../types/api';

interface AuthContextValue {
  user: AuthenticatedUser | null;
  isAuthenticated: boolean;
  setAuthSession: (auth: AuthResponse) => void;
  logout: () => Promise<void>;
  hasPermission: (permission: string) => boolean;
}

const AuthContext = createContext<AuthContextValue | null>(null);

let interceptorsAttached = false;

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<StoredSession | null>(() => getStoredSession());

  const clearSession = useCallback(() => {
    setStoredSession(null);
    setSession(null);
  }, []);

  useEffect(() => {
    if (!interceptorsAttached) {
      interceptorsAttached = true;
      attachAuthInterceptors(identityClient, identityClient, clearSession);
      attachAuthInterceptors(financeClient, identityClient, clearSession);
    }
  }, [clearSession]);

  const setAuthSession = useCallback((auth: AuthResponse) => {
    const next: StoredSession = {
      accessToken: auth.accessToken,
      refreshToken: auth.refreshToken,
      user: auth.user
    };
    setStoredSession(next);
    setSession(next);
  }, []);

  const logout = useCallback(async () => {
    try {
      if (session?.refreshToken) {
        await identityClient.post('/auth/logout', { refreshToken: session.refreshToken });
      }
    } catch {
      // Ignore logout API errors when clearing local session
    } finally {
      clearSession();
    }
  }, [clearSession, session]);

  const hasPermission = useCallback(
    (permission: string) => {
      if (!session?.user) return false;
      return session.user.permissions.includes(permission);
    },
    [session]
  );

  return (
    <AuthContext.Provider
      value={{
        user: session?.user ?? null,
        isAuthenticated: Boolean(session?.accessToken && session?.user),
        setAuthSession,
        logout,
        hasPermission
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
