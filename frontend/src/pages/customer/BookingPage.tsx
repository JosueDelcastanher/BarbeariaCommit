import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Alert,
  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Grid,
  MenuItem,
  Stack,
  Step,
  StepLabel,
  Stepper,
  TextField,
  Typography
} from "@mui/material";
import { api } from "../../lib/api";
import { formatCurrencyBr, formatDateTimeBr } from "../../lib/uiText";
import type {
  AvailabilitySlot,
  BarberItem,
  ComboOption,
  PagedResult,
  ServiceItem
} from "../../types/api";

const steps = ["Escolher oferta", "Escolher barbeiro e data", "Confirmar"];

export function BookingPage() {
  const queryClient = useQueryClient();
  const [activeStep, setActiveStep] = useState(0);
  const [offerType, setOfferType] = useState<"service" | "combo">("service");
  const [serviceId, setServiceId] = useState("");
  const [comboId, setComboId] = useState("");
  const [barberId, setBarberId] = useState("");
  const [date, setDate] = useState(new Date().toISOString().slice(0, 10));
  const [selectedSlot, setSelectedSlot] = useState<AvailabilitySlot | null>(null);

  const servicesQuery = useQuery({
    queryKey: ["services", "booking"],
    queryFn: async () =>
      (await api.get<PagedResult<ServiceItem>>("/services?activeOnly=true&pageSize=30")).data
  });

  const combosQuery = useQuery({
    queryKey: ["combos", "booking"],
    queryFn: async () =>
      (await api.get<PagedResult<ComboOption>>("/combos?activeOnly=true&pageSize=30")).data
  });

  const barbersQuery = useQuery({
    queryKey: ["barbers", "booking"],
    queryFn: async () =>
      (await api.get<PagedResult<BarberItem>>("/barbers?activeOnly=true&pageSize=20")).data
  });

  const availabilityQuery = useQuery({
    queryKey: ["availability", date, barberId, serviceId, comboId, offerType],
    enabled: Boolean(date && ((offerType === "service" && serviceId) || (offerType === "combo" && comboId))),
    queryFn: async () => {
      const params = new URLSearchParams({
        date,
        ...(barberId ? { barberId } : {}),
        ...(offerType === "service" ? { serviceId } : { comboId })
      });

      return (await api.get<AvailabilitySlot[]>(`/availability?${params.toString()}`)).data;
    }
  });

  const selectedOffer =
    offerType === "service"
      ? servicesQuery.data?.items.find((item) => item.id === serviceId)
      : combosQuery.data?.items.find((item) => item.id === comboId);

  const createMutation = useMutation({
    mutationFn: async () => {
      if (!selectedSlot) {
        throw new Error("Selecione um horario antes de confirmar.");
      }

      await api.post("/appointments", {
        barberId: selectedSlot.barberId,
        date,
        startTime: new Date(selectedSlot.startsAtLocal).toTimeString().slice(0, 8),
        serviceId: offerType === "service" ? serviceId : null,
        comboId: offerType === "combo" ? comboId : null,
        couponCode: null,
        notes: "Agendamento pelo portal do cliente",
        addToWaitlistIfUnavailable: true
      });
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["appointments"] });
      window.alert("Agendamento confirmado com sucesso.");
      setActiveStep(0);
      setSelectedSlot(null);
    }
  });

  return (
    <Stack spacing={3}>
      <Typography variant="h4">Agendar atendimento</Typography>
      <Stepper activeStep={activeStep} alternativeLabel>
        {steps.map((label) => (
          <Step key={label}>
            <StepLabel>{label}</StepLabel>
          </Step>
        ))}
      </Stepper>

      <Card>
        <CardContent>
          <Stack spacing={3}>
            <Stack direction={{ xs: "column", md: "row" }} spacing={2}>
              <Button
                variant={offerType === "service" ? "contained" : "outlined"}
                onClick={() => setOfferType("service")}
              >
                Servico
              </Button>
              <Button
                variant={offerType === "combo" ? "contained" : "outlined"}
                onClick={() => setOfferType("combo")}
              >
                Combo
              </Button>
            </Stack>

            {offerType === "service" ? (
              <TextField
                select
                label="Servico"
                value={serviceId}
                onChange={(event) => {
                  setServiceId(event.target.value);
                  setComboId("");
                  setActiveStep(1);
                  setSelectedSlot(null);
                }}
              >
                {servicesQuery.data?.items.map((item) => (
                  <MenuItem key={item.id} value={item.id}>
                    {item.name} - {formatCurrencyBr(item.price)} - {item.durationMinutes} min
                  </MenuItem>
                ))}
              </TextField>
            ) : (
              <TextField
                select
                label="Combo"
                value={comboId}
                onChange={(event) => {
                  setComboId(event.target.value);
                  setServiceId("");
                  setActiveStep(1);
                  setSelectedSlot(null);
                }}
              >
                {combosQuery.data?.items.map((item) => (
                  <MenuItem key={item.id} value={item.id}>
                    {item.name} - {formatCurrencyBr(item.finalPrice)} - {item.totalDurationMinutes} min
                  </MenuItem>
                ))}
              </TextField>
            )}

            <Divider />

            <Grid container spacing={2}>
              <Grid item xs={12} md={6}>
                <TextField
                  select
                  label="Barbeiro"
                  fullWidth
                  value={barberId}
                  onChange={(event) => {
                    setBarberId(event.target.value);
                    setSelectedSlot(null);
                  }}
                >
                  <MenuItem value="">Qualquer barbeiro</MenuItem>
                  {barbersQuery.data?.items.map((item) => (
                    <MenuItem key={item.barberId} value={item.barberId}>
                      {item.displayName} - {item.specialty}
                    </MenuItem>
                  ))}
                </TextField>
              </Grid>
              <Grid item xs={12} md={6}>
                <TextField
                  label="Data"
                  type="date"
                  fullWidth
                  value={date}
                  onChange={(event) => {
                    setDate(event.target.value);
                    setSelectedSlot(null);
                  }}
                  InputLabelProps={{ shrink: true }}
                />
              </Grid>
            </Grid>

            <Divider />

            {availabilityQuery.isLoading ? (
              <Typography color="text.secondary">Carregando horarios...</Typography>
            ) : availabilityQuery.data?.length ? (
              <Stack spacing={2}>
                <Typography variant="h6">Horarios disponiveis</Typography>
                <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
                  {availabilityQuery.data.map((slot) => {
                    const isSelected =
                      selectedSlot?.startsAtLocal === slot.startsAtLocal &&
                      selectedSlot.barberId === slot.barberId;

                    return (
                      <Chip
                        key={`${slot.barberId}-${slot.startsAtLocal}`}
                        label={`${new Date(slot.startsAtLocal).toLocaleTimeString("pt-BR", {
                          hour: "2-digit",
                          minute: "2-digit"
                        })} - ${slot.barberName}`}
                        color={isSelected ? "secondary" : "default"}
                        onClick={() => {
                          setSelectedSlot(slot);
                          setActiveStep(2);
                        }}
                      />
                    );
                  })}
                </Stack>
              </Stack>
            ) : (
              <Alert severity="info">
                Nenhum horario disponivel agora. Voce ainda pode seguir para a lista de espera.
              </Alert>
            )}

            <Divider />

            <Stack spacing={1}>
              <Typography variant="h6">Resumo</Typography>
              <Typography>{selectedOffer ? selectedOffer.name : "Selecione um servico ou combo"}</Typography>
              <Typography color="text.secondary">
                {selectedSlot
                  ? `${formatDateTimeBr(selectedSlot.startsAtLocal)} com ${selectedSlot.barberName}`
                  : "Nenhum horario selecionado"}
              </Typography>
            </Stack>

            <Button
              variant="contained"
              size="large"
              disabled={!selectedOffer || createMutation.isPending}
              onClick={() => createMutation.mutate()}
            >
              Confirmar agendamento
            </Button>
          </Stack>
        </CardContent>
      </Card>
    </Stack>
  );
}
