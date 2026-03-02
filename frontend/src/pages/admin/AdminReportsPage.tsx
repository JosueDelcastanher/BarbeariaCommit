import { useQuery } from "@tanstack/react-query";
import {
  Card,
  CardContent,
  Grid,
  List,
  ListItem,
  ListItemText,
  Stack,
  Typography
} from "@mui/material";
import { useState } from "react";
import { api } from "../../lib/api";
import { formatCurrencyBr, getAppointmentStatusMeta } from "../../lib/uiText";
import type { DashboardReport } from "../../types/api";

export function AdminReportsPage() {
  const [from] = useState("2026-03-01");
  const [to] = useState("2026-03-31");

  const reportQuery = useQuery({
    queryKey: ["dashboard-report", from, to],
    queryFn: async () =>
      (await api.get<DashboardReport>(`/reports/dashboard?from=${from}&to=${to}`)).data
  });

  return (
    <Stack spacing={3}>
      <Typography variant="h4">Relatorios</Typography>

      <Grid container spacing={3}>
        <Grid item xs={12} md={4}>
          <Card>
            <CardContent>
              <Typography variant="overline">Agendamentos</Typography>
              <Typography variant="h3">{reportQuery.data?.totalAppointments ?? 0}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} md={4}>
          <Card>
            <CardContent>
              <Typography variant="overline">Receita estimada</Typography>
              <Typography variant="h3">
                {formatCurrencyBr(reportQuery.data?.estimatedRevenue ?? 0)}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      <Grid container spacing={3}>
        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Typography variant="h6">Status</Typography>
              <List>
                {reportQuery.data?.statusBreakdown.map((item) => (
                  <ListItem key={String(item.status)}>
                    <ListItemText
                      primary={getAppointmentStatusMeta(item.status).label}
                      secondary={`${item.count} agendamentos`}
                    />
                  </ListItem>
                ))}
              </List>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Typography variant="h6">Ranking da equipe</Typography>
              <List>
                {reportQuery.data?.topBarbers.map((item) => (
                  <ListItem key={item.barberId}>
                    <ListItemText
                      primary={item.barberName}
                      secondary={`${item.totalAppointments} atendimentos - ${formatCurrencyBr(item.revenue)}`}
                    />
                  </ListItem>
                ))}
              </List>
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </Stack>
  );
}
