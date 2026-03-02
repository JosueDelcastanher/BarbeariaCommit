# Barbershop Web

Aplicativo web completo para barbearia com back-end em ASP.NET Core (.NET 8) e front-end em React + TypeScript, organizado em camadas no estilo clean architecture.

## Arquitetura

- `src/Barbershop.Domain`: entidades, enums e relacoes do dominio.
- `src/Barbershop.Application`: DTOs, validacoes com FluentValidation, servicos de caso de uso e algoritmo de disponibilidade.
- `src/Barbershop.Infrastructure`: EF Core com PostgreSQL, JWT, hash de senha, seeds e notificacoes mock.
- `src/Barbershop.Api`: Web API, Swagger, autorizacao por roles, ProblemDetails e bootstrap.
- `frontend`: SPA React com React Router, React Query, Material UI, React Hook Form, Zod e pagina de agenda do barbeiro.
- `tests`: testes unitarios e de integracao.

O documento base de arquitetura e relacoes do modelo esta em [docs/architecture.md](/c:/Aplicativos/Barbearia/docs/architecture.md).

## Modelo de dados

Entidades principais:

- `AppUser` com roles `Admin`, `Barber` e `Customer`
- `BarberProfile`
- `CustomerProfile`
- `CatalogService`
- `Combo` e `ComboItem`
- `Appointment`
- `ScheduleConfig`
- `TimeBlock`
- `Coupon`
- `Review`
- `WaitlistEntry`
- `RefreshToken`
- `NotificationLog`

Relacoes de alto nivel:

- Um `AppUser` pode ter um `BarberProfile` ou um `CustomerProfile`.
- Um `BarberProfile` possui agenda, bloqueios, agendamentos e avaliacoes.
- Um `CustomerProfile` possui agendamentos, pontos e entradas de espera.
- Um `Appointment` referencia um barbeiro, um cliente e um servico ou combo.
- `ScheduleConfig` e `TimeBlock` podem ser globais ou por barbeiro.

## Funcionalidades implementadas

MVP:

- Registro e login de cliente
- Login via seed para admin e barbeiros
- Perfil do usuario
- CRUD de servicos
- CRUD de combos
- Cadastro de barbeiros
- Configuracao de horario de funcionamento
- Bloqueio de agenda
- Consulta de disponibilidade
- Criacao, reagendamento, cancelamento e mudanca de status do agendamento
- Paginacao em listas
- Erros padronizados com `ProblemDetails`

Plus:

- Cupons
- Fidelidade por pontos
- Avaliacao do barbeiro
- Notificacoes mock
- Lista de espera
- Pagamento simulado
- Relatorios administrativos

## Estrutura de pastas

```text
.
├── docs/
├── frontend/
├── src/
│   ├── Barbershop.Api/
│   ├── Barbershop.Application/
│   ├── Barbershop.Domain/
│   └── Barbershop.Infrastructure/
├── tests/
│   ├── Barbershop.IntegrationTests/
│   └── Barbershop.UnitTests/
├── docker-compose.yml
└── README.md
```

## Como rodar com Docker

1. Execute `docker compose up --build`.
2. A API sobe em `http://localhost:8080`.
3. O PostgreSQL sobe em `localhost:5432`.
4. O Swagger fica em `http://localhost:8080/swagger`.

## Como rodar local sem Docker

Back-end:

1. Instale .NET 8 SDK e PostgreSQL.
2. Ajuste `ConnectionStrings:DefaultConnection` em [src/Barbershop.Api/appsettings.json](/c:/Aplicativos/Barbearia/src/Barbershop.Api/appsettings.json).
3. Rode `dotnet restore`.
4. Rode `dotnet run --project src/Barbershop.Api`.

Front-end:

1. Instale Node.js 20+.
2. Em `frontend`, rode `npm install`.
3. Copie `.env.example` para `.env` e ajuste `VITE_API_URL` se necessario.
4. Rode `npm run dev`.

