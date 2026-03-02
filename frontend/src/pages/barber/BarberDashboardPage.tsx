import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Alert,
  Avatar,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Grid,
  IconButton,
  MenuItem,
  Paper,
  Snackbar,
  Stack,
  TextField,
  Typography
} from "@mui/material";
import ChevronLeftRoundedIcon from "@mui/icons-material/ChevronLeftRounded";
import ChevronRightRoundedIcon from "@mui/icons-material/ChevronRightRounded";
import { useState } from "react";
import { api } from "../../lib/api";
import {
  appointmentStatusOptions,
  formatCurrencyBr,
  formatDateTimeBr,
  formatTimeBr,
  getAppointmentStatusMeta
} from "../../lib/uiText";
import type { AppointmentItem, PagedResult, TimeBlockItem } from "../../types/api";

interface FeedbackState {
  open: boolean;
  message: string;
  severity: "success" | "error";
}

type ViewMode = "day" | "week" | "month";
type CalendarCell = {
  value: string;
  dateNumber: number;
  inCurrentMonth: boolean;
};

const weekdayLabels = ["seg", "ter", "qua", "qui", "sex", "sab", "dom"];

function formatLocalDateInput(date: Date) {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

function formatFocusDateLabel(value: string) {
  return new Date(`${value}T00:00:00`).toLocaleDateString("pt-BR", {
    weekday: "long",
    day: "2-digit",
    month: "long"
  });
}

function getPaymentStatusLabel(status: string | number) {
  switch (String(status)) {
    case "1":
    case "Unpaid":
      return "Nao pago";
    case "2":
    case "Paid":
      return "Pago";
    case "3":
    case "Refunded":
      return "Estornado";
    default:
      return "Nao pago";
  }
}

function isOpenAppointment(status: string | number) {
  const apiValue = getAppointmentStatusMeta(status).apiValue;
  return apiValue === 1 || apiValue === 2;
}

function isCurrentAppointment(item: AppointmentItem) {
  if (!isOpenAppointment(item.status)) {
    return false;
  }

  const now = Date.now();
  const start = new Date(item.startsAtUtc).getTime();
  const end = new Date(item.endsAtUtc).getTime();

  return now >= start && now < end;
}

function isOverdueAppointment(item: AppointmentItem) {
  if (!isOpenAppointment(item.status)) {
    return false;
  }

  return Date.now() >= new Date(item.endsAtUtc).getTime();
}

function getWeekRange(referenceDate: Date) {
  const startDate = new Date(referenceDate);
  const currentDay = startDate.getDay();
  const offset = currentDay === 0 ? -6 : 1 - currentDay;
  startDate.setDate(startDate.getDate() + offset);
  startDate.setHours(0, 0, 0, 0);

  const endDate = new Date(startDate);
  endDate.setDate(startDate.getDate() + 6);
  endDate.setHours(23, 59, 59, 999);

  return { startDate, endDate };
}

function getInitials(name: string) {
  return name
    .split(" ")
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? "")
    .join("");
}

function buildMonthCalendar(referenceDate: Date): CalendarCell[] {
  const monthStart = new Date(referenceDate.getFullYear(), referenceDate.getMonth(), 1);
  const firstDayOffset = (monthStart.getDay() + 6) % 7;
  const gridStart = new Date(monthStart);
  gridStart.setDate(monthStart.getDate() - firstDayOffset);

  return Array.from({ length: 42 }, (_, index) => {
    const currentDate = new Date(gridStart);
    currentDate.setDate(gridStart.getDate() + index);

    return {
      value: formatLocalDateInput(currentDate),
      dateNumber: currentDate.getDate(),
      inCurrentMonth: currentDate.getMonth() === referenceDate.getMonth()
    };
  });
}

