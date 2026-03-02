import {
  createContext,
  PropsWithChildren,
  useContext,
  useEffect,
  useState
} from "react";
import { api, registerApiAuthHandlers } from "./api";
import type { AuthResponse, UserProfile } from "../types/api";

interface SessionState {
  accessToken: string;
  refreshToken: string;
  user: UserProfile;
}

interface AuthContextValue {
  session: SessionState | null;
  login: (email: string, password: string) => Promise<void>;
  register: (payload: {
    fullName: string;
    email: string;
    password: string;
    phoneNumber: string;
  }) => Promise<void>;
  logout: () => void;
  refresh: () => Promise<string | null>;
  updateSession: (response: AuthResponse) => void;
}

const storageKey = "barbershop.session";
const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: PropsWithChildren) {
  const [session, setSession] = useState<SessionState | null>(() => {
    const rawValue = window.localStorage.getItem(storageKey);
    return rawValue ? (JSON.parse(rawValue) as SessionState) : null;
  });

  useEffect(() => {
    if (session) {
      window.localStorage.setItem(storageKey, JSON.stringify(session));
    } else {
      window.localStorage.removeItem(storageKey);
    }
  }, [session]);

  async function login(email: string, password: string) {
    const { data } = await api.post<AuthResponse>("/auth/login", { email, password });
    updateSession(data);
  }

  async function register(payload: {
    fullName: string;
    email: string;
    password: string;
    phoneNumber: string;
  }) {
    const { data } = await api.post<AuthResponse>("/auth/register", payload);
    updateSession(data);
  }

  async function refresh() {
    if (!session?.refreshToken) {
      return null;
    }

    try {
      const { data } = await api.post<AuthResponse>("/auth/refresh", {
        refreshToken: session.refreshToken
      });

      updateSession(data);
      return data.accessToken;
    } catch {
      setSession(null);
      return null;
    }
  }

  function logout() {
    setSession(null);
  }

  function updateSession(response: AuthResponse) {
    setSession({
      accessToken: response.accessToken,
      refreshToken: response.refreshToken,
      user: response.user
    });
  }

  useEffect(() => {
    registerApiAuthHandlers(
      () => session?.accessToken ?? null,
      refresh
    );
  }, [session]);

  const value: AuthContextValue = {
    session,
    login,
    register,
    logout,
    refresh,
    updateSession
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error("useAuth must be used inside AuthProvider.");
  }

  return context;
}