## Credenciais seed

- Admin: `admin@barbershop.local` / `Admin@123`
- Barber 1: `rafael@barbershop.local` / `Barber@123`
- Barber 2: `marcos@barbershop.local` / `Barber@123`
- Cliente demo: `cliente@barbershop.local` / `Client@123`

## Endpoints principais

Auth:

- `POST /api/auth/register`
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `GET /api/auth/me`
- `PUT /api/auth/me`

Catalogo:

- `GET /api/services`
- `POST /api/services`
- `PUT /api/services/{id}`
- `GET /api/combos`
- `POST /api/combos`
- `PUT /api/combos/{id}`
- `GET /api/coupons`
- `POST /api/coupons`

Operacao:

- `GET /api/barbers`
- `POST /api/barbers`
- `PUT /api/barbers/{id}`
- `POST /api/barbers/schedule`
- `GET /api/barbers/blocks`
- `POST /api/barbers/blocks`
- `GET /api/availability`
- `GET /api/appointments`
- `POST /api/appointments`
- `PUT /api/appointments/{id}/reschedule`
- `PUT /api/appointments/{id}/status`
- `PUT /api/appointments/{id}/payment`
- `POST /api/appointments/waitlist`
- `POST /api/appointments/{id}/reviews`
- `GET /api/reports/dashboard`

Exemplos de request/response praticos tambem estao em [src/Barbershop.Api/Barbershop.Api.http](/c:/Aplicativos/Barbearia/src/Barbershop.Api/Barbershop.Api.http).

## Algoritmo de disponibilidade

O motor de slots:

- resolve a duracao do servico ou combo
- aplica horario por barbeiro e fallback global
- considera bloqueios globais e individuais
- considera conflito com agendamentos ativos do mesmo barbeiro
- respeita buffer do barbeiro
- calcula janelas contiguas com base no intervalo configurado

A implementacao fica em [src/Barbershop.Application/Services/AvailabilityCalculator.cs](/c:/Aplicativos/Barbearia/src/Barbershop.Application/Services/AvailabilityCalculator.cs) e a orquestracao em [src/Barbershop.Application/Services/AppointmentAppService.cs](/c:/Aplicativos/Barbearia/src/Barbershop.Application/Services/AppointmentAppService.cs).

## Testes

- Unitario: [tests/Barbershop.UnitTests/AvailabilityCalculatorTests.cs](/c:/Aplicativos/Barbearia/tests/Barbershop.UnitTests/AvailabilityCalculatorTests.cs)
- Integracao: [tests/Barbershop.IntegrationTests/AppointmentBookingIntegrationTests.cs](/c:/Aplicativos/Barbearia/tests/Barbershop.IntegrationTests/AppointmentBookingIntegrationTests.cs)

## Telas entregues

- Landing page
- Login e registro
- Fluxo de agendamento do cliente
- Lista de agendamentos do cliente
- Perfil do cliente
- Agenda semanal do barbeiro
- CRUD operacional de catalogo e barbeiros
- Configuracoes de agenda
- Relatorios admin

## Checklist

- [x] Back-end .NET 8 com Web API
- [x] EF Core + PostgreSQL
- [x] JWT + refresh token
- [x] FluentValidation
- [x] Swagger/OpenAPI
- [x] Serilog
- [x] Docker Compose com API + banco
- [x] React + TypeScript
- [x] React Router
- [x] React Query
- [x] Material UI
- [x] React Hook Form + Zod
- [x] Calendario no dashboard do barbeiro
- [x] Testes minimos

## Proximos passos

- Gerar migrations EF oficiais com `dotnet ef migrations add InitialCreate`.
- Adicionar cobertura completa para CRUD de combos/cupons/barbeiros via UI.
- Implementar upload de avatar e notificacao real por provedor externo.
- Adicionar CI, linters e hardening de secrets para producao.
