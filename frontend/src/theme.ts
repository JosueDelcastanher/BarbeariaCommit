import { createTheme } from "@mui/material";

export interface ThemePreferences {
  primaryColor: string;
  secondaryColor: string;
  textColor: string;
}

const defaultThemePreferences: ThemePreferences = {
  primaryColor: "#0f766e",
  secondaryColor: "#c2410c",
  textColor: "#0f172a"
};

export function buildAppTheme(preferences?: Partial<ThemePreferences>) {
  const themePreferences: ThemePreferences = {
    ...defaultThemePreferences,
    ...preferences
  };

  return createTheme({
    palette: {
      mode: "light",
      primary: {
        main: themePreferences.primaryColor
      },
      secondary: {
        main: themePreferences.secondaryColor
      },
      text: {
        primary: themePreferences.textColor
      },
      background: {
        default: "#f3efe7",
        paper: "#fffaf0"
      }
    },
    typography: {
      fontFamily: "'Trebuchet MS', 'Segoe UI', sans-serif",
      h3: {
        fontWeight: 700,
        letterSpacing: "-0.03em"
      },
      h4: {
        fontWeight: 700
      },
      button: {
        textTransform: "none",
        fontWeight: 700
      }
    },
    shape: {
      borderRadius: 18
    },
    components: {
      MuiCard: {
        styleOverrides: {
          root: {
            boxShadow: "0 20px 40px rgba(15, 23, 42, 0.08)"
          }
        }
      }
    }
  });
}
