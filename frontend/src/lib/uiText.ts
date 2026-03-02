export type UiChipColor =
  | "default"
  | "primary"
  | "secondary"
  | "error"
  | "info"
  | "success"
  | "warning";

interface AppointmentStatusMeta {
  apiValue: number;
  label: string;
  chipColor: UiChipColor;
  background: string;
  border: string;
}

const appointmentStatusMetaMap: Record<string, AppointmentStatusMeta> = {
  "1": {
    apiValue: 1,
    label: "Pendente",
    chipColor: "warning",
    background: "#f59e0b",
    border: "#d97706"
  },
  Pending: {
    apiValue: 1,
    label: "Pendente",
    chipColor: "warning",
    background: "#f59e0b",
    border: "#d97706"
  },
  "2": {
    apiValue: 2,
    label: "Confirmado",
    chipColor: "primary",
    background: "#0f766e",
    border: "#115e59"
  },
  Confirmed: {
    apiValue: 2,
    label: "Confirmado",
    chipColor: "primary",
    background: "#0f766e",
    border: "#115e59"
  },
  "3": {
    apiValue: 3,
    label: "Cancelado",
    chipColor: "default",
    background: "#64748b",
    border: "#475569"
  },
  Cancelled: {
    apiValue: 3,
    label: "Cancelado",
    chipColor: "default",
    background: "#64748b",
    border: "#475569"
  },
  "4": {
    apiValue: 4,
    label: "Finalizado",
    chipColor: "success",
    background: "#15803d",
    border: "#166534"
  },
  Finalized: {
    apiValue: 4,
    label: "Finalizado",
    chipColor: "success",
    background: "#15803d",
    border: "#166534"
  },
  "5": {
    apiValue: 5,
    label: "No-show",
    chipColor: "error",
    background: "#b91c1c",
    border: "#991b1b"
  },
  NoShow: {
    apiValue: 5,
    label: "No-show",
    chipColor: "error",
    background: "#b91c1c",
    border: "#991b1b"
  }
};

export const appointmentStatusOptions = [
  { value: 1, label: "Pendente" },
  { value: 2, label: "Confirmado" },
  { value: 4, label: "Finalizado" },
  { value: 5, label: "No-show" },
  { value: 3, label: "Cancelado" }
] as const;

export const timeBlockTypeOptions = [
  { value: 1, label: "Pausa" },
  { value: 2, label: "Folga" },
  { value: 3, label: "Feriado" },
  { value: 4, label: "Manutencao" }
] as const;

export function getAppointmentStatusMeta(status: string | number) {
  return appointmentStatusMetaMap[String(status)] ?? appointmentStatusMetaMap["1"];
}

export function getTimeBlockTypeLabel(type: string | number) {
  switch (String(type)) {
    case "1":
    case "Break":
      return "Pausa";
    case "2":
    case "DayOff":
      return "Folga";
    case "3":
    case "Holiday":
      return "Feriado";
    case "4":
    case "Maintenance":
      return "Manutencao";
    default:
      return "Bloqueio";
  }
}

export function formatCurrencyBr(value: number) {
  return `R$ ${value.toFixed(2)}`;
}

export function formatDateTimeBr(value: string) {
  return new Date(value).toLocaleString("pt-BR", {
    dateStyle: "short",
    timeStyle: "short"
  });
}

export function formatTimeBr(value: string) {
  return new Date(value).toLocaleTimeString("pt-BR", {
    hour: "2-digit",
    minute: "2-digit"
  });
}
