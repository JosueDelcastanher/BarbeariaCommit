import { zodResolver } from "@hookform/resolvers/zod";
import { Alert, Button, Card, CardContent, Stack, TextField, Typography } from "@mui/material";
import { useForm } from "react-hook-form";
import { useNavigate } from "react-router-dom";
import { z } from "zod";
import { useAuth } from "../../lib/auth";

const schema = z.object({
  fullName: z.string().min(3),
  email: z.string().email(),
  phoneNumber: z.string().min(8),
  password: z.string().min(8)
});

type RegisterForm = z.infer<typeof schema>;

export function RegisterPage() {
  const navigate = useNavigate();
  const { register: createAccount } = useAuth();
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
    setError
  } = useForm<RegisterForm>({
    resolver: zodResolver(schema)
  });

  async function onSubmit(values: RegisterForm) {
    try {
      await createAccount(values);
      navigate("/customer/book");
    } catch {
      setError("root", { message: "Nao foi possivel criar a conta agora." });
    }
  }

  return (
    <Card sx={{ maxWidth: 520, mx: "auto" }}>
      <CardContent sx={{ p: 4 }}>
        <Stack component="form" spacing={2} onSubmit={handleSubmit(onSubmit)}>
          <Typography variant="h4">Criar conta</Typography>
          <Typography color="text.secondary">
            Cadastro rapido para agendar atendimentos com praticidade.
          </Typography>

          {errors.root && <Alert severity="error">{errors.root.message}</Alert>}

          <TextField
            label="Nome completo"
            error={!!errors.fullName}
            helperText={errors.fullName?.message}
            {...register("fullName")}
          />
          <TextField
            label="E-mail"
            type="email"
            error={!!errors.email}
            helperText={errors.email?.message}
            {...register("email")}
          />
          <TextField
            label="Telefone"
            error={!!errors.phoneNumber}
            helperText={errors.phoneNumber?.message}
            {...register("phoneNumber")}
          />
          <TextField
            label="Senha"
            type="password"
            error={!!errors.password}
            helperText={errors.password?.message}
            {...register("password")}
          />

          <Button type="submit" variant="contained" size="large" disabled={isSubmitting}>
            Criar conta e entrar
          </Button>
        </Stack>
      </CardContent>
    </Card>
  );
}
