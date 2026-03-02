import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery } from "@tanstack/react-query";
import {
  Alert,
  Avatar,
  Box,
  Button,
  Card,
  CardContent,
  Stack,
  TextField,
  Typography
} from "@mui/material";
import { ChangeEvent, useEffect, useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { api } from "../../lib/api";
import { useAuth } from "../../lib/auth";
import type { UserProfile } from "../../types/api";

const schema = z.object({
  fullName: z.string().min(3),
  phoneNumber: z.string().min(8),
  notes: z.string().optional()
});

type ProfileForm = z.infer<typeof schema>;

export function ProfilePage() {
  const { updateSession, session } = useAuth();
  const [photoDataUrl, setPhotoDataUrl] = useState("");
  const form = useForm<ProfileForm>({
    resolver: zodResolver(schema)
  });

  const profileQuery = useQuery({
    queryKey: ["profile"],
    queryFn: async () => (await api.get<UserProfile>("/auth/me")).data
  });

  useEffect(() => {
    if (profileQuery.data) {
      form.reset({
        fullName: profileQuery.data.fullName,
        phoneNumber: profileQuery.data.phoneNumber,
        notes: profileQuery.data.notes ?? ""
      });
      setPhotoDataUrl(profileQuery.data.photoDataUrl ?? "");
    }
  }, [form, profileQuery.data]);

  const mutation = useMutation({
    mutationFn: async (values: ProfileForm) =>
      (
        await api.put<UserProfile>("/auth/me", {
          ...values,
          photoDataUrl: photoDataUrl || null
        })
      ).data,
    onSuccess: (data) => {
      if (session) {
        updateSession({
          accessToken: session.accessToken,
          refreshToken: session.refreshToken,
          expiresAtUtc: new Date().toISOString(),
          user: data
        });
      }
    }
  });

  function handlePhotoChange(event: ChangeEvent<HTMLInputElement>) {
    const selectedFile = event.target.files?.[0];

    if (!selectedFile || !selectedFile.type.startsWith("image/")) {
      return;
    }

    const fileReader = new FileReader();
    fileReader.onload = () => {
      const result = typeof fileReader.result === "string" ? fileReader.result : "";
      setPhotoDataUrl(result);
    };
    fileReader.readAsDataURL(selectedFile);

    event.target.value = "";
  }

  return (
    <Card sx={{ maxWidth: 640 }}>
      <CardContent sx={{ p: 4 }}>
        <Stack
          spacing={2}
          component="form"
          onSubmit={form.handleSubmit((values) => mutation.mutate(values))}
        >
          <Typography variant="h4">Perfil</Typography>
          {mutation.isSuccess && <Alert severity="success">Perfil atualizado com sucesso.</Alert>}
          <Stack spacing={1.5} alignItems="center">
            <Avatar
              src={photoDataUrl || undefined}
              sx={{
                width: 88,
                height: 88,
                fontSize: 28
              }}
            >
              {form.getValues("fullName")?.trim().charAt(0).toUpperCase() || "C"}
            </Avatar>
            <Stack direction={{ xs: "column", sm: "row" }} spacing={1.5}>
              <Button variant="outlined" component="label">
                Selecionar foto
                <input hidden type="file" accept="image/*" onChange={handlePhotoChange} />
              </Button>
              <Button variant="text" onClick={() => setPhotoDataUrl("")}>
                Remover foto
              </Button>
            </Stack>
            <Box sx={{ textAlign: "center" }}>
              <Typography variant="body2" color="text.secondary">
                A foto fica vinculada ao seu perfil e e salva no banco.
              </Typography>
            </Box>
          </Stack>
          <TextField label="Nome" {...form.register("fullName")} />
          <TextField label="Telefone" {...form.register("phoneNumber")} />
          <TextField label="Observacoes" multiline minRows={3} {...form.register("notes")} />
          <Button type="submit" variant="contained">
            Salvar
          </Button>
        </Stack>
      </CardContent>
    </Card>
  );
}
