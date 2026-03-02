import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Avatar,
  Button,
  Card,
  CardContent,
  FormControlLabel,
  Grid,
  List,
  ListItem,
  ListItemAvatar,
  ListItemText,
  Stack,
  Switch,
  TextField,
  Typography
} from "@mui/material";
import { ChangeEvent, useState } from "react";
import { api } from "../../lib/api";
import type { BarberItem, PagedResult } from "../../types/api";

interface BarberFormState {
  fullName: string;
  email: string;
  password: string;
  phoneNumber: string;
  displayName: string;
  specialty: string;
  bio: string;
  photoDataUrl: string | null;
  appointmentBufferMinutes: number;
  isActive: boolean;
}

function createDefaultBarberForm(): BarberFormState {
  return {
    fullName: "",
    email: "",
    password: "Barber@123",
    phoneNumber: "",
    displayName: "",
    specialty: "",
    bio: "",
    photoDataUrl: null,
    appointmentBufferMinutes: 5,
    isActive: true
  };
}

export function AdminTeamPage() {
  const queryClient = useQueryClient();
  const [editingBarberId, setEditingBarberId] = useState<string | null>(null);
  const [barberForm, setBarberForm] = useState<BarberFormState>(createDefaultBarberForm);

  const barbersQuery = useQuery({
    queryKey: ["barbers", "admin"],
    queryFn: async () => (await api.get<PagedResult<BarberItem>>("/barbers?pageSize=20")).data
  });

  function resetForm() {
    setEditingBarberId(null);
    setBarberForm(createDefaultBarberForm());
  }

  const createBarberMutation = useMutation({
    mutationFn: async () => (await api.post<BarberItem>("/barbers", barberForm)).data,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["barbers", "admin"] });
      resetForm();
    }
  });

  const updateBarberMutation = useMutation({
    mutationFn: async () => {
      if (!editingBarberId) {
        return null;
      }

      return (
        await api.put<BarberItem>(`/barbers/${editingBarberId}`, {
          fullName: barberForm.fullName,
          phoneNumber: barberForm.phoneNumber,
          displayName: barberForm.displayName,
          specialty: barberForm.specialty,
          bio: barberForm.bio,
          photoDataUrl: barberForm.photoDataUrl,
          isActive: barberForm.isActive,
          appointmentBufferMinutes: barberForm.appointmentBufferMinutes
        })
      ).data;
    },
    onSuccess: async (updatedBarber) => {
      if (!updatedBarber) {
        return;
      }

      await queryClient.invalidateQueries({ queryKey: ["barbers", "admin"] });
      resetForm();
    }
  });

  function handlePhotoChange(event: ChangeEvent<HTMLInputElement>) {
    const selectedFile = event.target.files?.[0];

    if (!selectedFile) {
      return;
    }

    const fileReader = new FileReader();

    fileReader.onload = () => {
      const result = typeof fileReader.result === "string" ? fileReader.result : null;
      setBarberForm((prev) => ({ ...prev, photoDataUrl: result }));
    };

    fileReader.readAsDataURL(selectedFile);
    event.target.value = "";
  }

  function startEditing(barber: BarberItem) {
    setEditingBarberId(barber.barberId);
    setBarberForm({
      fullName: barber.fullName,
      email: barber.email,
      password: "Barber@123",
      phoneNumber: barber.phoneNumber,
      displayName: barber.displayName,
      specialty: barber.specialty,
      bio: barber.bio,
      photoDataUrl: barber.photoDataUrl ?? null,
      appointmentBufferMinutes: barber.appointmentBufferMinutes,
      isActive: barber.isActive
    });
  }

  const isEditing = Boolean(editingBarberId);

  return (
    <Stack spacing={3}>
      <Typography variant="h4">Equipe</Typography>

      <Grid container spacing={3}>
        <Grid item xs={12} lg={6}>
          <Card>
            <CardContent>
              <Stack spacing={2}>
                <Typography variant="h6">
                  {isEditing ? "Editar barbeiro" : "Cadastrar barbeiro"}
                </Typography>
                <Stack direction="row" spacing={2} alignItems="center">
                  <Avatar
                    src={barberForm.photoDataUrl ?? undefined}
                    sx={{ width: 72, height: 72 }}
                  >
                    {barberForm.displayName.trim().charAt(0) || barberForm.fullName.trim().charAt(0) || "B"}
                  </Avatar>
                  <Stack direction={{ xs: "column", sm: "row" }} spacing={1}>
                    <Button component="label" variant="outlined">
                      Selecionar foto
                      <input hidden accept="image/*" type="file" onChange={handlePhotoChange} />
                    </Button>
                    {barberForm.photoDataUrl ? (
                      <Button
                        color="secondary"
                        onClick={() =>
                          setBarberForm((prev) => ({ ...prev, photoDataUrl: null }))
                        }
                      >
                        Remover foto
                      </Button>
                    ) : null}
                  </Stack>
                </Stack>
                <TextField
                  label="Nome completo"
                  value={barberForm.fullName}
                  onChange={(event) =>
                    setBarberForm((prev) => ({ ...prev, fullName: event.target.value }))
                  }
                />
                <TextField
                  label="E-mail"
                  value={barberForm.email}
                  disabled={isEditing}
                  onChange={(event) =>
                    setBarberForm((prev) => ({ ...prev, email: event.target.value }))
                  }
                />
                {!isEditing ? (
                  <TextField
                    label="Senha inicial"
                    value={barberForm.password}
                    onChange={(event) =>
                      setBarberForm((prev) => ({ ...prev, password: event.target.value }))
                    }
                  />
                ) : null}
                <TextField
                  label="Telefone"
                  value={barberForm.phoneNumber}
                  onChange={(event) =>
                    setBarberForm((prev) => ({ ...prev, phoneNumber: event.target.value }))
                  }
                />
                <TextField
                  label="Nome de exibicao"
                  value={barberForm.displayName}
                  onChange={(event) =>
                    setBarberForm((prev) => ({ ...prev, displayName: event.target.value }))
                  }
                />
                <TextField
                  label="Especialidade"
                  value={barberForm.specialty}
                  onChange={(event) =>
                    setBarberForm((prev) => ({ ...prev, specialty: event.target.value }))
                  }
                />
                <TextField
                  label="Bio"
                  value={barberForm.bio}
                  multiline
                  minRows={3}
                  onChange={(event) =>
                    setBarberForm((prev) => ({ ...prev, bio: event.target.value }))
                  }
                />
                <TextField
                  label="Buffer entre atendimentos (min)"
                  type="number"
                  value={barberForm.appointmentBufferMinutes}
                  onChange={(event) =>
                    setBarberForm((prev) => ({
                      ...prev,
                      appointmentBufferMinutes: Number(event.target.value) || 0
                    }))
                  }
                />
                <FormControlLabel
                  control={
                    <Switch
                      checked={barberForm.isActive}
                      onChange={(event) =>
                        setBarberForm((prev) => ({ ...prev, isActive: event.target.checked }))
                      }
                    />
                  }
                  label="Barbeiro ativo"
                />
                <Stack direction={{ xs: "column", sm: "row" }} spacing={2}>
                  <Button
                    variant="contained"
                    color="secondary"
                    onClick={() =>
                      isEditing
                        ? updateBarberMutation.mutate()
                        : createBarberMutation.mutate()
                    }
                  >
                    {isEditing ? "Salvar alteracoes" : "Adicionar barbeiro"}
                  </Button>
                  {isEditing ? (
                    <Button variant="outlined" onClick={resetForm}>
                      Cancelar edicao
                    </Button>
                  ) : null}
                </Stack>
              </Stack>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} lg={6}>
          <Card>
            <CardContent>
              <Stack spacing={2}>
                <Typography variant="h6">Barbeiros cadastrados</Typography>
                <List dense>
                  {barbersQuery.data?.items.map((item) => (
                    <ListItem
                      key={item.barberId}
                      secondaryAction={
                        <Button size="small" onClick={() => startEditing(item)}>
                          Editar
                        </Button>
                      }
                    >
                      <ListItemAvatar>
                        <Avatar src={item.photoDataUrl ?? undefined}>
                          {item.displayName.trim().charAt(0) || "B"}
                        </Avatar>
                      </ListItemAvatar>
                      <ListItemText
                        primary={item.displayName}
                        secondary={`${item.specialty} - Nota ${item.averageRating.toFixed(1)} - ${
                          item.isActive ? "Ativo" : "Inativo"
                        }`}
                      />
                    </ListItem>
                  ))}
                </List>
              </Stack>
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </Stack>
  );
}
