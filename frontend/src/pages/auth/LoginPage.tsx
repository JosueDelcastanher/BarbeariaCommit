import { zodResolver } from "@hookform/resolvers/zod";
import { Alert, Button, Card, CardContent, Stack, TextField, Typography } from "@mui/material";
import { useForm } from "react-hook-form";
import { useNavigate } from "react-router-dom";
import { z } from "zod";
import { useAuth } from "../../lib/auth";
import { BrandMark } from "../../components/BrandMark";

const schema = z.object({
  email: z.string().email(),
  password: z.string().min(8)
});

type LoginForm = z.infer<typeof schema>;

export function LoginPage() {
  const navigate = useNavigate();
  const { login } = useAuth();
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
    setError
  } = useForm<LoginForm>({
    resolver: zodResolver(schema)
  });

  async function onSubmit(values: LoginForm) {
    try {
      await login(values.email, values.password);
      navigate("/");
    } catch {
      setError("root", {
        message: "Nao foi possivel autenticar com as credenciais informadas."
      });
    }
  }

  return (
    <Card sx={{ maxWidth: 520, mx: "auto" }}>
      <CardContent sx={{ p: 4 }}>
        <Stack component="form" spacing={2} onSubmit={handleSubmit(onSubmit)}>
          <Stack spacing={1.5} alignItems="center" sx={{ textAlign: "center", mb: 1 }}>
            <BrandMark size="login" centered />
            <Typography variant="h5">Entrar</Typography>
            <Typography color="text.secondary">
              Use suas credenciais para acessar o sistema da barbearia.
            </Typography>
          </Stack>

          {errors.root && <Alert severity="error">{errors.root.message}</Alert>}

          <TextField
            label="E-mail"
            type="email"
            error={!!errors.email}
            helperText={errors.email?.message}
            {...register("email")}
          />
          <TextField
            label="Senha"
            type="password"
            error={!!errors.password}
            helperText={errors.password?.message}
            {...register("password")}
          />

          <Button type="submit" variant="contained" size="large" disabled={isSubmitting}>
            Acessar
          </Button>
          <Button
            type="button"
            variant="outlined"
            size="large"
            onClick={() => navigate("/register")}
          >
            Criar conta
          </Button>
        </Stack>
      </CardContent>
    </Card>
  );
}
