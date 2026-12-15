-- Holiday Planner schema (PostgreSQL), start version
-- Runs automatically the first time the Docker database volume is created.

CREATE TABLE users (
                       id                uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                       email             text NOT NULL UNIQUE,
                       password_hash     text NOT NULL,
                       full_name         text NOT NULL,
                       role              text NOT NULL CHECK (role IN ('employee', 'accounting', 'system_owner')),
                       employment_start  date NOT NULL,
                       must_change_password boolean NOT NULL DEFAULT false,
                       created_at        timestamptz NOT NULL DEFAULT now()
);

-- Only one accountant and one system owner can exist
CREATE UNIQUE INDEX one_accountant_and_one_owner
    ON users (role) WHERE role IN ('accounting', 'system_owner');

CREATE TABLE holiday_requests (
                                  id           uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                  user_id      uuid NOT NULL REFERENCES users(id),
                                  account      text NOT NULL CHECK (account IN ('weeks_1_5', 'week_6')),
                                  from_date    date NOT NULL,
                                  to_date      date NOT NULL,
                                  from_time    time,
                                  to_time      time,
                                  hours        numeric(6,2) NOT NULL CHECK (hours > 0),
                                  status       text NOT NULL DEFAULT 'pending'
                                      CHECK (status IN ('pending', 'approved', 'denied', 'cancelled')),
                                  comment      text,
                                  decided_by   uuid REFERENCES users(id),
                                  decided_at   timestamptz,
                                  decision_comment text,
                                  created_at   timestamptz NOT NULL DEFAULT now(),
                                  CHECK (to_date >= from_date),
                                  CHECK ((from_time IS NULL) = (to_time IS NULL)),
                                  CHECK (from_time IS NULL OR (from_date = to_date AND from_time < to_time))
);

-- An employee's request to cancel an approved holiday. Accounting decides.
-- The holiday request itself only changes when the cancellation is approved.
CREATE TABLE cancellation_requests (
                                       id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                       holiday_request_id  uuid NOT NULL REFERENCES holiday_requests(id),
                                       requested_by        uuid NOT NULL REFERENCES users(id),
                                       status              text NOT NULL DEFAULT 'pending'
                                           CHECK (status IN ('pending', 'approved', 'denied')),
                                       decided_by          uuid REFERENCES users(id),
                                       decided_at          timestamptz,
                                       decision_comment    text,
                                       created_at          timestamptz NOT NULL DEFAULT now()
);

-- A holiday can have only one pending cancellation. After a denial the employee can ask again.
CREATE UNIQUE INDEX one_pending_cancellation_per_holiday
    ON cancellation_requests (holiday_request_id) WHERE status = 'pending';

-- An employee's request to move unused holiday to the next holiday period.
-- Accounting decides. Only the request is stored here; the balance is not changed by this table.
CREATE TABLE transfer_requests (
                                   id               uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                   requested_by     uuid NOT NULL REFERENCES users(id),
                                   account          text NOT NULL CHECK (account IN ('weeks_1_5', 'week_6')),
                                   hours            numeric(6,2) NOT NULL CHECK (hours > 0),
                                   expires_on       date NOT NULL,
                                   status           text NOT NULL DEFAULT 'pending'
                                       CHECK (status IN ('pending', 'approved', 'denied')),
                                   decided_by       uuid REFERENCES users(id),
                                   decided_at       timestamptz,
                                   decision_comment text,
                                   created_at       timestamptz NOT NULL DEFAULT now()
);

-- An employee can have only one pending transfer request per account. After a decision they can ask again.
CREATE UNIQUE INDEX one_pending_transfer_per_account
    ON transfer_requests (requested_by, account) WHERE status = 'pending';

CREATE TABLE public_holidays (
                                 id    uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                 date  date NOT NULL UNIQUE,
                                 name  text NOT NULL,
                                 kind  text NOT NULL DEFAULT 'public' CHECK (kind IN ('public', 'company'))
);

CREATE TABLE work_schedules (
                                id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                user_id     uuid NOT NULL REFERENCES users(id),
                                valid_from  date NOT NULL,
                                mon_from    time,
                                mon_to      time,
                                tue_from    time,
                                tue_to      time,
                                wed_from    time,
                                wed_to      time,
                                thu_from    time,
                                thu_to      time,
                                fri_from    time,
                                fri_to      time,
                                created_at  timestamptz NOT NULL DEFAULT now(),
                                UNIQUE (user_id, valid_from),
                                CHECK ((mon_from IS NULL) = (mon_to IS NULL) AND (mon_from IS NULL OR mon_to > mon_from)),
                                CHECK ((tue_from IS NULL) = (tue_to IS NULL) AND (tue_from IS NULL OR tue_to > tue_from)),
                                CHECK ((wed_from IS NULL) = (wed_to IS NULL) AND (wed_from IS NULL OR wed_to > wed_from)),
                                CHECK ((thu_from IS NULL) = (thu_to IS NULL) AND (thu_from IS NULL OR thu_to > thu_from)),
                                CHECK ((fri_from IS NULL) = (fri_to IS NULL) AND (fri_from IS NULL OR fri_to > fri_from))
);

-- Holiday rules: one row per value of a rule, valid from a date.
-- A new value is added as a new row, so old values (and old balances) never change.
CREATE TABLE holiday_rules (
                               id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                               key         text NOT NULL,
                               value       numeric(10,3) NOT NULL CHECK (value >= 0),
                               valid_from  date NOT NULL,
                               created_at  timestamptz NOT NULL DEFAULT now(),
                               UNIQUE (key, valid_from)
);

-- Business Esbjerg's rules since the Holiday Act of 1 September 2020
INSERT INTO holiday_rules (key, value, valid_from)
VALUES ('weeks_1_5_days_per_month', 2.08, '2020-09-01'),
       ('week_6_hours_per_month', 3.083, '2020-09-01'),
       ('full_time_weekly_hours', 37, '2020-09-01'),
       ('main_holiday_days', 15, '2020-09-01'),
       ('notice_months_main_holiday', 3, '2020-09-01'),
       ('notice_months_other_holiday', 1, '2020-09-01'),
       ('max_debt_days', 5, '2020-09-01'),
       ('max_transfer_days', 0, '2020-09-01'),
       ('weeks_1_5_earning_start_month', 9, '2020-09-01'),
       ('weeks_1_5_usage_months', 16, '2020-09-01'),
       ('week_6_earning_start_month', 1, '2020-09-01'),
       ('week_6_usage_delay_months', 4, '2020-09-01'),
       ('week_6_usage_months', 12, '2020-09-01'),
       ('main_holiday_start_month', 5, '2020-09-01'),
       ('main_holiday_end_month', 9, '2020-09-01'),
       ('weeks_1_5_transfer_deadline_month', 12, '2020-09-01'),
       ('week_6_transfer_deadline_month', 9, '2020-09-01');