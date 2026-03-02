import { Box, Typography } from "@mui/material";
import { useBranding } from "../lib/branding";

interface BrandMarkProps {
  size?: "header" | "login";
  centered?: boolean;
}

export function BrandMark({ size = "header", centered = false }: BrandMarkProps) {
  const { barbershopName, brandingMode, logoUrl } = useBranding();
  const showLogo = brandingMode === "logo" && Boolean(logoUrl);

  if (showLogo) {
    return (
      <Box
        component="img"
        src={logoUrl}
        alt={barbershopName}
        sx={{
          display: "block",
          height: size === "header" ? 42 : 96,
          maxWidth: size === "header" ? 180 : 260,
          width: "auto",
          objectFit: "contain",
          mx: centered ? "auto" : 0
        }}
      />
    );
  }

  return (
    <Typography
      variant={size === "header" ? "h6" : "h4"}
      color="inherit"
      sx={{
        textAlign: centered ? "center" : "left",
        fontWeight: size === "login" ? 700 : 600,
        lineHeight: 1.1
      }}
    >
      {barbershopName}
    </Typography>
  );
}
