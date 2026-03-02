import {
  Button,
  Card,
  CardContent,
  Chip,
  Grid,
  Stack,
  Typography
} from "@mui/material";
import { Link as RouterLink } from "react-router-dom";

const highlights = [
  "Agendamento em poucos cliques",
  "Agenda por barbeiro com bloqueios",
  "Confirmacao, cancelamento e no-show",
  "Cupons, fidelidade e avaliacoes"
];

export function LandingPage() {
  return (
    <Stack spacing={4}>
      <Card
        sx={{
          overflow: "hidden",
          background:
            "linear-gradient(135deg, rgba(15,118,110,0.96), rgba(194,65,12,0.9))",
          color: "white"
        }}
      >
        <CardContent sx={{ py: 6 }}>
          <Stack spacing={3}>
            <Chip
              label="Aplicativo web completo"
              sx={{ width: "fit-content", bgcolor: "rgba(255,255,255,0.18)", color: "white" }}
            />
            <Typography variant="h3">Gestao moderna para barbearias e saloes.</Typography>
            <Typography variant="h6" sx={{ maxWidth: 720, opacity: 0.9 }}>
              Catalogo, combos, agenda inteligente, operacao por barbeiro e visao administrativa
              em uma unica plataforma responsiva.
            </Typography>
            <Stack direction={{ xs: "column", sm: "row" }} spacing={2}>
              <Button component={RouterLink} to="/register" variant="contained" color="secondary">
                Criar conta de cliente
              </Button>
              <Button
                component={RouterLink}
                to="/login"
                variant="outlined"
                sx={{ borderColor: "white", color: "white" }}
              >
                Entrar
              </Button>
            </Stack>
          </Stack>
        </CardContent>
      </Card>

      <Grid container spacing={3}>
        {highlights.map((item) => (
          <Grid item xs={12} md={6} key={item}>
            <Card>
              <CardContent>
                <Typography variant="h6">{item}</Typography>
              </CardContent>
            </Card>
          </Grid>
        ))}
      </Grid>
    </Stack>
  );
}
