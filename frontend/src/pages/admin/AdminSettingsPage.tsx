import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Grid,
  MenuItem,
  Stack,
  TextField,
  Typography
} from "@mui/material";
import { ChangeEvent, useEffect, useState } from "react";
import { api } from "../../lib/api";
import { BrandingMode, useBranding } from "../../lib/branding";
import { timeBlockTypeOptions } from "../../lib/uiText";
import type { BarberItem, PagedResult } from "../../types/api";

export function AdminSettingsPage() {
  const queryClient = useQueryClient();
  const {
    barbershopName,
    brandingMode,
    logoUrl,
    primaryColor,
    secondaryColor,
    textColor,
    updateBranding,
    resetBranding
  } = useBranding();
  const [brandingName, setBrandingName] = useState(barbershopName);
  const [brandingSelection, setBrandingSelection] = useState<BrandingMode>(brandingMode);
  const [brandingLogoUrl, setBrandingLogoUrl] = useState(logoUrl);
  const [primaryTone, setPrimaryTone] = useState(primaryColor);
  const [secondaryTone, setSecondaryTone] = useState(secondaryColor);
  const [textTone, setTextTone] = useState(textColor);
  const [schedule, setSchedule] = useState({
    barberId: "",
    dayOfWeek: 1,
    startTime: "09:00:00",
    endTime: "19:00:00",
    isClosed: false,
    slotIntervalMinutes: 15
  });
  const [block, setBlock] = useState({
    barberId: "",
    startsAtLocal: `${new Date().toISOString().slice(0, 10)}T12:00:00`,
    endsAtLocal: `${new Date().toISOString().slice(0, 10)}T13:00:00`,
    reason: "Pausa operacional",
    isAllDay: false,
    type: 1
  });

  useEffect(() => {
    setBrandingName(barbershopName);
    setBrandingSelection(brandingMode);
    setBrandingLogoUrl(logoUrl);
    setPrimaryTone(primaryColor);
    setSecondaryTone(secondaryColor);
    setTextTone(textColor);
  }, [barbershopName, brandingMode, logoUrl, primaryColor, secondaryColor, textColor]);

  const barbersQuery = useQuery({
    queryKey: ["barbers", "settings"],
    queryFn: async () => (await api.get<PagedResult<BarberItem>>("/barbers?pageSize=20")).data
  });

  const scheduleMutation = useMutation({
    mutationFn: async () => {
      await api.post("/barbers/schedule", {
        ...schedule,
        barberId: schedule.barberId || null
      });
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["barbers", "settings"] });
    }
  });

  const blockMutation = useMutation({
    mutationFn: async () => {
      await api.post("/barbers/blocks", {
        ...block,
        barberId: block.barberId || null
      });
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["barbers", "settings"] });
    }
  });

  function handleSaveBranding() {
    updateBranding({
      barbershopName: brandingName,
      brandingMode: brandingSelection,
      logoUrl: brandingLogoUrl,
      primaryColor: primaryTone,
      secondaryColor: secondaryTone,
      textColor: textTone
    });
  }

  function handleResetBranding() {
    resetBranding();
  }

  function handleLogoFileChange(event: ChangeEvent<HTMLInputElement>) {
    const selectedFile = event.target.files?.[0];

    if (!selectedFile || !selectedFile.type.startsWith("image/")) {
      return;
    }

    const fileReader = new FileReader();
    fileReader.onload = () => {
      const result = typeof fileReader.result === "string" ? fileReader.result : "";
      setBrandingLogoUrl(result);
    };
    fileReader.readAsDataURL(selectedFile);

    event.target.value = "";
  }

  const showPreviewLogo = brandingSelection === "logo" && Boolean(brandingLogoUrl);

  return (
    <Stack spacing={3}>
      <Typography variant="h4">Configuracoes da operacao</Typography>

      <Card>
        <CardContent>
          <Stack spacing={2}>
            <Typography variant="h6">Marca da barbearia</Typography>
            <Typography color="text.secondary">
              Escolha como a marca aparece na tela de acesso.
            </Typography>
            <TextField
              select
              label="Exibir marca como"
              value={brandingSelection}
              onChange={(event) => setBrandingSelection(event.target.value as BrandingMode)}
            >
              <MenuItem value="name">Texto</MenuItem>
              <MenuItem value="logo">Logo</MenuItem>
            </TextField>

            {brandingSelection === "name" ? (
              <TextField
                label="Texto exibido"
                value={brandingName}
                onChange={(event) => setBrandingName(event.target.value)}
              />
            ) : (
              <>
                <Stack direction={{ xs: "column", md: "row" }} spacing={2}>
                  <Button variant="outlined" component="label">
                    Selecionar logo do computador
                    <input hidden type="file" accept="image/*" onChange={handleLogoFileChange} />
                  </Button>
                  <Button variant="text" onClick={() => setBrandingLogoUrl("")}>
                    Remover logo
                  </Button>
                </Stack>
                <Typography color="text.secondary">
                  Escolha uma imagem local para usar como logo da tela de acesso.
                </Typography>
              </>
            )}

            <Card variant="outlined">
              <CardContent>
                <Stack spacing={1.5} alignItems="center" sx={{ textAlign: "center" }}>
                  <Typography variant="overline">Preview na tela de acesso</Typography>
                  {showPreviewLogo ? (
                    <Box
                      component="img"
                      src={brandingLogoUrl}
                      alt={brandingName || "Logo da barbearia"}
                      sx={{
                        display: "block",
                        height: 96,
                        maxWidth: 260,
                        width: "auto",
                        objectFit: "contain"
                      }}
                    />
                  ) : (
                    <Typography variant="h4" sx={{ fontWeight: 700, textAlign: "center" }}>
                      {brandingName.trim() || "Barbearia Pro"}
                    </Typography>
                  )}
                </Stack>
              </CardContent>
            </Card>
            <Stack direction={{ xs: "column", md: "row" }} spacing={2}>
              <TextField
                label="Cor principal"
                type="color"
                InputLabelProps={{ shrink: true }}
                value={primaryTone}
                onChange={(event) => setPrimaryTone(event.target.value)}
                sx={{ width: { xs: "100%", md: 180 } }}
              />
              <TextField
                label="Cor secundaria"
                type="color"
                InputLabelProps={{ shrink: true }}
                value={secondaryTone}
                onChange={(event) => setSecondaryTone(event.target.value)}
                sx={{ width: { xs: "100%", md: 180 } }}
              />
              <TextField
                label="Cor do texto"
                type="color"
                InputLabelProps={{ shrink: true }}
                value={textTone}
                onChange={(event) => setTextTone(event.target.value)}
                sx={{ width: { xs: "100%", md: 180 } }}
              />
            </Stack>
            <Stack direction={{ xs: "column", md: "row" }} spacing={2}>
              <Button variant="contained" onClick={handleSaveBranding}>
                Salvar visual
              </Button>
              <Button variant="outlined" onClick={handleResetBranding}>
                Restaurar padrao
              </Button>
            </Stack>
            <Alert severity="info">
              Marca e cores ficam salvas apenas no navegador atual do painel admin.
            </Alert>
          </Stack>
        </CardContent>
      </Card>

      <Grid container spacing={3}>
        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Stack spacing={2}>
                <Typography variant="h6">Horario de funcionamento</Typography>
                <TextField
                  select
                  label="Escopo"
                  value={schedule.barberId}
                  onChange={(event) =>
                    setSchedule((prev) => ({ ...prev, barberId: event.target.value }))
                  }
                >
                  <MenuItem value="">Geral</MenuItem>
                  {barbersQuery.data?.items.map((item) => (
                    <MenuItem key={item.barberId} value={item.barberId}>
                      {item.displayName}
                    </MenuItem>
                  ))}
                </TextField>
                <TextField
                  select
                  label="Dia da semana"
                  value={schedule.dayOfWeek}
                  onChange={(event) =>
                    setSchedule((prev) => ({ ...prev, dayOfWeek: Number(event.target.value) }))
                  }
                >
                  <MenuItem value={1}>Segunda</MenuItem>
                  <MenuItem value={2}>Terca</MenuItem>
                  <MenuItem value={3}>Quarta</MenuItem>
                  <MenuItem value={4}>Quinta</MenuItem>
                  <MenuItem value={5}>Sexta</MenuItem>
                  <MenuItem value={6}>Sabado</MenuItem>
                  <MenuItem value={0}>Domingo</MenuItem>
                </TextField>
                <TextField
                  label="Inicio"
                  type="time"
                  value={schedule.startTime.slice(0, 5)}
                  onChange={(event) =>
                    setSchedule((prev) => ({ ...prev, startTime: `${event.target.value}:00` }))
                  }
                  InputLabelProps={{ shrink: true }}
                />
                <TextField
                  label="Fim"
                  type="time"
                  value={schedule.endTime.slice(0, 5)}
                  onChange={(event) =>
                    setSchedule((prev) => ({ ...prev, endTime: `${event.target.value}:00` }))
                  }
                  InputLabelProps={{ shrink: true }}
                />
                <Button variant="contained" onClick={() => scheduleMutation.mutate()}>
                  Salvar horario
                </Button>
              </Stack>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Stack spacing={2}>
                <Typography variant="h6">Bloqueios e pausas</Typography>
                <TextField
                  select
                  label="Escopo"
                  value={block.barberId}
                  onChange={(event) =>
                    setBlock((prev) => ({ ...prev, barberId: event.target.value }))
                  }
                >
                  <MenuItem value="">Geral</MenuItem>
                  {barbersQuery.data?.items.map((item) => (
                    <MenuItem key={item.barberId} value={item.barberId}>
                      {item.displayName}
                    </MenuItem>
                  ))}
                </TextField>
                <TextField
                  label="Inicio"
                  type="datetime-local"
                  InputLabelProps={{ shrink: true }}
                  value={block.startsAtLocal}
                  onChange={(event) =>
                    setBlock((prev) => ({ ...prev, startsAtLocal: event.target.value }))
                  }
                />
                <TextField
                  label="Fim"
                  type="datetime-local"
                  InputLabelProps={{ shrink: true }}
                  value={block.endsAtLocal}
                  onChange={(event) =>
                    setBlock((prev) => ({ ...prev, endsAtLocal: event.target.value }))
                  }
                />
                <TextField
                  select
                  label="Tipo de bloqueio"
                  value={block.type}
                  onChange={(event) =>
                    setBlock((prev) => ({ ...prev, type: Number(event.target.value) }))
                  }
                >
                  {timeBlockTypeOptions.map((option) => (
                    <MenuItem key={option.value} value={option.value}>
                      {option.label}
                    </MenuItem>
                  ))}
                </TextField>
                <TextField
                  label="Motivo"
                  value={block.reason}
                  onChange={(event) =>
                    setBlock((prev) => ({ ...prev, reason: event.target.value }))
                  }
                />
                <Button
                  variant="contained"
                  color="secondary"
                  onClick={() => blockMutation.mutate()}
                >
                  Criar bloqueio
                </Button>
              </Stack>
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </Stack>
  );
}