export function BarberDashboardPage() {
  const queryClient = useQueryClient();
  const baseDate = new Date();
  const initialDate = formatLocalDateInput(baseDate);
  const [focusDate, setFocusDate] = useState(initialDate);
  const [viewMode, setViewMode] = useState<ViewMode>("day");
  const [selectedAppointmentId, setSelectedAppointmentId] = useState<string | null>(null);
  const [feedback, setFeedback] = useState<FeedbackState>({
    open: false,
    message: "",
    severity: "success"
  });

  function showFeedback(message: string, severity: FeedbackState["severity"] = "success") {
    setFeedback({
      open: true,
      message,
      severity
    });
  }

  const appointmentsQuery = useQuery({
    queryKey: ["appointments", "barber"],
    queryFn: async () =>
      (await api.get<PagedResult<AppointmentItem>>("/appointments?pageSize=50")).data
  });

  const blocksQuery = useQuery({
    queryKey: ["blocks", "barber", focusDate],
    queryFn: async () =>
      (await api.get<PagedResult<TimeBlockItem>>(`/barbers/blocks?pageSize=20&date=${focusDate}`)).data
  });

  const statusMutation = useMutation({
    mutationFn: async ({
      id,
      status,
      reason,
      successMessage
    }: {
      id: string;
      status: number;
      reason: string | null;
      successMessage: string;
    }) => {
      await api.put(`/appointments/${id}/status`, { status, reason });
      return successMessage;
    },
    onSuccess: async (successMessage) => {
      await queryClient.invalidateQueries({ queryKey: ["appointments", "barber"] });
      showFeedback(successMessage);
    },
    onError: () => {
      showFeedback("Nao foi possivel atualizar o status do atendimento.", "error");
    }
  });

  function handleFocusDateChange(value: string) {
    setFocusDate(value);
    setSelectedAppointmentId(null);
  }

  function handleShiftMonth(offset: number) {
    const currentDate = new Date(`${focusDate}T00:00:00`);
    const originalDay = currentDate.getDate();
    currentDate.setDate(1);
    currentDate.setMonth(currentDate.getMonth() + offset);

    const lastDayOfMonth = new Date(
      currentDate.getFullYear(),
      currentDate.getMonth() + 1,
      0
    ).getDate();

    currentDate.setDate(Math.min(originalDay, lastDayOfMonth));
    handleFocusDateChange(formatLocalDateInput(currentDate));
  }

  function handleQuickStatusUpdate(appointmentId: string, status: number) {
    const reason =
      status === 3
        ? "Cancelado pelo barbeiro"
        : status === 5
          ? "Marcado como no-show pelo barbeiro"
          : null;

    const successMessage =
      status === 2
        ? "Atendimento confirmado."
        : status === 4
          ? "Atendimento finalizado."
          : status === 5
            ? "Atendimento marcado como no-show."
            : "Atendimento cancelado.";

    statusMutation.mutate({ id: appointmentId, status, reason, successMessage });
  }

  const appointments = [...(appointmentsQuery.data?.items ?? [])].sort(
    (left, right) =>
      new Date(left.startsAtUtc).getTime() - new Date(right.startsAtUtc).getTime()
  );

  const focusedAppointments = appointments.filter(
    (item) => formatLocalDateInput(new Date(item.startsAtUtc)) === focusDate
  );
  const upcomingAppointments = appointments.filter(
    (item) => new Date(item.endsAtUtc).getTime() >= Date.now()
  );
  const nextAppointment = upcomingAppointments[0] ?? null;
  const focusedBlocks = blocksQuery.data?.items ?? [];
  const currentFocusedAppointments = focusedAppointments.filter(isCurrentAppointment);
  const focusDateValue = new Date(`${focusDate}T00:00:00`);
  const weekRange = getWeekRange(focusDateValue);
  const monthCalendar = buildMonthCalendar(focusDateValue);
  const monthLabel = focusDateValue.toLocaleDateString("pt-BR", {
    month: "long",
    year: "numeric"
  });
  const todayValue = formatLocalDateInput(new Date());
  const appointmentCountByDate = appointments.reduce<Record<string, number>>((accumulator, item) => {
    const key = formatLocalDateInput(new Date(item.startsAtUtc));
    accumulator[key] = (accumulator[key] ?? 0) + 1;
    return accumulator;
  }, {});
  const visibleAppointments = appointments.filter((item) => {
    const startsAt = new Date(item.startsAtUtc);

    if (viewMode === "day") {
      return formatLocalDateInput(startsAt) === focusDate;
    }

    if (viewMode === "week") {
      return startsAt >= weekRange.startDate && startsAt <= weekRange.endDate;
    }

    return (
      startsAt.getFullYear() === focusDateValue.getFullYear() &&
      startsAt.getMonth() === focusDateValue.getMonth()
    );
  });
  const visibleCurrentAppointments = visibleAppointments.filter(isCurrentAppointment);
  const visiblePendingAppointments = visibleAppointments.filter(
    (item) => getAppointmentStatusMeta(item.status).apiValue === 1
  );
  const visibleRevenue = visibleAppointments
    .filter((item) => getAppointmentStatusMeta(item.status).apiValue !== 3)
    .reduce((total, item) => total + item.netPrice, 0);
  const upcomingClients = upcomingAppointments;
  const viewTitle =
    viewMode === "day"
      ? "Agenda de hoje"
      : viewMode === "week"
        ? "Agenda da semana"
        : "Agenda do mes";
  const viewSubtitle =
    viewMode === "day"
      ? formatFocusDateLabel(focusDate)
      : viewMode === "week"
        ? `${weekRange.startDate.toLocaleDateString("pt-BR")} ate ${weekRange.endDate.toLocaleDateString("pt-BR")}`
        : focusDateValue.toLocaleDateString("pt-BR", {
            month: "long",
            year: "numeric"
          });

  const selectedAppointment =
    visibleAppointments.find((item) => item.id === selectedAppointmentId) ??
    visibleCurrentAppointments[0] ??
    visibleAppointments[0] ??
    focusedAppointments.find((item) => item.id === selectedAppointmentId) ??
    currentFocusedAppointments[0] ??
    nextAppointment ??
    appointments[0] ??
    null;

  return (
    <Stack
      spacing={{ xs: 2.5, lg: 1.5 }}
      sx={{
        width: "100%",
        height: { lg: "calc(100vh - 156px)" },
        overflow: { lg: "hidden" }
      }}
    >
      <Box sx={{ px: 1 }}>
        <Card
          sx={{
            flexShrink: 0,
            background:
              "linear-gradient(135deg, rgba(15,23,42,0.96), rgba(30,41,59,0.94))",
            color: "#f8fafc"
          }}
        >
          <CardContent sx={{ p: { xs: 1.5, md: 1.5 } }}>
            <Stack
              direction={{ xs: "column", xl: "row" }}
              spacing={{ xs: 1.25, xl: 1.5 }}
              justifyContent="space-between"
              alignItems={{ xs: "flex-start", xl: "center" }}
            >
              <Stack spacing={0.35} sx={{ minWidth: 0, flex: 1 }}>
                <Typography
                  variant="overline"
                  sx={{ color: "rgba(248,250,252,0.72)", lineHeight: 1 }}
                >
                  Console da agenda
                </Typography>
                <Typography variant="h6" sx={{ color: "#f8fafc", lineHeight: 1.1 }}>
                  {viewTitle} . {viewSubtitle}
                </Typography>
                <Typography
                  variant="caption"
                  sx={{
                    color: "rgba(248,250,252,0.68)",
                    display: { xs: "block", lg: "none" }
                  }}
                >
                  Acompanhe a fila e mova os atendimentos rapidamente.
                </Typography>
              </Stack>

              <Box
                sx={{
                  flex: { xl: 1 },
                  width: { xs: "100%", xl: "auto" },
                  display: "flex",
                  justifyContent: "center"
                }}
              >
                <Stack
                  direction="row"
                  spacing={0.75}
                  sx={{
                    p: 0.35,
                    borderRadius: 3,
                    backgroundColor: "rgba(15, 23, 42, 0.36)"
                  }}
                >
                  <Button
                    size="small"
                    variant={viewMode === "day" ? "contained" : "text"}
                    color={viewMode === "day" ? "secondary" : "inherit"}
                    onClick={() => setViewMode("day")}
                    sx={{
                      color: viewMode === "day" ? undefined : "#f8fafc",
                      minWidth: 68,
                      py: 0.35
                    }}
                  >
                    Hoje
                  </Button>
                  <Button
                    size="small"
                    variant={viewMode === "week" ? "contained" : "text"}
                    color={viewMode === "week" ? "secondary" : "inherit"}
                    onClick={() => setViewMode("week")}
                    sx={{
                      color: viewMode === "week" ? undefined : "#f8fafc",
                      minWidth: 78,
                      py: 0.35
                    }}
                  >
                    Semana
                  </Button>
                  <Button
                    size="small"
                    variant={viewMode === "month" ? "contained" : "text"}
                    color={viewMode === "month" ? "secondary" : "inherit"}
                    onClick={() => setViewMode("month")}
                    sx={{
                      color: viewMode === "month" ? undefined : "#f8fafc",
                      minWidth: 62,
                      py: 0.35
                    }}
                  >
                    Mes
                  </Button>
                </Stack>
              </Box>

              <Stack
                direction={{ xs: "column", lg: "row" }}
                spacing={1}
                alignItems={{ xs: "stretch", lg: "center" }}
                sx={{
                  width: { xs: "100%", xl: "auto" },
                  flex: { xl: 1 },
                  justifyContent: { xl: "flex-end" }
                }}
              >
                <Stack
                  direction="row"
                  spacing={1}
                  useFlexGap
                  flexWrap="wrap"
                  sx={{ justifyContent: { xs: "flex-start", xl: "flex-end" } }}
                >
                  <Paper
                    elevation={0}
                    sx={{
                      px: 1.25,
                      py: 0.9,
                      minWidth: 118,
                      borderRadius: "18px",
                      backgroundColor: "rgba(15, 23, 42, 0.34)",
                      border: "1px solid rgba(248,250,252,0.08)",
                      textAlign: "center"
                    }}
                  >
                    <Typography variant="caption" sx={{ color: "rgba(248,250,252,0.68)" }}>
                      Atendimentos
                    </Typography>
                    <Typography variant="subtitle1" sx={{ color: "#f8fafc", lineHeight: 1.1 }}>
                      {visibleAppointments.length}
                    </Typography>
                  </Paper>
                  <Paper
                    elevation={0}
                    sx={{
                      px: 1.25,
                      py: 0.9,
                      minWidth: 118,
                      borderRadius: "18px",
                      backgroundColor: "rgba(15, 23, 42, 0.34)",
                      border: "1px solid rgba(248,250,252,0.08)",
                      textAlign: "center"
                    }}
                  >
                    <Typography variant="caption" sx={{ color: "rgba(248,250,252,0.68)" }}>
                      Pendentes
                    </Typography>
                    <Typography variant="subtitle1" sx={{ color: "#f8fafc", lineHeight: 1.1 }}>
                      {visiblePendingAppointments.length}
                    </Typography>
                  </Paper>
                  <Paper
                    elevation={0}
                    sx={{
                      px: 1.25,
                      py: 0.9,
                      minWidth: 140,
                      borderRadius: "18px",
                      backgroundColor: "rgba(15, 23, 42, 0.34)",
                      border: "1px solid rgba(248,250,252,0.08)",
                      textAlign: "center"
                    }}
                  >
                    <Typography variant="caption" sx={{ color: "rgba(248,250,252,0.68)" }}>
                      Receita
                    </Typography>
                    <Typography variant="subtitle1" sx={{ color: "#f8fafc", lineHeight: 1.1 }}>
                      {formatCurrencyBr(visibleRevenue)}
                    </Typography>
                  </Paper>
                </Stack>
              </Stack>
            </Stack>
          </CardContent>
        </Card>
      </Box>

      <Grid
        container
        spacing={2}
        sx={{
          flex: 1,
          minHeight: 0,
          alignItems: "stretch",
          "& > .MuiGrid-item": {
            paddingLeft: "8px !important"
          }
        }}
      >
        <Grid item xs={12} lg={2} sx={{ height: { lg: "100%" } }}>
          <Stack spacing={2} sx={{ width: "100%", height: "100%" }}>
            <Card
              sx={{
                flex: 1,
                display: "flex",
                background: "linear-gradient(180deg, rgba(15,23,42,0.96), rgba(30,41,59,0.94))",
                color: "#f8fafc"
              }}
            >
              <CardContent sx={{ p: 1.5, display: "flex", width: "100%" }}>
                <Stack spacing={1.25} sx={{ height: "100%", width: "100%" }}>
                  <Typography variant="subtitle1" sx={{ color: "#f8fafc", fontWeight: 700 }}>
                    Calendario
                  </Typography>
                  <Stack
                    direction="row"
                    alignItems="center"
                    justifyContent="space-between"
                    sx={{
                      px: 0.25,
                      py: 0.25,
                      borderRadius: 2.5,
                      backgroundColor: "rgba(255,255,255,0.04)"
                    }}
                  >
                    <IconButton
                      size="small"
                      onClick={() => handleShiftMonth(-1)}
                      sx={{ color: "#f8fafc" }}
                    >
                      <ChevronLeftRoundedIcon fontSize="small" />
                    </IconButton>
                    <Typography
                      variant="body2"
                      sx={{
                        color: "#f8fafc",
                        fontWeight: 700,
                        textTransform: "capitalize"
                      }}
                    >
                      {monthLabel}
                    </Typography>
                    <IconButton
                      size="small"
                      onClick={() => handleShiftMonth(1)}
                      sx={{ color: "#f8fafc" }}
                    >
                      <ChevronRightRoundedIcon fontSize="small" />
                    </IconButton>
                  </Stack>

                  <Box
                    sx={{
                      flex: 1,
                      display: "flex",
                      flexDirection: "column",
                      justifyContent: "space-between",
                      minHeight: 0
                    }}
                  >
                    <Stack spacing={0.5}>
                      <Grid container columns={7} spacing={0.5}>
                        {weekdayLabels.map((label) => (
                          <Grid key={label} item xs={1}>
                            <Typography
                              variant="caption"
                              sx={{
                                display: "block",
                                textAlign: "center",
                                color: "rgba(248,250,252,0.62)",
                                fontWeight: 700,
                                textTransform: "uppercase"
                              }}
                            >
                              {label}
                            </Typography>
                          </Grid>
                        ))}
                      </Grid>

                      <Grid container columns={7} spacing={0.5}>
                        {monthCalendar.map((cell) => {
                          const isSelected = cell.value === focusDate;
                          const isToday = cell.value === todayValue;
                          const appointmentCount = appointmentCountByDate[cell.value] ?? 0;

                          return (
                            <Grid key={cell.value} item xs={1}>
                              <Button
                                size="small"
                                onClick={() => handleFocusDateChange(cell.value)}
                                sx={{
                                  minWidth: 0,
                                  width: "100%",
                                  height: 40,
                                  p: 0,
                                  borderRadius: 2,
                                  border: isSelected
                                    ? "1px solid rgba(255,255,255,0.34)"
                                    : "1px solid rgba(255,255,255,0.06)",
                                  backgroundColor: isSelected
                                    ? "rgba(255,255,255,0.14)"
                                    : isToday
                                      ? "rgba(194,65,12,0.2)"
                                      : "rgba(255,255,255,0.03)",
                                  color: cell.inCurrentMonth
                                    ? "#f8fafc"
                                    : "rgba(248,250,252,0.34)"
                                }}
                              >
                                <Stack spacing={0.15} alignItems="center">
                                  <Typography
                                    variant="caption"
                                    sx={{ fontWeight: isSelected ? 800 : 600, lineHeight: 1 }}
                                  >
                                    {cell.dateNumber}
                                  </Typography>
                                  <Box
                                    sx={{
                                      width: 4,
                                      height: 4,
                                      borderRadius: "50%",
                                      backgroundColor:
                                        appointmentCount > 0 ? "#f59e0b" : "transparent"
                                    }}
                                  />
                                </Stack>
                              </Button>
                            </Grid>
                          );
                        })}
                      </Grid>
                    </Stack>

                    <Stack direction="row" spacing={1} alignItems="center">
                      <Button
                        size="small"
                        variant="outlined"
                        onClick={() => handleFocusDateChange(todayValue)}
                        sx={{
                          color: "#f8fafc",
                          borderColor: "rgba(248,250,252,0.18)"
                        }}
                      >
                        Hoje
                      </Button>
                    </Stack>
                  </Box>
                </Stack>
              </CardContent>
            </Card>
          </Stack>
        </Grid>

        <Grid item xs={12} lg={6} sx={{ display: "flex", height: { lg: "100%" } }}>
          <Stack spacing={2} sx={{ width: "100%", height: "100%" }}>
            <Card
              sx={{ flex: 1, minHeight: 0, display: "flex", overflow: "hidden", width: "100%" }}
            >
              <CardContent sx={{ height: "100%", display: "flex", width: "100%", p: 1.75 }}>
                <Stack
                  spacing={2}
                  sx={{ height: "100%", width: "100%", minHeight: 0 }}
                >
                  <Stack
                    direction={{ xs: "column", sm: "row" }}
                    spacing={1}
                    justifyContent="space-between"
                    alignItems={{ xs: "flex-start", sm: "center" }}
                  >
                    <Stack spacing={0.5}>
                      <Typography variant="h5">{viewTitle}</Typography>
                      <Typography color="text.secondary">{viewSubtitle}</Typography>
                    </Stack>
                    <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
                      <Chip
                        label={`${visibleAppointments.length} atendimento(s)`}
                        color="primary"
                        size="small"
                      />
                      <Chip
                        label={`${visibleCurrentAppointments.length} em andamento`}
                        color="success"
                        size="small"
                      />
                      <Chip
                        label={`${visiblePendingAppointments.length} pendente(s)`}
                        color="error"
                        size="small"
                      />
                    </Stack>
                  </Stack>

                  <Box
                    sx={{
                      width: "100%",
                      flex: 1,
                      minHeight: 0,
                      height: 0,
                      overflowY: "auto",
                      overscrollBehavior: "contain"
                    }}
                  >
                    {appointmentsQuery.isLoading ? (
                      <Typography color="text.secondary">Carregando agenda...</Typography>
                    ) : visibleAppointments.length === 0 ? (
                      <Alert severity="info">
                        Nenhum atendimento encontrado para o periodo selecionado.
                      </Alert>
                    ) : (
                      <Stack spacing={1.5} sx={{ width: "100%", alignItems: "stretch" }}>
                        {visibleAppointments.map((item) => {
                          const statusMeta = getAppointmentStatusMeta(item.status);
                          const isSelected = selectedAppointment?.id === item.id;
                          const isCurrent = isCurrentAppointment(item);
                          const isOverdue = isOverdueAppointment(item);
                          const canConfirm = statusMeta.apiValue === 1;
                          const canFinalize =
                            statusMeta.apiValue === 1 || statusMeta.apiValue === 2;
                          const canMarkNoShow =
                            statusMeta.apiValue === 1 || statusMeta.apiValue === 2;

                          return (
                            <Paper
                              key={item.id}
                              elevation={0}
                              onClick={() => setSelectedAppointmentId(item.id)}
                              sx={{
                                width: "100%",
                                boxSizing: "border-box",
                                p: 2,
                                borderRadius: "5px",
                                cursor: "pointer",
                                border: isSelected
                                  ? "1px solid rgba(15, 118, 110, 0.32)"
                                  : "1px solid rgba(15, 23, 42, 0.08)",
                                background: (theme) =>
                                  isCurrent
                                    ? `linear-gradient(135deg, ${theme.palette.secondary.main}, ${theme.palette.secondary.dark})`
                                    : isSelected
                                      ? `${theme.palette.primary.main}12`
                                      : isOverdue
                                        ? "rgba(254, 242, 242, 0.95)"
                                        : "rgba(255, 255, 255, 0.9)",
                                color: isCurrent ? "#fffaf0" : "inherit"
                              }}
                            >
                              <Stack spacing={1.5}>
                                <Stack
                                  direction={{ xs: "column", sm: "row" }}
                                  spacing={1}
                                  justifyContent="space-between"
                                  alignItems={{ xs: "flex-start", sm: "center" }}
                                >
                                  <Stack direction="row" spacing={1.5} alignItems="center">
                                    <Avatar
                                      sx={{
                                        width: 52,
                                        height: 52,
                                        bgcolor: isCurrent ? "rgba(255,255,255,0.2)" : "primary.main"
                                      }}
                                    >
                                      {getInitials(item.customerName)}
                                    </Avatar>
                                    <Stack spacing={0.25}>
                                      <Typography variant="subtitle1" fontWeight={800}>
                                        {formatTimeBr(item.startsAtUtc)} . {item.customerName}
                                      </Typography>
                                      <Typography
                                        color={isCurrent ? "rgba(255,250,240,0.84)" : "text.secondary"}
                                        variant="body2"
                                      >
                                        {item.serviceName ?? item.comboName ?? "Atendimento"}
                                      </Typography>
                                    </Stack>
                                  </Stack>
                                  <Chip
                                    label={statusMeta.label}
                                    color={isCurrent ? "default" : statusMeta.chipColor}
                                    size="small"
                                    sx={
                                      isCurrent
                                        ? {
                                            backgroundColor: "#fffaf0",
                                            color: "#7c2d12"
                                          }
                                        : undefined
                                    }
                                  />
                                </Stack>

                                <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
                                  <Chip
                                    label={getPaymentStatusLabel(item.paymentStatus)}
                                    variant="outlined"
                                    size="small"
                                    sx={{
                                      color: isCurrent ? "#fffaf0" : "inherit",
                                      borderColor: isCurrent ? "rgba(255,250,240,0.36)" : undefined
                                    }}
                                  />
                                  <Chip
                                    label={formatCurrencyBr(item.netPrice)}
                                    variant="outlined"
                                    size="small"
                                    sx={{
                                      color: isCurrent ? "#fffaf0" : "inherit",
                                      borderColor: isCurrent ? "rgba(255,250,240,0.36)" : undefined
                                    }}
                                  />
                                  {isOverdue && !isCurrent ? (
                                    <Chip label="Atrasado" color="error" size="small" />
                                  ) : null}
                                </Stack>

                                <Stack
                                  direction={{ xs: "column", sm: "row" }}
                                  spacing={1}
                                  useFlexGap
                                  flexWrap="wrap"
                                >
                                  <Button
                                    size="small"
                                    variant={isCurrent ? "contained" : "outlined"}
                                    disabled={!canConfirm || statusMutation.isPending}
                                    onClick={(event) => {
                                      event.stopPropagation();
                                      handleQuickStatusUpdate(item.id, 2);
                                    }}
                                    sx={
                                      isCurrent
                                        ? {
                                            bgcolor: "#fffaf0",
                                            color: "#7c2d12"
                                          }
                                        : undefined
                                    }
                                  >
                                    Confirmar
                                  </Button>
                                  <Button
                                    size="small"
                                    variant={isCurrent ? "contained" : "outlined"}
                                    disabled={!canFinalize || statusMutation.isPending}
                                    onClick={(event) => {
                                      event.stopPropagation();
                                      handleQuickStatusUpdate(item.id, 4);
                                    }}
                                    sx={
                                      isCurrent
                                        ? {
                                            bgcolor: "#fffaf0",
                                            color: "#7c2d12"
                                          }
                                        : undefined
                                    }
                                  >
                                    Finalizar
                                  </Button>
                                  <Button
                                    size="small"
                                    variant="outlined"
                                    color={isCurrent ? "inherit" : "warning"}
                                    disabled={!canMarkNoShow || statusMutation.isPending}
                                    onClick={(event) => {
                                      event.stopPropagation();
                                      handleQuickStatusUpdate(item.id, 5);
                                    }}
                                    sx={
                                      isCurrent
                                        ? {
                                            color: "#fffaf0",
                                            borderColor: "rgba(255,250,240,0.36)"
                                          }
                                        : undefined
                                    }
                                  >
                                    No-show
                                  </Button>
                                </Stack>
                              </Stack>
                            </Paper>
                          );
                        })}
                      </Stack>
                    )}
                  </Box>
                </Stack>
              </CardContent>
            </Card>
          </Stack>
        </Grid>
        <Grid item xs={12} lg={4} sx={{ height: { lg: "100%" } }}>
          <Stack spacing={1.5} sx={{ height: "100%", minHeight: 0 }}>
            <Card
              sx={{
                flexShrink: 0,
                width: { xs: "100%", lg: "96%" },
                alignSelf: { xs: "stretch", lg: "flex-start" },
                flexBasis: { lg: "34%" }
              }}
            >
              <CardContent sx={{ p: 1.25, display: "flex", height: "100%" }}>
                <Stack spacing={1.25} sx={{ width: "100%", minHeight: 0 }}>
                  <Typography variant="h6">Proximos clientes</Typography>
                  <Box
                    sx={{
                      flex: 1,
                      minHeight: 0,
                      overflowY: "auto",
                      pr: 0.5
                    }}
                  >
                    {upcomingClients.length === 0 ? (
                      <Typography color="text.secondary">
                        Nenhum cliente na fila futura.
                      </Typography>
                    ) : (
                      <Stack spacing={1.5}>
                        {upcomingClients.map((item) => (
                          <Paper
                            key={item.id}
                            elevation={0}
                            onClick={() => {
                              setSelectedAppointmentId(item.id);
                              handleFocusDateChange(
                                formatLocalDateInput(new Date(item.startsAtUtc))
                              );
                            }}
                            sx={{
                              p: 1.5,
                              borderRadius: 3,
                              border: "1px solid rgba(15, 23, 42, 0.08)",
                              cursor: "pointer"
                            }}
                          >
                            <Stack direction="row" spacing={1.5} alignItems="center">
                              <Avatar sx={{ width: 42, height: 42, bgcolor: "secondary.main" }}>
                                {getInitials(item.customerName)}
                              </Avatar>
                              <Stack sx={{ flex: 1, minWidth: 0 }}>
                                <Typography fontWeight={700} noWrap>
                                  {item.customerName}
                                </Typography>
                                <Typography variant="body2" color="text.secondary" noWrap>
                                  {item.serviceName ?? item.comboName ?? "Atendimento"}
                                </Typography>
                              </Stack>
                              <Typography fontWeight={800}>
                                {formatTimeBr(item.startsAtUtc)}
                              </Typography>
                            </Stack>
                          </Paper>
                        ))}
                      </Stack>
                    )}
                  </Box>
                </Stack>
              </CardContent>
            </Card>

            <Card
              sx={{
                flex: 1,
                minHeight: 0,
                width: { xs: "100%", lg: "96%" },
                alignSelf: { xs: "stretch", lg: "flex-start" }
              }}
            >
              <CardContent sx={{ height: "100%", overflow: "hidden", p: 1.5 }}>
                <Stack spacing={1} sx={{ height: "100%" }}>
                  <Stack
                    direction={{ xs: "column", sm: "row" }}
                    spacing={1}
                    justifyContent="space-between"
                    alignItems={{ xs: "flex-start", sm: "center" }}
                  >
                    <Typography variant="h6">Atendimento selecionado</Typography>
                    {nextAppointment ? (
                      <Chip
                        label={`Proximo: ${formatTimeBr(nextAppointment.startsAtUtc)}`}
                        color="info"
                        size="small"
                      />
                    ) : null}
                  </Stack>

                  {selectedAppointment ? (
                    <>
                      <Stack direction="row" spacing={1} alignItems="center">
                        <Avatar sx={{ width: 42, height: 42, bgcolor: "primary.main" }}>
                          {getInitials(selectedAppointment.customerName)}
                        </Avatar>
                        <Stack sx={{ flex: 1 }}>
                          <Typography variant="subtitle2" fontWeight={800}>
                            {selectedAppointment.customerName}
                          </Typography>
                          <Typography variant="body2" color="text.secondary" noWrap>
                            {selectedAppointment.serviceName ??
                              selectedAppointment.comboName ??
                              "Atendimento"}
                          </Typography>
                        </Stack>
                        <Chip
                          label={getAppointmentStatusMeta(selectedAppointment.status).label}
                          color={getAppointmentStatusMeta(selectedAppointment.status).chipColor}
                          size="small"
                        />
                      </Stack>

                      <Stack spacing={0.5}>
                        <Typography color="text.secondary">
                          {formatDateTimeBr(selectedAppointment.startsAtUtc)} ate{" "}
                          {formatTimeBr(selectedAppointment.endsAtUtc)}
                        </Typography>
                        <Typography color="text.secondary">
                          Valor: {formatCurrencyBr(selectedAppointment.netPrice)} . Pagamento:{" "}
                          {getPaymentStatusLabel(selectedAppointment.paymentStatus)}
                        </Typography>
                        <Typography color="text.secondary">
                          Codigo: {selectedAppointment.referenceCode}
                        </Typography>
                        <Typography color="text.secondary">
                          Bloqueios no dia: {focusedBlocks.length}
                        </Typography>
                      </Stack>

                      {selectedAppointment.notes ? (
                        <Typography
                          variant="body2"
                          color="text.secondary"
                          sx={{
                            display: "-webkit-box",
                            WebkitBoxOrient: "vertical",
                            WebkitLineClamp: 2,
                            overflow: "hidden"
                          }}
                        >
                          Observacoes: {selectedAppointment.notes}
                        </Typography>
                      ) : null}

                      {selectedAppointment.cancellationReason ? (
                        <Typography
                          variant="body2"
                          color="text.secondary"
                          sx={{
                            display: "-webkit-box",
                            WebkitBoxOrient: "vertical",
                            WebkitLineClamp: 2,
                            overflow: "hidden"
                          }}
                        >
                          Motivo do cancelamento: {selectedAppointment.cancellationReason}
                        </Typography>
                      ) : null}

                      <TextField
                        select
                        size="small"
                        label="Atualizar status"
                        value={getAppointmentStatusMeta(selectedAppointment.status).apiValue}
                        onChange={(event) =>
                          handleQuickStatusUpdate(
                            selectedAppointment.id,
                            Number(event.target.value)
                          )
                        }
                      >
                        {appointmentStatusOptions.map((option) => (
                          <MenuItem key={option.value} value={option.value}>
                            {option.label}
                          </MenuItem>
                        ))}
                      </TextField>
                    </>
                  ) : (
                    <Alert severity="info">
                      Selecione um atendimento na fila para ver os detalhes.
                    </Alert>
                  )}
                </Stack>
              </CardContent>
            </Card>
          </Stack>
        </Grid>
      </Grid>

      <Snackbar
        open={feedback.open}
        autoHideDuration={3000}
        onClose={() =>
          setFeedback((current) => ({
            ...current,
            open: false
          }))
        }
        anchorOrigin={{ vertical: "bottom", horizontal: "right" }}
      >
        <Alert
          severity={feedback.severity}
          variant="filled"
          onClose={() =>
            setFeedback((current) => ({
              ...current,
              open: false
            }))
          }
        >
          {feedback.message}
        </Alert>
      </Snackbar>
    </Stack>
  );
}
