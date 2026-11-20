-- Test users (fixed ids so the code can use them until auth is ready)
INSERT INTO users (id, email, password_hash, full_name, role, employment_start)
VALUES ('11111111-1111-1111-1111-111111111111', 'employee@test.dk', 'AQAAAAIAAYagAAAAEMRCtKSrf/JIxmCtV3ZuT6PGgFGW4pE8nS8M85+MFVT143mXHtQqSkZeehGsZo4CYQ==', 'Emma Employee', 'employee',
        '2024-01-01'),
       ('22222222-2222-2222-2222-222222222222', 'accounting@test.dk', 'AQAAAAIAAYagAAAAEMRCtKSrf/JIxmCtV3ZuT6PGgFGW4pE8nS8M85+MFVT143mXHtQqSkZeehGsZo4CYQ==', 'Anders Accounting', 'accounting',
        '2020-01-01'),
       ('33333333-3333-3333-3333-333333333333', 'owner@test.dk', 'AQAAAAIAAYagAAAAEMRCtKSrf/JIxmCtV3ZuT6PGgFGW4pE8nS8M85+MFVT143mXHtQqSkZeehGsZo4CYQ==', 'Olivia Owner', 'system_owner',
        '2020-01-01');

-- Test requests for the employee
-- The approved and denied requests have been decided by the accounting user, with different dates
-- so the Handled list has a visible sort order (newest decision first).
INSERT INTO holiday_requests (user_id, account, from_date, to_date, hours, status, created_at, decided_by, decided_at, decision_comment)
VALUES ('11111111-1111-1111-1111-111111111111', 'weeks_1_5', '2026-07-06', '2026-07-17', 74.0, 'approved',
        '2026-06-01 09:00:00+00', '22222222-2222-2222-2222-222222222222', '2026-06-02 10:30:00+00', NULL),
       ('11111111-1111-1111-1111-111111111111', 'weeks_1_5', '2026-12-28', '2026-12-30', 22.5, 'pending',
        DEFAULT, NULL, NULL, NULL),
       ('11111111-1111-1111-1111-111111111111', 'week_6', '2027-02-15', '2027-02-17', 22.5, 'denied',
        '2026-11-03 14:00:00+00', '22222222-2222-2222-2222-222222222222', '2026-11-05 11:15:00+00',
        'Too many people are on holiday that week.');

-- Work schedules: one period per row, a new period starts on valid_from.
-- Full-time = 37 hours a week = 7.4 hours a day (08:00-15:24).
-- Emma goes part-time from 2027-01-01, so her history shows two periods.
INSERT INTO work_schedules (user_id, valid_from, mon_from, mon_to, tue_from, tue_to, wed_from, wed_to, thu_from, thu_to, fri_from, fri_to)
VALUES ('11111111-1111-1111-1111-111111111111', '2024-01-01', '08:00', '15:24', '08:00', '15:24', '08:00', '15:24', '08:00', '15:24', '08:00', '15:24'),
       ('11111111-1111-1111-1111-111111111111', '2027-01-01', '08:00', '12:00', '08:00', '12:00', '08:00', '12:00', '08:00', '12:00', '08:00', '12:00'),
       ('22222222-2222-2222-2222-222222222222', '2020-01-01', '08:00', '15:24', '08:00', '15:24', '08:00', '15:24', '08:00', '15:24', '08:00', '15:24');