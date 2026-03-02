import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Button,
  Card,
  CardContent,
  Divider,
  Grid,
  List,
  ListItem,
  ListItemText,
  MenuItem,
  Stack,
  TextField,
  Typography
} from "@mui/material";
import { useState } from "react";
import { api } from "../../lib/api";
import type { ComboOption, PagedResult, ServiceItem } from "../../types/api";

type DiscountTypeValue = "" | "1" | "2";

interface ComboItemForm {
  serviceId: string;
  quantity: number;
}

export function AdminCatalogPage() {
  const queryClient = useQueryClient();
  const [serviceForm, setServiceForm] = useState({
    name: "",
    description: "",
    price: 0,
    durationMinutes: 30
  });
  const [comboForm, setComboForm] = useState({
    name: "",
    description: "",
    discountType: "" as DiscountTypeValue,
    discountValue: 0
  });
  const [comboItems, setComboItems] = useState<ComboItemForm[]>([
    { serviceId: "", quantity: 1 }
  ]);

  const servicesQuery = useQuery({
    queryKey: ["services", "admin"],
    queryFn: async () => (await api.get<PagedResult<ServiceItem>>("/services?pageSize=50")).data
  });

  const combosQuery = useQuery({
    queryKey: ["combos", "admin"],
    queryFn: async () => (await api.get<PagedResult<ComboOption>>("/combos?pageSize=20")).data
  });

  const createServiceMutation = useMutation({
    mutationFn: async () => {
      await api.post("/services", { ...serviceForm, isActive: true });
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["services", "admin"] });
      setServiceForm({ name: "", description: "", price: 0, durationMinutes: 30 });
    }
  });

  const createComboMutation = useMutation({
    mutationFn: async () => {
      const validItems = comboItems.filter((item) => item.serviceId);

      await api.post("/combos", {
        name: comboForm.name,
        description: comboForm.description,
        discountType: comboForm.discountType ? Number(comboForm.discountType) : null,
        discountValue: comboForm.discountValue,
        isActive: true,
        items: validItems.map((item) => ({
          serviceId: item.serviceId,
          quantity: item.quantity
        }))
      });
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["combos", "admin"] });
      setComboForm({
        name: "",
        description: "",
        discountType: "",
        discountValue: 0
      });
      setComboItems([{ serviceId: "", quantity: 1 }]);
    }
  });

  function updateComboItem(index: number, value: Partial<ComboItemForm>) {
    setComboItems((currentItems) =>
      currentItems.map((item, itemIndex) =>
        itemIndex === index ? { ...item, ...value } : item
      )
    );
  }

  function addComboItem() {
    setComboItems((currentItems) => [...currentItems, { serviceId: "", quantity: 1 }]);
  }

  function removeComboItem(index: number) {
    setComboItems((currentItems) =>
      currentItems.length === 1
        ? [{ serviceId: "", quantity: 1 }]
        : currentItems.filter((_, itemIndex) => itemIndex !== index)
    );
  }

  return (
    <Stack spacing={3}>
      <Typography variant="h4">Catalogo</Typography>

      <Grid container spacing={3}>
        <Grid item xs={12} lg={6}>
          <Card>
            <CardContent>
              <Stack spacing={2}>
                <Typography variant="h6">Servicos</Typography>
                <TextField
                  label="Nome"
                  value={serviceForm.name}
                  onChange={(event) =>
                    setServiceForm((prev) => ({ ...prev, name: event.target.value }))
                  }
                />
                <TextField
                  label="Descricao"
                  value={serviceForm.description}
                  onChange={(event) =>
                    setServiceForm((prev) => ({ ...prev, description: event.target.value }))
                  }
                />
                <TextField
                  label="Preco"
                  type="number"
                  value={serviceForm.price}
                  onChange={(event) =>
                    setServiceForm((prev) => ({ ...prev, price: Number(event.target.value) }))
                  }
                />
                <TextField
                  label="Duracao (min)"
                  type="number"
                  value={serviceForm.durationMinutes}
                  onChange={(event) =>
                    setServiceForm((prev) => ({
                      ...prev,
                      durationMinutes: Number(event.target.value)
                    }))
                  }
                />
                <Button variant="contained" onClick={() => createServiceMutation.mutate()}>
                  Adicionar servico
                </Button>
                <Divider />
                <List dense>
                  {servicesQuery.data?.items.map((item) => (
                    <ListItem key={item.id}>
                      <ListItemText
                        primary={item.name}
                        secondary={`R$ ${item.price.toFixed(2)} - ${item.durationMinutes} min`}
                      />
                    </ListItem>
                  ))}
                </List>
              </Stack>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} lg={6}>
          <Card>
            <CardContent>
              <Stack spacing={2}>
                <Typography variant="h6">Combos</Typography>
                <TextField
                  label="Nome do combo"
                  value={comboForm.name}
                  onChange={(event) =>
                    setComboForm((prev) => ({ ...prev, name: event.target.value }))
                  }
                />
                <TextField
                  label="Descricao"
                  value={comboForm.description}
                  onChange={(event) =>
                    setComboForm((prev) => ({ ...prev, description: event.target.value }))
                  }
                />
                <TextField
                  select
                  label="Tipo de desconto"
                  value={comboForm.discountType}
                  onChange={(event) =>
                    setComboForm((prev) => ({
                      ...prev,
                      discountType: event.target.value as DiscountTypeValue
                    }))
                  }
                >
                  <MenuItem value="">Sem desconto</MenuItem>
                  <MenuItem value="1">Percentual</MenuItem>
                  <MenuItem value="2">Valor fixo</MenuItem>
                </TextField>
                <TextField
                  label="Valor do desconto"
                  type="number"
                  value={comboForm.discountValue}
                  onChange={(event) =>
                    setComboForm((prev) => ({
                      ...prev,
                      discountValue: Number(event.target.value)
                    }))
                  }
                />
                <Divider />
                <Typography variant="subtitle2">Servicos do combo</Typography>
                {comboItems.map((item, index) => (
                  <Stack
                    key={`combo-item-${index}`}
                    direction={{ xs: "column", md: "row" }}
                    spacing={2}
                  >
                    <TextField
                      select
                      fullWidth
                      label={`Servico ${index + 1}`}
                      value={item.serviceId}
                      onChange={(event) =>
                        updateComboItem(index, { serviceId: event.target.value })
                      }
                    >
                      <MenuItem value="">Selecione</MenuItem>
                      {servicesQuery.data?.items.map((service) => (
                        <MenuItem key={service.id} value={service.id}>
                          {service.name}
                        </MenuItem>
                      ))}
                    </TextField>
                    <TextField
                      label="Qtd"
                      type="number"
                      sx={{ width: { xs: "100%", md: 120 } }}
                      value={item.quantity}
                      onChange={(event) =>
                        updateComboItem(index, {
                          quantity: Math.max(1, Number(event.target.value) || 1)
                        })
                      }
                    />
                    <Button
                      variant="text"
                      color="secondary"
                      onClick={() => removeComboItem(index)}
                    >
                      Remover
                    </Button>
                  </Stack>
                ))}
                <Stack direction={{ xs: "column", md: "row" }} spacing={2}>
                  <Button variant="outlined" onClick={addComboItem}>
                    Adicionar servico
                  </Button>
                  <Button variant="contained" onClick={() => createComboMutation.mutate()}>
                    Salvar combo
                  </Button>
                </Stack>
                <Divider />
                <List dense>
                  {combosQuery.data?.items.map((item) => (
                    <ListItem key={item.id}>
                      <ListItemText
                        primary={item.name}
                        secondary={`R$ ${item.finalPrice.toFixed(2)} - ${item.totalDurationMinutes} min`}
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
