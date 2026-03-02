import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Alert,
  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Stack,
  Typography
} from "@mui/material";
import { api } from "../../lib/api";
import { formatCurrencyBr, formatDateTimeBr, getAppointmentStatusMeta } from "../../lib/uiText";
import type { AppointmentItem, PagedResult } from "../../types/api";

export function MyAppointmentsPage() {
  const queryClient = useQueryClient();
  const appointmentsQuery = useQuery({
    queryKey: ["appointments", "mine"],
    queryFn: async () => (await api.get<PagedResult<AppointmentItem>>("/appointments?pageSize=20")).data
  });

  const cancelMutation = useMutation({
    mutationFn: async (appointmentId: string) => {
      await api.put(`/appointments/${appointmentId}/status`, {
        status: 3,
        reason: "Cancelado pelo cliente"
      });
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["appointments", "mine"] });
    }
  });

  return (
    <Stack spacing={3}>
      <Typography variant="h4">Meus agendamentos</Typography>

      {appointmentsQuery.data?.items.length === 0 ? (
        <Alert severity="info">Voce ainda nao possui agendamentos cadastrados.</Alert>
      ) : null}

      {appointmentsQuery.data?.items.map((item) => (
        <Card key={item.id}>
          <CardContent>
            <Stack spacing={2}>
              <Stack direction={{ xs: "column", md: "row" }} justifyContent="space-between" spacing={1}>
                <Typography variant="h6">{item.serviceName ?? item.comboName}</Typography>
                <Chip
                  label={getAppointmentStatusMeta(item.status).label}
                  color={getAppointmentStatusMeta(item.status).chipColor}
                />
              </Stack>
              <Typography color="text.secondary">
                {formatDateTimeBr(item.startsAtUtc)} com {item.barberName}
              </Typography>
              <Typography>Valor final: {formatCurrencyBr(item.netPrice)}</Typography>
              <Divider />
              <Stack direction={{ xs: "column", md: "row" }} spacing={2}>
                <Button variant="outlined">Reagendar em breve</Button>
                <Button
                  variant="contained"
                  color="secondary"
                  onClick={() => cancelMutation.mutate(item.id)}
                >
                  Cancelar
                </Button>
              </Stack>
            </Stack>
          </CardContent>
        </Card>
      ))}
    </Stack>
  );
}
