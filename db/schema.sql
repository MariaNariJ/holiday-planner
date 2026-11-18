-- Holiday Planner schema (PostgreSQL), start version
-- Runs automatically the first time the Docker database volume is created.

CREATE TABLE users (
                       id                uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                       email             text NOT NULL UNIQUE,
                       password_hash     text NOT NULL,
                       full_name         text NOT NULL,
                       role              text NOT NULL CHECK (role IN ('employee', 'accounting')),
                       employment_start  date NOT NULL,
                       created_at        timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE holiday_requests (
                                  id           uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                  user_id      uuid NOT NULL REFERENCES users(id),
                                  account      text NOT NULL CHECK (account IN ('weeks_1_5', 'week_6')),
                                  from_date    date NOT NULL,
                                  to_date      date NOT NULL,
                                  hours        numeric(6,2) NOT NULL CHECK (hours > 0),
                                  status       text NOT NULL DEFAULT 'pending'
                                      CHECK (status IN ('pending', 'approved', 'denied', 'cancelled')),
                                  comment      text,
                                  decided_by   uuid REFERENCES users(id),
                                  decided_at   timestamptz,
                                  decision_comment text,
                                  created_at   timestamptz NOT NULL DEFAULT now(),
                                  CHECK (to_date >= from_date)
);

CREATE TABLE public_holidays (
                                 id    uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                 date  date NOT NULL UNIQUE,
                                 name  text NOT NULL
);