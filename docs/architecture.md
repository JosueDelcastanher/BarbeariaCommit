# Barbershop Architecture

## Overview

The solution follows a pragmatic clean architecture split into:

- `Barbershop.Domain`: entities, enums, domain rules and relationships.
- `Barbershop.Application`: DTOs, validators, contracts and use-case services.
- `Barbershop.Infrastructure`: EF Core persistence, JWT, hashing, seed, notifications and concrete services.
- `Barbershop.Api`: HTTP layer, authentication, authorization, Swagger and composition root.
- `frontend`: React + TypeScript SPA with React Router, React Query and Material UI.

## Core Flows

1. Customer authenticates with JWT + refresh token.
2. Customer selects a service or combo.
3. Availability engine loads schedule config, blocks and existing appointments.
4. The first valid contiguous slot is reserved as an appointment.
5. Barbers update appointment lifecycle.
6. Admin configures catalog, schedules, policies and reports.

## Domain Model

### Main Entities

- `AppUser`
  - Has one role: `Admin`, `Barber`, `Customer`
  - Has many `RefreshToken`
  - May have one `BarberProfile`
  - May have one `CustomerProfile`
- `BarberProfile`
  - Belongs to one `AppUser`
  - Has many `Appointment`
  - Has many `ScheduleConfig`
  - Has many `TimeBlock`
  - Has many `Review`
- `CustomerProfile`
  - Belongs to one `AppUser`
  - Has many `Appointment`
  - Has many `Review`
  - Has many `WaitlistEntry`
- `CatalogService`
  - May appear in many `ComboItem`
  - May be linked directly to many `Appointment`
- `Combo`
  - Has many `ComboItem`
  - May be linked to many `Appointment`
- `ComboItem`
  - Belongs to one `Combo`
  - Belongs to one `CatalogService`
- `Appointment`
  - Belongs to one `CustomerProfile`
  - Belongs to one `BarberProfile`
  - Uses either one `CatalogService` or one `Combo`
  - May use one `Coupon`
  - May generate one `Review`
  - May create many `NotificationLog`
- `ScheduleConfig`
  - Optional `BarberId`
  - If null, works as global opening hours
  - If set, overrides barber schedule for the specific day
- `TimeBlock`
  - Optional `BarberId`
  - If null, works as a global block (holiday/maintenance)
- `Coupon`
  - May be used by many `Appointment`
- `Review`
  - Belongs to one `Appointment`
  - Belongs to one `BarberProfile`
  - Belongs to one `CustomerProfile`
- `WaitlistEntry`
  - Belongs to one `CustomerProfile`
  - Targets a preferred date/service/combo/barber
- `NotificationLog`
  - Stores mock email/WhatsApp notifications

## Implemented Plus Features

The implementation targets these modern features:

1. Coupons and promos
2. Loyalty points
3. Barber reviews
4. Mock notifications
5. Waitlist
6. Simulated payment status
7. Admin reports

## Availability Rules

- Slot interval is configurable (default 15 minutes).
- Service or combo duration must fit fully inside the candidate window.
- A slot is invalid if it overlaps:
  - another appointment for the same barber in `Pending`, `Confirmed` or `Finalized`
  - any active `TimeBlock`
- For `Any barber`, the engine evaluates each active barber and returns the first valid candidates.
- Schedule precedence:
  1. barber-specific `ScheduleConfig`
  2. global `ScheduleConfig`
  3. closed day if no config exists

## Time Zone

- Internal persistence uses UTC for appointment and block timestamps.
- Business rules use `America/Sao_Paulo`.
- API accepts local date inputs and converts them to UTC before saving.
