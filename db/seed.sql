-- Test users (fixed ids so the code can use them until auth is ready)
INSERT INTO users (id, email, password_hash, full_name, role, employment_start)
VALUES ('11111111-1111-1111-1111-111111111111', 'employee@test.dk', 'AQAAAAIAAYagAAAAEMRCtKSrf/JIxmCtV3ZuT6PGgFGW4pE8nS8M85+MFVT143mXHtQqSkZeehGsZo4CYQ==', 'Emma Employee', 'employee',
        '2024-01-01'),
       ('22222222-2222-2222-2222-222222222222', 'accounting@test.dk', 'AQAAAAIAAYagAAAAEMRCtKSrf/JIxmCtV3ZuT6PGgFGW4pE8nS8M85+MFVT143mXHtQqSkZeehGsZo4CYQ==', 'Anders Accounting', 'accounting',
        '2020-01-01');

-- Test requests for the employee
INSERT INTO holiday_requests (user_id, account, from_date, to_date, hours, status)
VALUES ('11111111-1111-1111-1111-111111111111', 'weeks_1_5', '2026-07-06', '2026-07-17', 74.0, 'approved'),
       ('11111111-1111-1111-1111-111111111111', 'weeks_1_5', '2026-12-28', '2026-12-30', 22.5, 'pending'),
       ('11111111-1111-1111-1111-111111111111', 'week_6', '2027-02-15', '2027-02-17', 22.5, 'denied');