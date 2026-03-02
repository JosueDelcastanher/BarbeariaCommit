-- Initial schema snapshot for the project.
-- Preferred workflow:
--   dotnet ef migrations add InitialCreate --project src/Barbershop.Infrastructure --startup-project src/Barbershop.Api
-- This file documents the expected schema and can be used as a reference for DBA review.

CREATE TABLE IF NOT EXISTS users (
    id uuid PRIMARY KEY,
    email varchar(200) NOT NULL UNIQUE,
    password_hash varchar(500) NOT NULL,
    full_name varchar(120) NOT NULL,
    phone_number varchar(25) NOT NULL,
    role integer NOT NULL,
    is_active boolean NOT NULL,
    created_at_utc timestamp with time zone NOT NULL,
    updated_at_utc timestamp with time zone NULL
);

CREATE TABLE IF NOT EXISTS services (
    id uuid PRIMARY KEY,
    name varchar(120) NOT NULL,
    description varchar(500) NOT NULL,
    price numeric(10,2) NOT NULL,
    duration_minutes integer NOT NULL,
    is_active boolean NOT NULL,
    created_at_utc timestamp with time zone NOT NULL,
    updated_at_utc timestamp with time zone NULL
);

CREATE TABLE IF NOT EXISTS appointments (
    id uuid PRIMARY KEY,
    reference_code varchar(40) NOT NULL UNIQUE,
    customer_id uuid NOT NULL,
    barber_id uuid NOT NULL,
    service_id uuid NULL,
    combo_id uuid NULL,
    coupon_id uuid NULL,
    status integer NOT NULL,
    payment_status integer NOT NULL,
    starts_at_utc timestamp with time zone NOT NULL,
    ends_at_utc timestamp with time zone NOT NULL,
    gross_price numeric(10,2) NOT NULL,
    discount_amount numeric(10,2) NOT NULL,
    net_price numeric(10,2) NOT NULL,
    notes varchar(500) NULL,
    cancellation_reason varchar(300) NULL,
    created_at_utc timestamp with time zone NOT NULL,
    updated_at_utc timestamp with time zone NULL
);
