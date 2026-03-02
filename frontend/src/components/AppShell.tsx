import {
  AppBar,
  Avatar,
  Box,
  Button,
  Container,
  Drawer,
  IconButton,
  List,
  ListItemButton,
  ListItemText,
  Stack,
  Toolbar
} from "@mui/material";
import MenuRoundedIcon from "@mui/icons-material/MenuRounded";
import { PropsWithChildren, useState } from "react";
import { Link as RouterLink, useLocation } from "react-router-dom";
import { useAuth } from "../lib/auth";
import { BrandMark } from "./BrandMark";
import type { UserRole } from "../types/api";

interface NavItem {
  label: string;
  href: string;
  roles?: UserRole[];
}

const navItems: NavItem[] = [
  { label: "Agendar", href: "/customer/book", roles: ["Customer"] },
  { label: "Meus agendamentos", href: "/customer/appointments", roles: ["Customer"] },
  { label: "Perfil", href: "/customer/profile", roles: ["Customer"] },
  { label: "Agenda", href: "/barber/dashboard", roles: ["Barber"] },
  { label: "Catalogo", href: "/admin/catalog", roles: ["Admin"] },
  { label: "Equipe", href: "/admin/team", roles: ["Admin"] },
  { label: "Configuracoes", href: "/admin/settings", roles: ["Admin"] },
  { label: "Relatorios", href: "/admin/reports", roles: ["Admin"] }
];

export function AppShell({ children }: PropsWithChildren) {
  const { session, logout } = useAuth();
  const location = useLocation();
  const [open, setOpen] = useState(false);

  const visibleItems = navItems.filter(
    (item) => !item.roles || (session && item.roles.includes(session.user.role))
  );

  const brandHref = session
    ? session.user.role === "Admin"
      ? "/admin/reports"
      : session.user.role === "Barber"
        ? "/barber/dashboard"
        : "/customer/book"
    : "/login";

  return (
    <Box
      sx={{
        minHeight: "100vh",
        background: (theme) =>
          `radial-gradient(circle at top right, ${theme.palette.secondary.main}22, transparent 35%), radial-gradient(circle at top left, ${theme.palette.primary.main}24, transparent 40%), ${theme.palette.background.default}`
      }}
    >
      <AppBar position="sticky" color="transparent" elevation={0}>
        <Toolbar
          sx={{
            backdropFilter: "blur(16px)",
            borderBottom: "1px solid rgba(15, 23, 42, 0.08)"
          }}
        >
          <IconButton sx={{ mr: 1, display: { md: "none" } }} onClick={() => setOpen(true)}>
            <MenuRoundedIcon />
          </IconButton>
          <Box
            component={RouterLink}
            to={brandHref}
            sx={{
              textDecoration: "none",
              color: "inherit",
              flexGrow: 1,
              display: "flex",
              alignItems: "center",
              minHeight: 42
            }}
          >
            <BrandMark size="header" />
          </Box>

          <Stack direction="row" spacing={1} sx={{ display: { xs: "none", md: "flex" } }}>
            {visibleItems.map((item) => (
              <Button
                key={item.href}
                component={RouterLink}
                to={item.href}
                color={location.pathname === item.href ? "secondary" : "inherit"}
              >
                {item.label}
              </Button>
            ))}
          </Stack>

          {session ? (
            <Stack direction="row" spacing={1.5} alignItems="center" sx={{ ml: 2 }}>
              <Avatar
                src={session.user.photoDataUrl || undefined}
                sx={{ width: 38, height: 38 }}
              >
                {session.user.fullName.trim().charAt(0).toUpperCase()}
              </Avatar>
              <Button color="inherit" onClick={logout}>
                Sair
              </Button>
            </Stack>
          ) : (
            <Button component={RouterLink} to="/login" color="inherit">
              Entrar
            </Button>
          )}
        </Toolbar>
      </AppBar>

      <Drawer anchor="left" open={open} onClose={() => setOpen(false)} sx={{ display: { md: "none" } }}>
        <Box sx={{ width: 280, p: 2 }}>
          <List>
            {visibleItems.map((item) => (
              <ListItemButton
                key={item.href}
                component={RouterLink}
                to={item.href}
                onClick={() => setOpen(false)}
              >
                <ListItemText primary={item.label} />
              </ListItemButton>
            ))}
          </List>
        </Box>
      </Drawer>

      <Container maxWidth="lg" sx={{ py: 4, maxWidth: "1500px !important" }}>
        {children}
      </Container>
    </Box>
  );
}
