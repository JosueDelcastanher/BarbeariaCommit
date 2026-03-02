import axios, { AxiosError, InternalAxiosRequestConfig } from "axios";

type SessionReader = () => string | null;
type TokenRefresher = () => Promise<string | null>;

let readAccessToken: SessionReader = () => null;
let refreshAccessToken: TokenRefresher = async () => null;

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? "http://localhost:8080/api"
});

api.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  const token = readAccessToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  return config;
});

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const originalRequest = error.config as InternalAxiosRequestConfig & { _retry?: boolean };

    if (error.response?.status === 401 && originalRequest && !originalRequest._retry) {
      originalRequest._retry = true;
      const newToken = await refreshAccessToken();

      if (newToken) {
        originalRequest.headers.Authorization = `Bearer ${newToken}`;
        return api(originalRequest);
      }
    }

    return Promise.reject(error);
  }
);

export function registerApiAuthHandlers(sessionReader: SessionReader, tokenRefresher: TokenRefresher) {
  readAccessToken = sessionReader;
  refreshAccessToken = tokenRefresher;
}
