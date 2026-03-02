import {
  createContext,
  PropsWithChildren,
  useContext,
  useEffect,
  useState
} from "react";

export type BrandingMode = "name" | "logo";

interface BrandingState {
  barbershopName: string;
  brandingMode: BrandingMode;
  logoUrl: string;
  primaryColor: string;
  secondaryColor: string;
  textColor: string;
}

interface BrandingContextValue extends BrandingState {
  updateBranding: (value: Partial<BrandingState>) => void;
  resetBranding: () => void;
}

const storageKey = "barbershop.branding.settings";
const defaultBranding: BrandingState = {
  barbershopName: "Barbearia Pro",
  brandingMode: "name",
  logoUrl: "",
  primaryColor: "#0f766e",
  secondaryColor: "#c2410c",
  textColor: "#0f172a"
};

const BrandingContext = createContext<BrandingContextValue | null>(null);

function readStoredBranding(): BrandingState {
  if (typeof window === "undefined") {
    return defaultBranding;
  }

  const rawValue = window.localStorage.getItem(storageKey);
  if (!rawValue) {
    return defaultBranding;
  }

  try {
    const parsedValue = JSON.parse(rawValue) as Partial<BrandingState>;

    return {
      barbershopName: parsedValue.barbershopName?.trim() || defaultBranding.barbershopName,
      brandingMode: parsedValue.brandingMode === "logo" ? "logo" : "name",
      logoUrl: parsedValue.logoUrl?.trim() || "",
      primaryColor: parsedValue.primaryColor?.trim() || defaultBranding.primaryColor,
      secondaryColor: parsedValue.secondaryColor?.trim() || defaultBranding.secondaryColor,
      textColor: parsedValue.textColor?.trim() || defaultBranding.textColor
    };
  } catch {
    return defaultBranding;
  }
}

export function BrandingProvider({ children }: PropsWithChildren) {
  const [branding, setBranding] = useState<BrandingState>(readStoredBranding);

  useEffect(() => {
    window.localStorage.setItem(storageKey, JSON.stringify(branding));
  }, [branding]);

  function updateBranding(value: Partial<BrandingState>) {
    setBranding((currentBranding) => ({
      barbershopName: value.barbershopName?.trim() || currentBranding.barbershopName,
      brandingMode: value.brandingMode ?? currentBranding.brandingMode,
      logoUrl: value.logoUrl?.trim() ?? currentBranding.logoUrl,
      primaryColor: value.primaryColor?.trim() || currentBranding.primaryColor,
      secondaryColor: value.secondaryColor?.trim() || currentBranding.secondaryColor,
      textColor: value.textColor?.trim() || currentBranding.textColor
    }));
  }

  function resetBranding() {
    setBranding(defaultBranding);
  }

  return (
    <BrandingContext.Provider
      value={{
        ...branding,
        updateBranding,
        resetBranding
      }}
    >
      {children}
    </BrandingContext.Provider>
  );
}

export function useBranding() {
  const context = useContext(BrandingContext);
  if (!context) {
    throw new Error("useBranding must be used inside BrandingProvider.");
  }

  return context;
}
