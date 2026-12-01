-- Hotel CRM: sample data (SQLite), loaded right after schema.sql.
--
-- DatabaseInitializer (HotelCRM.DAL) runs schema.sql and this file in one transaction with
-- PRAGMA defer_foreign_keys = ON, so a row may point to a row of the other block that is inserted
-- later. Sample text is in Vietnamese. Password hashes come from: dotnet run tools/HashPassword.cs
--
-- Each member writes only in their own block (CLAUDE.md, "Phân công").

-- ===== [TV1] departments, employees, tickets, ticket_logs, survey_criteria, surveys, survey_answers =====
-- P2: departments, one account per role (plus two agents for TC1-14) and the five BM3 criteria.
-- Ids are written out so that TV2's rows (bookings.CreatedById, ...) can point to a known employee.
-- Tickets, logs and surveys come in P3. Passwords are listed in README.md.

INSERT INTO departments (Id, Code, Name) VALUES
    (1, 'GUEST', 'Quan hệ khách hàng'),
    (2, 'HOUSE', 'Buồng phòng'),
    (3, 'ENG',   'Kỹ thuật');

INSERT INTO employees (Id, Username, PasswordHash, Salt, FullName, Phone, Email, Role, DepartmentId, IsActive) VALUES
    -- Admin@123
    (1, 'admin',  'UtwMU0PRTz2u1G3EOtBIFUCS7r7tBGeQzfH56Dn7ko8=', 'xbJ00x+u5sDswOihzmhF3A==',
        'Phạm Quốc Huy',  '0901000001', 'admin@hotel.example',  'Administrator', 1, 1),
    -- QuanLy@123
    (2, 'quanly', 'SFAI8HTJqlgmQQYzsXbMdRcooN/v0uQQ3QiSjGitdOc=', 'vP+ozCkmkiyduhjccXBD9w==',
        'Trần Thị Mai',   '0901000002', 'quanly@hotel.example', 'Manager',       1, 1),
    -- LeTan@123
    (3, 'letan',  'A0kJrf8ghdPu7G6S0uZ9NCxrWQVz1N3W/YvoyL/uAoc=', 'TyTjnRU93B/UqxMhUX2Dtw==',
        'Hoàng Thu Hà',   '0901000003', 'letan@hotel.example',  'Receptionist',  1, 1),
    -- An@12345
    (4, 'an',     'n3eEVwM0GXsRqXrtDxEvuNoftz811+ELcFo6SddhFp4=', 'mnVSz38BOjowRlARfYM32A==',
        'Nguyễn Văn An',  '0901000004', 'an@hotel.example',     'Agent',         1, 1),
    -- Binh@123
    (5, 'binh',   'maAL8r5zL7Y2SvknFJzyZlIEo7qjXhed0B4gJ+WH8Uc=', 'yzIDY/kwUleh95m4edDHXQ==',
        'Trần Văn Bình',  '0901000005', 'binh@hotel.example',   'Agent',         2, 1);

INSERT INTO survey_criteria (Id, Name, IsActive) VALUES
    (1, 'Sạch sẽ', 1),
    (2, 'Thái độ phục vụ', 1),
    (3, 'Tiện nghi phòng', 1),
    (4, 'Ăn uống', 1),
    (5, 'Giá trị so với giá tiền', 1);

-- ===== [TV2] customers, interactions, room_types, rooms, bookings, point_transactions, rewards,
--             reward_redemptions, campaigns, campaign_targets =====
