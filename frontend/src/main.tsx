import React from "react";
import ReactDOM from "react-dom/client";
import { QueryClientProvider } from "@tanstack/react-query";
import { CssBaseline, ThemeProvider } from "@mui/material";
import { BrowserRouter } from "react-router-dom";
import App from "./App";
import { queryClient } from "./lib/queryClient";
import { AuthProvider } from "./lib/auth";
import { BrandingProvider, useBranding } from "./lib/branding";
import { buildAppTheme } from "./theme";

function ThemedApplication() {
  const { primaryColor, secondaryColor, textColor } = useBranding();
  const appTheme = buildAppTheme({
    primaryColor,
    secondaryColor,
    textColor
  });

  return (
    <ThemeProvider theme={appTheme}>
      <CssBaseline />
      <QueryClientProvider client={queryClient}>
        <BrowserRouter>
          <AuthProvider>
            <App />
          </AuthProvider>
        </BrowserRouter>
      </QueryClientProvider>
    </ThemeProvider>
  );
}

ReactDOM.createRoot(document.getElementById("root")!).render(
  <React.StrictMode>
    <BrandingProvider>
      <ThemedApplication />
    </BrandingProvider>
  </React.StrictMode>
);
