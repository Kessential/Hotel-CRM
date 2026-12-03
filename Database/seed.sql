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
-- 30 customers, 20 rooms, 67 bookings and their point ledger, from March to November 2026 with the stays in progress
-- and the bookings ahead on 03/12/2026. The old stays (March-June) let three customers reach VIP and give the LAPSED
-- segment someone to find. Fixed Ids for TV1's rows are listed in the PR of this block.

-- Deluxe đôi cost 1,150,000 until 31/10/2026 and 1,250,000 from 01/11: bookings made before the change keep the old
-- RatePerNight (historical copy, 06-erd.md section 6), so R3/R5 must sum RatePerNight, not the current price.
INSERT INTO room_types (Id, Name, PricePerNight, Capacity) VALUES
    (1, 'Tiêu chuẩn', 800000, 2),
    (2, 'Deluxe đôi', 1250000, 2),
    (3, 'Gia đình', 2500000, 4),
    (4, 'Suite', 5000000, 2);

-- 20 rooms: 201-206 Tiêu chuẩn, 301-306 Deluxe đôi, 401-405 Gia đình, 501-503 Suite. Room 305 is kept free from
-- 03/12/2026 on for the demo (03-use-case.md section 6.2, step 2).
INSERT INTO rooms (Id, Number, Floor, RoomTypeId) VALUES
    (1, '201', 2, 1),
    (2, '202', 2, 1),
    (3, '203', 2, 1),
    (4, '204', 2, 1),
    (5, '205', 2, 1),
    (6, '206', 2, 1),
    (7, '301', 3, 2),
    (8, '302', 3, 2),
    (9, '303', 3, 2),
    (10, '304', 3, 2),
    (11, '305', 3, 2),
    (12, '306', 3, 2),
    (13, '401', 4, 3),
    (14, '402', 4, 3),
    (15, '403', 4, 3),
    (16, '404', 4, 3),
    (17, '405', 4, 3),
    (18, '501', 5, 4),
    (19, '502', 5, 4),
    (20, '503', 5, 4);

-- 30 customers, all four tiers: VIP 1-3, Gold 4, 5, 10, 11, 13, Silver 6, 8, 14-19, Standard the rest.
-- Tier equals the tier reached by the Stay rows of point_transactions below (Q9; tiers are never lowered).
-- 12 Nguyễn Văn An: Standard, 900 points (demo, 03 section 6.2). 23 Kiều Thị Thảo: Standard, 900 points and staying
-- 2 nights x 2,500,000 in 402 (TC2-11: check-out gives +500 and Silver). 6, 7, 8, 9 last stayed in May 2026 for the
-- LAPSED segment (180 days): 9 checked out 20/05, 179 days before 15/11, so she is just outside it.
-- MarketingConsent = 0: 7, 10, 26, 28, 30. Born in October: 5, 14, 17, 20, 25, 26, 29; in December: 3, 15, 21, 27, 28.
INSERT INTO customers (Id, FullName, Phone, Email, IdentityNumber, Nationality, DateOfBirth, MarketingConsent, Tier, Notes, CreatedAt) VALUES
    (1, 'Trần Quốc Bảo', '0903412785', 'bao.tranquoc@gmail.com', '001085012345', 'Việt Nam', '1985-02-14', 1, 'VIP', 'Khách doanh nghiệp, xuất hóa đơn công ty.', '2026-03-02 09:10:00'),
    (2, 'Kim Min-jun', '0918236547', 'minjun.kim@naver.com', 'M48213765', 'Hàn Quốc', '1979-07-22', 1, 'VIP', 'Thích phòng tầng cao, yên tĩnh.', '2026-03-10 15:40:00'),
    (3, 'Phạm Thị Hồng Nhung', '0987654120', 'nhung.pham@yahoo.com', '031190004521', 'Việt Nam', '1990-12-08', 1, 'VIP', '', '2026-03-18 10:25:00'),
    (4, 'Đỗ Minh Khang', '0934781256', 'khang.dominh@gmail.com', '001088017733', 'Việt Nam', '1988-05-30', 1, 'Gold', '', '2026-04-03 08:50:00'),
    (5, 'Lê Thị Thu Trang', '0369125478', 'trang.lethu@gmail.com', '036192008812', 'Việt Nam', '1992-10-17', 1, 'Gold', 'Dị ứng hải sản.', '2026-04-12 16:05:00'),
    (6, 'Hoàng Đức Long', '0912873364', 'long.hoangduc@outlook.com', '024087003390', 'Việt Nam', '1987-03-03', 1, 'Silver', '', '2026-03-30 08:06:00'),
    (7, 'Ngô Thanh Hương', '0976318842', 'huong.ngothanh@gmail.com', '038195002267', 'Việt Nam', '1995-08-11', 0, 'Standard', '', '2026-04-25 14:15:00'),
    (8, 'Takahashi Yuki', '0901927735', 'yuki.takahashi@docomo.ne.jp', 'TZ1029384', 'Nhật Bản', '1983-01-26', 1, 'Silver', 'Cần thực đơn không cay.', '2026-04-22 08:08:00'),
    (9, 'Vũ Thị Lan', '0388461290', 'lan.vuthi@gmail.com', '034193006618', 'Việt Nam', '1993-06-19', 1, 'Standard', '', '2026-05-08 08:09:00'),
    (10, 'Bùi Văn Tùng', '0945219873', 'tung.buivan@gmail.com', '001089009944', 'Việt Nam', '1989-04-02', 0, 'Gold', 'Không muốn nhận tin khuyến mãi.', '2026-08-24 08:10:00'),
    (11, 'Đặng Thu Phương', '0353987164', 'phuong.dangthu@gmail.com', '025194001176', 'Việt Nam', '1994-09-09', 1, 'Gold', '', '2026-09-12 08:11:00'),
    (12, 'Nguyễn Văn An', '0912456738', 'an.nguyenvan@gmail.com', '001091004488', 'Việt Nam', '1991-03-15', 1, 'Standard', '', '2026-08-31 08:12:00'),
    (13, 'Phan Quang Huy', '0868142537', 'huy.phanquang@gmail.com', '040086005521', 'Việt Nam', '1986-11-27', 1, 'Gold', '', '2026-09-01 08:13:00'),
    (14, 'Trịnh Bảo Ngọc', '0336572819', 'ngoc.trinhbao@gmail.com', '001196007733', 'Việt Nam', '1996-10-05', 1, 'Silver', '', '2026-09-05 08:14:00'),
    (15, 'Mai Xuân Trường', '0983561472', 'truong.maixuan@gmail.com', '037084002299', 'Việt Nam', '1984-12-22', 1, 'Silver', '', '2026-09-08 08:15:00'),
    (16, 'Emma Laurent', '0705893214', 'emma.laurent@orange.fr', '19FH23451', 'Pháp', '1990-04-18', 1, 'Silver', 'Nói tiếng Anh, tiếng Pháp.', '2026-09-10 08:16:00'),
    (17, 'Lý Gia Hân', '0772348165', 'han.lygia@gmail.com', '079197004410', 'Việt Nam', '1997-10-29', 1, 'Silver', '', '2026-09-24 11:15:00'),
    (18, 'Cao Thị Mỹ Linh', '0396724158', 'linh.caothimy@gmail.com', '044192003356', 'Việt Nam', '1992-02-07', 1, 'Silver', '', '2026-09-16 08:18:00'),
    (19, 'Đinh Công Thành', '0915638247', 'thanh.dinhcong@gmail.com', '027083008821', 'Việt Nam', '1983-07-01', 1, 'Silver', '', '2026-09-30 08:19:00'),
    (20, 'Tạ Minh Châu', '0327845196', 'chau.taminh@gmail.com', '001199006645', 'Việt Nam', '1999-10-12', 1, 'Standard', '', '2026-09-22 10:05:00'),
    (21, 'Hồ Ngọc Diệp', '0789156342', 'diep.hongoc@gmail.com', '082195007790', 'Việt Nam', '1995-12-03', 1, 'Standard', '', '2026-09-26 08:21:00'),
    (22, 'Lương Văn Phúc', '0904736518', 'phuc.luongvan@gmail.com', '035080001234', 'Việt Nam', '1980-05-25', 1, 'Standard', '', '2026-10-05 08:22:00'),
    (23, 'Kiều Thị Thảo', '0347215896', 'thao.kieuthi@gmail.com', '001190002468', 'Việt Nam', '1990-08-30', 1, 'Standard', '', '2026-10-10 08:23:00'),
    (24, 'John Miller', '0763982145', 'john.miller@gmail.com', '567812349', 'Mỹ', NULL, 1, 'Standard', '', '2026-10-24 19:10:00'),
    (25, 'Phùng Anh Tuấn', '0979254613', 'tuan.phunganh@gmail.com', '001093003579', 'Việt Nam', '1993-10-21', 1, 'Standard', '', '2026-09-20 11:25:00'),
    (26, 'Dương Thị Kim Oanh', '0384617925', 'oanh.duongkim@gmail.com', '036196005577', 'Việt Nam', '1996-10-08', 0, 'Standard', '', '2026-11-08 08:26:00'),
    (27, 'Châu Gia Bảo', '0938451267', 'bao.chaugia@gmail.com', '079098001122', 'Việt Nam', '1998-12-15', 1, 'Standard', '', '2026-11-20 08:27:00'),
    (28, 'Võ Thị Thanh Tâm', '0817364952', 'tam.vothanh@gmail.com', '052188004466', 'Việt Nam', '1988-12-30', 0, 'Standard', '', '2026-11-22 08:28:00'),
    (29, 'Nguyễn Hữu Nghĩa', '0865137942', 'nghia.nguyenhuu@gmail.com', '001094007788', 'Việt Nam', '1994-10-31', 1, 'Standard', '', '2026-09-27 14:30:00'),
    (30, 'Lâm Quỳnh Như', '0702649381', 'nhu.lamquynh@gmail.com', '079300009900', 'Việt Nam', NULL, 0, 'Standard', '', '2026-11-12 08:30:00');

-- Ids follow CreatedAt. All four statuses: 53 CheckedOut, 5 CheckedIn (rooms 201, 302, 401, 402, 503), 5 Reserved,
-- 4 Cancelled. No two non-cancelled bookings of a room overlap (Q8). Check-in 14:00-16:59, check-out before 12:00.
INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status, CreatedById, CreatedAt, CheckedInAt, CheckedOutAt) VALUES
    (1, 1, 18, '2026-04-06', '2026-04-10', 5000000, 'CheckedOut', 3, '2026-03-25 11:13:00', '2026-04-06 15:07:00', '2026-04-10 11:11:00'),
    (2, 6, 15, '2026-04-08', '2026-04-11', 2500000, 'CheckedOut', 3, '2026-03-30 12:26:00', '2026-04-08 16:14:00', '2026-04-11 10:22:00'),
    (3, 2, 19, '2026-04-13', '2026-04-18', 5000000, 'CheckedOut', 3, '2026-04-01 13:39:00', '2026-04-13 14:21:00', '2026-04-18 11:33:00'),
    (4, 3, 20, '2026-04-20', '2026-04-23', 5000000, 'CheckedOut', 3, '2026-04-09 14:52:00', '2026-04-20 15:28:00', '2026-04-23 10:44:00'),
    (5, 4, 13, '2026-04-27', '2026-04-30', 2500000, 'CheckedOut', 3, '2026-04-15 15:05:00', '2026-04-27 16:35:00', '2026-04-30 11:55:00'),
    (6, 5, 14, '2026-05-04', '2026-05-08', 2500000, 'CheckedOut', 3, '2026-04-22 16:18:00', '2026-05-04 14:42:00', '2026-05-08 10:06:00'),
    (7, 8, 19, '2026-05-01', '2026-05-04', 5000000, 'CheckedOut', 3, '2026-04-22 10:31:00', '2026-05-01 15:49:00', '2026-05-04 11:17:00'),
    (8, 7, 8, '2026-05-04', '2026-05-07', 1150000, 'CheckedOut', 3, '2026-04-26 11:44:00', '2026-05-04 16:56:00', '2026-05-07 10:28:00'),
    (9, 1, 18, '2026-05-11', '2026-05-16', 5000000, 'CheckedOut', 3, '2026-04-28 12:57:00', '2026-05-11 14:03:00', '2026-05-16 11:39:00'),
    (10, 6, 16, '2026-05-14', '2026-05-16', 2500000, 'CheckedOut', 3, '2026-05-05 13:10:00', '2026-05-14 15:10:00', '2026-05-16 10:50:00'),
    (11, 9, 1, '2026-05-18', '2026-05-20', 800000, 'CheckedOut', 3, '2026-05-08 14:23:00', '2026-05-18 16:17:00', '2026-05-20 11:01:00'),
    (12, 2, 19, '2026-06-08', '2026-06-14', 5000000, 'CheckedOut', 3, '2026-05-27 15:36:00', '2026-06-08 14:24:00', '2026-06-14 10:12:00'),
    (13, 3, 20, '2026-06-15', '2026-06-21', 5000000, 'CheckedOut', 3, '2026-06-03 16:49:00', '2026-06-15 15:31:00', '2026-06-21 11:23:00'),
    (14, 10, 16, '2026-09-04', '2026-09-08', 2500000, 'CheckedOut', 3, '2026-08-24 10:02:00', '2026-09-04 16:38:00', '2026-09-08 10:34:00'),
    (15, 1, 19, '2026-09-07', '2026-09-13', 5000000, 'CheckedOut', 3, '2026-08-26 11:15:00', '2026-09-07 14:45:00', '2026-09-13 11:45:00'),
    (16, 12, 2, '2026-09-09', '2026-09-14', 800000, 'CheckedOut', 3, '2026-08-31 12:28:00', '2026-09-09 15:52:00', '2026-09-14 10:56:00'),
    (17, 13, 17, '2026-09-12', '2026-09-18', 2500000, 'CheckedOut', 3, '2026-09-01 13:41:00', '2026-09-12 16:59:00', '2026-09-18 11:07:00'),
    (18, 2, 18, '2026-09-14', '2026-09-19', 5000000, 'CheckedOut', 3, '2026-09-02 14:54:00', '2026-09-14 14:06:00', '2026-09-19 10:18:00'),
    (19, 14, 7, '2026-09-15', '2026-09-18', 1150000, 'CheckedOut', 3, '2026-09-05 15:07:00', '2026-09-15 15:13:00', '2026-09-18 11:29:00'),
    (20, 15, 14, '2026-09-18', '2026-09-23', 2500000, 'CheckedOut', 3, '2026-09-08 16:20:00', '2026-09-18 16:20:00', '2026-09-23 10:40:00'),
    (21, 3, 18, '2026-09-21', '2026-09-26', 5000000, 'CheckedOut', 3, '2026-09-10 10:33:00', '2026-09-21 14:27:00', '2026-09-26 11:51:00'),
    (22, 16, 10, '2026-09-22', '2026-09-29', 1150000, 'CheckedOut', 3, '2026-09-10 11:46:00', '2026-09-22 15:34:00', '2026-09-29 10:02:00'),
    (23, 11, 19, '2026-09-25', '2026-09-30', 5000000, 'CheckedOut', 3, '2026-09-12 12:59:00', '2026-09-25 16:41:00', '2026-09-30 11:13:00'),
    (24, 18, 3, '2026-09-29', '2026-10-02', 800000, 'CheckedOut', 3, '2026-09-16 13:12:00', '2026-09-29 14:48:00', '2026-10-02 10:24:00'),
    (25, 4, 20, '2026-09-28', '2026-10-03', 5000000, 'CheckedOut', 3, '2026-09-17 14:25:00', '2026-09-28 15:55:00', '2026-10-03 11:35:00'),
    (26, 13, 4, '2026-10-09', '2026-10-10', 800000, 'Cancelled', 3, '2026-09-20 15:38:00', NULL, NULL),
    (27, 13, 19, '2026-10-01', '2026-10-06', 5000000, 'CheckedOut', 3, '2026-09-22 16:51:00', '2026-10-01 14:09:00', '2026-10-06 11:57:00'),
    (28, 1, 18, '2026-10-05', '2026-10-11', 5000000, 'CheckedOut', 3, '2026-09-24 10:04:00', '2026-10-05 15:16:00', '2026-10-11 10:08:00'),
    (29, 21, 11, '2026-10-10', '2026-10-12', 1150000, 'CheckedOut', 3, '2026-09-26 11:17:00', '2026-10-10 16:23:00', '2026-10-12 11:19:00'),
    (30, 5, 20, '2026-10-04', '2026-10-09', 5000000, 'CheckedOut', 3, '2026-09-29 12:30:00', '2026-10-04 14:30:00', '2026-10-09 10:30:00'),
    (31, 19, 17, '2026-10-14', '2026-10-19', 2500000, 'CheckedOut', 3, '2026-09-30 13:43:00', '2026-10-14 15:37:00', '2026-10-19 11:41:00'),
    (32, 20, 4, '2026-10-02', '2026-10-04', 800000, 'CheckedOut', 3, '2026-09-30 14:56:00', '2026-10-02 16:44:00', '2026-10-04 10:52:00'),
    (33, 3, 19, '2026-10-12', '2026-10-18', 5000000, 'CheckedOut', 3, '2026-10-01 15:09:00', '2026-10-12 14:51:00', '2026-10-18 11:03:00'),
    (34, 17, 15, '2026-10-08', '2026-10-12', 2500000, 'CheckedOut', 3, '2026-10-01 16:22:00', '2026-10-08 15:58:00', '2026-10-12 10:14:00'),
    (35, 22, 12, '2026-10-16', '2026-10-19', 1150000, 'CheckedOut', 3, '2026-10-05 10:35:00', '2026-10-16 16:05:00', '2026-10-19 11:25:00'),
    (36, 2, 20, '2026-10-19', '2026-10-23', 5000000, 'CheckedOut', 3, '2026-10-08 11:48:00', '2026-10-19 14:12:00', '2026-10-23 10:36:00'),
    (37, 14, 13, '2026-10-20', '2026-10-23', 2500000, 'CheckedOut', 3, '2026-10-10 12:01:00', '2026-10-20 15:19:00', '2026-10-23 11:47:00'),
    (38, 23, 16, '2026-10-22', '2026-10-24', 2500000, 'CheckedOut', 3, '2026-10-10 13:14:00', '2026-10-22 16:26:00', '2026-10-24 10:58:00'),
    (39, 10, 20, '2026-10-26', '2026-10-30', 5000000, 'CheckedOut', 3, '2026-10-14 14:27:00', '2026-10-26 14:33:00', '2026-10-30 11:09:00'),
    (40, 18, 16, '2026-10-28', '2026-11-01', 2500000, 'CheckedOut', 3, '2026-10-17 15:40:00', '2026-10-28 15:40:00', '2026-11-01 10:20:00'),
    (41, 3, 19, '2026-10-26', '2026-10-28', 5000000, 'Cancelled', 3, '2026-10-19 16:53:00', NULL, NULL),
    (42, 11, 20, '2026-11-02', '2026-11-07', 5000000, 'CheckedOut', 3, '2026-10-21 10:06:00', '2026-11-02 14:54:00', '2026-11-07 10:42:00'),
    (43, 2, 19, '2026-11-02', '2026-11-05', 5000000, 'CheckedOut', 3, '2026-10-22 11:19:00', '2026-11-02 15:01:00', '2026-11-05 11:53:00'),
    (44, 25, 6, '2026-11-01', '2026-11-03', 800000, 'CheckedOut', 3, '2026-10-25 12:32:00', '2026-11-01 16:08:00', '2026-11-03 10:04:00'),
    (45, 12, 9, '2026-11-04', '2026-11-08', 1250000, 'CheckedOut', 3, '2026-11-01 13:45:00', '2026-11-04 14:15:00', '2026-11-08 11:15:00'),
    (46, 13, 17, '2026-11-07', '2026-11-09', 2500000, 'CheckedOut', 3, '2026-11-01 14:58:00', '2026-11-07 15:22:00', '2026-11-09 10:26:00'),
    (47, 24, 11, '2026-11-05', '2026-11-08', 1250000, 'CheckedOut', 3, '2026-11-01 15:11:00', '2026-11-05 16:29:00', '2026-11-08 11:37:00'),
    (48, 1, 20, '2026-11-09', '2026-11-11', 5000000, 'CheckedOut', 3, '2026-11-02 16:24:00', '2026-11-09 14:36:00', '2026-11-11 10:48:00'),
    (49, 16, 10, '2026-11-11', '2026-11-13', 1250000, 'CheckedOut', 3, '2026-11-03 10:37:00', '2026-11-11 15:43:00', '2026-11-13 11:59:00'),
    (50, 23, 3, '2026-11-12', '2026-11-17', 800000, 'CheckedOut', 3, '2026-11-03 11:50:00', '2026-11-12 16:50:00', '2026-11-17 10:10:00'),
    (51, 3, 18, '2026-11-14', '2026-11-17', 5000000, 'CheckedOut', 3, '2026-11-04 12:03:00', '2026-11-14 14:57:00', '2026-11-17 11:21:00'),
    (52, 4, 14, '2026-11-16', '2026-11-22', 2500000, 'CheckedOut', 3, '2026-11-05 13:16:00', '2026-11-16 15:04:00', '2026-11-22 10:32:00'),
    (53, 26, 7, '2026-11-18', '2026-11-20', 1250000, 'CheckedOut', 3, '2026-11-08 14:29:00', '2026-11-18 16:11:00', '2026-11-20 11:43:00'),
    (54, 21, 11, '2026-11-20', '2026-11-22', 1250000, 'Cancelled', 3, '2026-11-09 15:42:00', NULL, NULL),
    (55, 5, 15, '2026-11-20', '2026-11-24', 2500000, 'CheckedOut', 3, '2026-11-10 16:55:00', '2026-11-20 15:25:00', '2026-11-24 11:05:00'),
    (56, 10, 16, '2026-11-23', '2026-11-29', 2500000, 'CheckedOut', 3, '2026-11-12 10:08:00', '2026-11-23 16:32:00', '2026-11-29 10:16:00'),
    (57, 30, 9, '2026-11-25', '2026-11-28', 1250000, 'Cancelled', 3, '2026-11-12 11:21:00', NULL, NULL),
    (58, 2, 20, '2026-11-30', '2026-12-07', 5000000, 'CheckedIn', 3, '2026-11-18 12:34:00', '2026-11-30 15:46:00', NULL),
    (59, 27, 8, '2026-12-01', '2026-12-05', 1250000, 'CheckedIn', 3, '2026-11-20 13:47:00', '2026-12-01 16:53:00', NULL),
    (60, 1, 18, '2026-12-20', '2026-12-23', 5000000, 'Reserved', 3, '2026-11-21 14:00:00', NULL, NULL),
    (61, 28, 2, '2026-12-18', '2026-12-21', 800000, 'Reserved', 3, '2026-11-22 15:13:00', NULL, NULL),
    (62, 25, 1, '2026-11-30', '2026-12-06', 800000, 'CheckedIn', 3, '2026-11-23 16:26:00', '2026-11-30 16:14:00', NULL),
    (63, 18, 13, '2026-12-02', '2026-12-06', 2500000, 'CheckedIn', 3, '2026-11-24 10:39:00', '2026-12-02 14:21:00', NULL),
    (64, 23, 14, '2026-12-02', '2026-12-04', 2500000, 'CheckedIn', 3, '2026-11-25 11:52:00', '2026-12-02 15:28:00', NULL),
    (65, 16, 10, '2027-01-02', '2027-01-06', 1250000, 'Reserved', 3, '2026-11-26 12:05:00', NULL, NULL),
    (66, 5, 15, '2026-12-28', '2026-12-31', 2500000, 'Reserved', 3, '2026-11-27 13:18:00', NULL, NULL),
    (67, 22, 12, '2026-12-24', '2026-12-26', 1250000, 'Reserved', 3, '2026-11-28 14:31:00', NULL, NULL);

-- Quantity is the stock left after the completed redemptions below. 5 is out of stock (Quantity 0), 7 is no longer
-- offered (IsActive 0). 1 and 2 are the two gifts of the demo (03 section 6.2, step 4).
INSERT INTO rewards (Id, Name, PointsCost, MinTier, Quantity, IsActive) VALUES
    (1, 'Voucher spa', 800, 'Standard', 19, 1),
    (2, 'Đêm phòng miễn phí', 2000, 'Standard', 8, 1),
    (3, 'Bữa tối cho hai người', 1500, 'Silver', 14, 1),
    (4, 'Đưa đón sân bay', 1200, 'Silver', 8, 1),
    (5, 'Nâng hạng phòng lên Suite', 3000, 'Gold', 0, 1),
    (6, 'Gói nghỉ dưỡng cuối tuần', 6000, 'VIP', 4, 1),
    (7, 'Phiếu giặt ủi', 300, 'Standard', 29, 0);

-- 12 redemptions, 2 cancelled (9, 11). Each one had enough points, tier and stock at RedeemedAt (Q10).
INSERT INTO reward_redemptions (Id, CustomerId, RewardId, PointsSpent, RedeemedAt, Status, ProcessedById) VALUES
    (1, 1, 5, 3000, '2026-06-20 10:15:00', 'Completed', 3),
    (2, 2, 5, 3000, '2026-09-20 09:40:00', 'Completed', 3),
    (3, 1, 3, 1500, '2026-10-11 12:05:00', 'Completed', 3),
    (4, 11, 2, 2000, '2026-10-12 15:30:00', 'Completed', 3),
    (5, 15, 1, 800, '2026-10-15 10:20:00', 'Completed', 3),
    (6, 14, 7, 300, '2026-10-25 17:45:00', 'Completed', 3),
    (7, 4, 4, 1200, '2026-10-26 08:30:00', 'Completed', 2),
    (8, 19, 4, 1200, '2026-10-30 14:10:00', 'Completed', 3),
    (9, 13, 3, 1500, '2026-11-10 19:00:00', 'Cancelled', 3),
    (10, 2, 6, 6000, '2026-11-12 11:00:00', 'Completed', 2),
    (11, 16, 1, 800, '2026-11-15 16:40:00', 'Cancelled', 3),
    (12, 3, 2, 2000, '2026-11-19 10:30:00', 'Completed', 3);

-- Ledger in time order. Stay rows: CreatedAt = CheckedOutAt; points = floor(nights x RatePerNight / 10,000 x earn rate
-- of the tier held before that check-out) (Q9). A redemption is -PointsCost; a cancelled one adds +PointsCost with
-- the same RedemptionId. Goodwill rows come with TV1's closed tickets (P3).
INSERT INTO point_transactions (Id, CustomerId, Points, Reason, BookingId, TicketId, RedemptionId, CreatedAt) VALUES
    (1, 1, 2000, 'Stay', 1, NULL, NULL, '2026-04-10 11:11:00'),
    (2, 6, 750, 'Stay', 2, NULL, NULL, '2026-04-11 10:22:00'),
    (3, 2, 2500, 'Stay', 3, NULL, NULL, '2026-04-18 11:33:00'),
    (4, 3, 1500, 'Stay', 4, NULL, NULL, '2026-04-23 10:44:00'),
    (5, 4, 750, 'Stay', 5, NULL, NULL, '2026-04-30 11:55:00'),
    (6, 8, 1500, 'Stay', 7, NULL, NULL, '2026-05-04 11:17:00'),
    (7, 7, 345, 'Stay', 8, NULL, NULL, '2026-05-07 10:28:00'),
    (8, 5, 1000, 'Stay', 6, NULL, NULL, '2026-05-08 10:06:00'),
    (9, 6, 500, 'Stay', 10, NULL, NULL, '2026-05-16 10:50:00'),
    (10, 1, 3000, 'Stay', 9, NULL, NULL, '2026-05-16 11:39:00'),
    (11, 9, 160, 'Stay', 11, NULL, NULL, '2026-05-20 11:01:00'),
    (12, 2, 3600, 'Stay', 12, NULL, NULL, '2026-06-14 10:12:00'),
    (13, 1, -3000, 'Redemption', NULL, NULL, 1, '2026-06-20 10:15:00'),
    (14, 3, 3600, 'Stay', 13, NULL, NULL, '2026-06-21 11:23:00'),
    (15, 10, 1000, 'Stay', 14, NULL, NULL, '2026-09-08 10:34:00'),
    (16, 1, 4500, 'Stay', 15, NULL, NULL, '2026-09-13 11:45:00'),
    (17, 12, 400, 'Stay', 16, NULL, NULL, '2026-09-14 10:56:00'),
    (18, 13, 1500, 'Stay', 17, NULL, NULL, '2026-09-18 11:07:00'),
    (19, 14, 345, 'Stay', 19, NULL, NULL, '2026-09-18 11:29:00'),
    (20, 2, 3750, 'Stay', 18, NULL, NULL, '2026-09-19 10:18:00'),
    (21, 2, -3000, 'Redemption', NULL, NULL, 2, '2026-09-20 09:40:00'),
    (22, 15, 1250, 'Stay', 20, NULL, NULL, '2026-09-23 10:40:00'),
    (23, 3, 3750, 'Stay', 21, NULL, NULL, '2026-09-26 11:51:00'),
    (24, 16, 805, 'Stay', 22, NULL, NULL, '2026-09-29 10:02:00'),
    (25, 11, 2500, 'Stay', 23, NULL, NULL, '2026-09-30 11:13:00'),
    (26, 18, 240, 'Stay', 24, NULL, NULL, '2026-10-02 10:24:00'),
    (27, 4, 2500, 'Stay', 25, NULL, NULL, '2026-10-03 11:35:00'),
    (28, 20, 160, 'Stay', 32, NULL, NULL, '2026-10-04 10:52:00'),
    (29, 13, 3000, 'Stay', 27, NULL, NULL, '2026-10-06 11:57:00'),
    (30, 5, 3000, 'Stay', 30, NULL, NULL, '2026-10-09 10:30:00'),
    (31, 1, 4500, 'Stay', 28, NULL, NULL, '2026-10-11 10:08:00'),
    (32, 1, -1500, 'Redemption', NULL, NULL, 3, '2026-10-11 12:05:00'),
    (33, 17, 1000, 'Stay', 34, NULL, NULL, '2026-10-12 10:14:00'),
    (34, 21, 230, 'Stay', 29, NULL, NULL, '2026-10-12 11:19:00'),
    (35, 11, -2000, 'Redemption', NULL, NULL, 4, '2026-10-12 15:30:00'),
    (36, 15, -800, 'Redemption', NULL, NULL, 5, '2026-10-15 10:20:00'),
    (37, 3, 4500, 'Stay', 33, NULL, NULL, '2026-10-18 11:03:00'),
    (38, 22, 345, 'Stay', 35, NULL, NULL, '2026-10-19 11:25:00'),
    (39, 19, 1250, 'Stay', 31, NULL, NULL, '2026-10-19 11:41:00'),
    (40, 2, 3000, 'Stay', 36, NULL, NULL, '2026-10-23 10:36:00'),
    (41, 14, 750, 'Stay', 37, NULL, NULL, '2026-10-23 11:47:00'),
    (42, 23, 500, 'Stay', 38, NULL, NULL, '2026-10-24 10:58:00'),
    (43, 14, -300, 'Redemption', NULL, NULL, 6, '2026-10-25 17:45:00'),
    (44, 4, -1200, 'Redemption', NULL, NULL, 7, '2026-10-26 08:30:00'),
    (45, 10, 2400, 'Stay', 39, NULL, NULL, '2026-10-30 11:09:00'),
    (46, 19, -1200, 'Redemption', NULL, NULL, 8, '2026-10-30 14:10:00'),
    (47, 18, 1000, 'Stay', 40, NULL, NULL, '2026-11-01 10:20:00'),
    (48, 25, 160, 'Stay', 44, NULL, NULL, '2026-11-03 10:04:00'),
    (49, 2, 2250, 'Stay', 43, NULL, NULL, '2026-11-05 11:53:00'),
    (50, 11, 3000, 'Stay', 42, NULL, NULL, '2026-11-07 10:42:00'),
    (51, 12, 500, 'Stay', 45, NULL, NULL, '2026-11-08 11:15:00'),
    (52, 24, 375, 'Stay', 47, NULL, NULL, '2026-11-08 11:37:00'),
    (53, 13, 600, 'Stay', 46, NULL, NULL, '2026-11-09 10:26:00'),
    (54, 13, -1500, 'Redemption', NULL, NULL, 9, '2026-11-10 19:00:00'),
    (55, 13, 1500, 'Redemption', NULL, NULL, 9, '2026-11-11 09:20:00'),
    (56, 1, 1500, 'Stay', 48, NULL, NULL, '2026-11-11 10:48:00'),
    (57, 2, -6000, 'Redemption', NULL, NULL, 10, '2026-11-12 11:00:00'),
    (58, 16, 250, 'Stay', 49, NULL, NULL, '2026-11-13 11:59:00'),
    (59, 16, -800, 'Redemption', NULL, NULL, 11, '2026-11-15 16:40:00'),
    (60, 16, 800, 'Redemption', NULL, NULL, 11, '2026-11-16 08:50:00'),
    (61, 23, 400, 'Stay', 50, NULL, NULL, '2026-11-17 10:10:00'),
    (62, 3, 2250, 'Stay', 51, NULL, NULL, '2026-11-17 11:21:00'),
    (63, 3, -2000, 'Redemption', NULL, NULL, 12, '2026-11-19 10:30:00'),
    (64, 26, 250, 'Stay', 53, NULL, NULL, '2026-11-20 11:43:00'),
    (65, 4, 1800, 'Stay', 52, NULL, NULL, '2026-11-22 10:32:00'),
    (66, 5, 1200, 'Stay', 55, NULL, NULL, '2026-11-24 11:05:00'),
    (67, 10, 1800, 'Stay', 56, NULL, NULL, '2026-11-29 10:16:00');

-- One FrontDesk row per check-out (L3, written by the receptionist) and 16 rows logged by hand (phone, email, desk).
-- System rows with a TicketId come with TV1's closed tickets (P3).
INSERT INTO interactions (Id, CustomerId, OccurredAt, Channel, Summary, EmployeeId, TicketId) VALUES
    (1, 1, '2026-04-10 11:11:00', 'FrontDesk', 'Trả phòng 501, +2000 điểm, lên hạng Silver.', 3, NULL),
    (2, 6, '2026-04-11 10:22:00', 'FrontDesk', 'Trả phòng 403, +750 điểm.', 3, NULL),
    (3, 2, '2026-04-18 11:33:00', 'FrontDesk', 'Trả phòng 502, +2500 điểm, lên hạng Silver.', 3, NULL),
    (4, 3, '2026-04-23 10:44:00', 'FrontDesk', 'Trả phòng 503, +1500 điểm, lên hạng Silver.', 3, NULL),
    (5, 4, '2026-04-30 11:55:00', 'FrontDesk', 'Trả phòng 401, +750 điểm.', 3, NULL),
    (6, 8, '2026-05-04 11:17:00', 'FrontDesk', 'Trả phòng 502, +1500 điểm, lên hạng Silver.', 3, NULL),
    (7, 8, '2026-05-06 10:00:00', 'Email', 'Gửi thư cảm ơn sau kỳ nghỉ, mời đánh giá dịch vụ.', 5, NULL),
    (8, 7, '2026-05-07 10:28:00', 'FrontDesk', 'Trả phòng 302, +345 điểm.', 3, NULL),
    (9, 5, '2026-05-08 10:06:00', 'FrontDesk', 'Trả phòng 402, +1000 điểm, lên hạng Silver.', 3, NULL),
    (10, 6, '2026-05-16 10:50:00', 'FrontDesk', 'Trả phòng 404, +500 điểm, lên hạng Silver.', 3, NULL),
    (11, 1, '2026-05-16 11:39:00', 'FrontDesk', 'Trả phòng 501, +3000 điểm, lên hạng Gold.', 3, NULL),
    (12, 9, '2026-05-20 11:01:00', 'FrontDesk', 'Trả phòng 201, +160 điểm.', 3, NULL),
    (13, 2, '2026-06-14 10:12:00', 'FrontDesk', 'Trả phòng 502, +3600 điểm, lên hạng Gold.', 3, NULL),
    (14, 3, '2026-06-21 11:23:00', 'FrontDesk', 'Trả phòng 503, +3600 điểm, lên hạng Gold.', 3, NULL),
    (15, 1, '2026-08-25 09:30:00', 'Phone', 'Khách gọi đặt Suite cho chuyến công tác tháng 9, yêu cầu xuất hóa đơn công ty.', 3, NULL),
    (16, 2, '2026-09-01 14:00:00', 'Email', 'Gửi email xác nhận đặt phòng và lịch đưa đón sân bay.', 4, NULL),
    (17, 10, '2026-09-08 10:34:00', 'FrontDesk', 'Trả phòng 404, +1000 điểm, lên hạng Silver.', 3, NULL),
    (18, 16, '2026-09-09 21:05:00', 'Email', 'Trả lời email hỏi về phòng không hút thuốc và bữa sáng chay.', 5, NULL),
    (19, 11, '2026-09-11 16:45:00', 'Phone', 'Khách hỏi giá phòng Suite cuối tháng 9.', 3, NULL),
    (20, 1, '2026-09-13 11:45:00', 'FrontDesk', 'Trả phòng 502, +4500 điểm.', 3, NULL),
    (21, 12, '2026-09-14 10:56:00', 'FrontDesk', 'Trả phòng 202, +400 điểm.', 3, NULL),
    (22, 13, '2026-09-18 11:07:00', 'FrontDesk', 'Trả phòng 405, +1500 điểm, lên hạng Silver.', 3, NULL),
    (23, 14, '2026-09-18 11:29:00', 'FrontDesk', 'Trả phòng 301, +345 điểm.', 3, NULL),
    (24, 2, '2026-09-19 10:18:00', 'FrontDesk', 'Trả phòng 501, +3750 điểm.', 3, NULL),
    (25, 15, '2026-09-23 10:40:00', 'FrontDesk', 'Trả phòng 402, +1250 điểm, lên hạng Silver.', 3, NULL),
    (26, 3, '2026-09-26 11:51:00', 'FrontDesk', 'Trả phòng 501, +3750 điểm.', 3, NULL),
    (27, 5, '2026-09-28 10:10:00', 'Phone', 'Gọi chúc mừng sinh nhật, giới thiệu ưu đãi tháng 10.', 4, NULL),
    (28, 16, '2026-09-29 10:02:00', 'FrontDesk', 'Trả phòng 304, +805 điểm.', 3, NULL),
    (29, 13, '2026-09-30 08:50:00', 'FrontDesk', 'Khách xin nhận phòng sớm 2 giờ, đã sắp xếp.', 3, NULL),
    (30, 11, '2026-09-30 11:13:00', 'FrontDesk', 'Trả phòng 502, +2500 điểm, lên hạng Silver.', 3, NULL),
    (31, 18, '2026-10-02 10:24:00', 'FrontDesk', 'Trả phòng 203, +240 điểm.', 3, NULL),
    (32, 3, '2026-10-02 11:20:00', 'Phone', 'Khách đề nghị bố trí lại phòng 502 như lần trước.', 4, NULL),
    (33, 4, '2026-10-03 11:35:00', 'FrontDesk', 'Trả phòng 503, +2500 điểm, lên hạng Silver.', 3, NULL),
    (34, 20, '2026-10-04 10:52:00', 'FrontDesk', 'Trả phòng 204, +160 điểm.', 3, NULL),
    (35, 13, '2026-10-06 11:57:00', 'FrontDesk', 'Trả phòng 502, +3000 điểm.', 3, NULL),
    (36, 5, '2026-10-09 10:30:00', 'FrontDesk', 'Trả phòng 503, +3000 điểm.', 3, NULL),
    (37, 1, '2026-10-11 10:08:00', 'FrontDesk', 'Trả phòng 501, +4500 điểm.', 3, NULL),
    (38, 17, '2026-10-12 10:14:00', 'FrontDesk', 'Trả phòng 403, +1000 điểm, lên hạng Silver.', 3, NULL),
    (39, 21, '2026-10-12 11:19:00', 'FrontDesk', 'Trả phòng 305, +230 điểm.', 3, NULL),
    (40, 3, '2026-10-18 11:03:00', 'FrontDesk', 'Trả phòng 502, +4500 điểm.', 3, NULL),
    (41, 22, '2026-10-19 11:25:00', 'FrontDesk', 'Trả phòng 306, +345 điểm.', 3, NULL),
    (42, 19, '2026-10-19 11:41:00', 'FrontDesk', 'Trả phòng 405, +1250 điểm, lên hạng Silver.', 3, NULL),
    (43, 2, '2026-10-23 10:36:00', 'FrontDesk', 'Trả phòng 503, +3000 điểm.', 3, NULL),
    (44, 14, '2026-10-23 11:47:00', 'FrontDesk', 'Trả phòng 401, +750 điểm, lên hạng Silver.', 3, NULL),
    (45, 23, '2026-10-24 10:58:00', 'FrontDesk', 'Trả phòng 404, +500 điểm.', 3, NULL),
    (46, 3, '2026-10-24 15:35:00', 'Phone', 'Khách báo hủy đặt phòng ngày 26/10 vì đổi lịch công tác.', 3, NULL),
    (47, 18, '2026-10-27 18:15:00', 'Phone', 'Khách hỏi chính sách mang theo thú cưng.', 4, NULL),
    (48, 10, '2026-10-30 11:09:00', 'FrontDesk', 'Trả phòng 503, +2400 điểm.', 3, NULL),
    (49, 24, '2026-10-30 22:10:00', 'Email', 'Gửi hướng dẫn đường từ sân bay Nội Bài về khách sạn.', 5, NULL),
    (50, 18, '2026-11-01 10:20:00', 'FrontDesk', 'Trả phòng 404, +1000 điểm, lên hạng Silver.', 3, NULL),
    (51, 12, '2026-11-02 10:30:00', 'FrontDesk', 'Khách hỏi cách tích điểm và các quà đổi được.', 3, NULL),
    (52, 25, '2026-11-03 10:04:00', 'FrontDesk', 'Trả phòng 206, +160 điểm.', 3, NULL),
    (53, 2, '2026-11-05 11:53:00', 'FrontDesk', 'Trả phòng 502, +2250 điểm, lên hạng VIP.', 3, NULL),
    (54, 11, '2026-11-07 10:42:00', 'FrontDesk', 'Trả phòng 503, +3000 điểm, lên hạng Gold.', 3, NULL),
    (55, 12, '2026-11-08 11:15:00', 'FrontDesk', 'Trả phòng 303, +500 điểm.', 3, NULL),
    (56, 24, '2026-11-08 11:37:00', 'FrontDesk', 'Trả phòng 305, +375 điểm.', 3, NULL),
    (57, 13, '2026-11-09 10:26:00', 'FrontDesk', 'Trả phòng 405, +600 điểm, lên hạng Gold.', 3, NULL),
    (58, 1, '2026-11-11 10:48:00', 'FrontDesk', 'Trả phòng 503, +1500 điểm, lên hạng VIP.', 3, NULL),
    (59, 16, '2026-11-13 11:59:00', 'FrontDesk', 'Trả phòng 304, +250 điểm, lên hạng Silver.', 3, NULL),
    (60, 21, '2026-11-16 13:25:00', 'Phone', 'Khách báo hủy đặt phòng ngày 20/11.', 3, NULL),
    (61, 23, '2026-11-17 10:10:00', 'FrontDesk', 'Trả phòng 203, +400 điểm.', 3, NULL),
    (62, 3, '2026-11-17 11:21:00', 'FrontDesk', 'Trả phòng 501, +2250 điểm, lên hạng VIP.', 3, NULL),
    (63, 6, '2026-11-18 10:05:00', 'Phone', 'Gọi giới thiệu ưu đãi khách cũ quay lại, khách quan tâm.', 5, NULL),
    (64, 30, '2026-11-20 08:45:00', 'Phone', 'Khách báo hủy đặt phòng ngày 25/11, hẹn dịp khác.', 4, NULL),
    (65, 26, '2026-11-20 11:43:00', 'FrontDesk', 'Trả phòng 301, +250 điểm.', 3, NULL),
    (66, 4, '2026-11-22 10:32:00', 'FrontDesk', 'Trả phòng 402, +1800 điểm, lên hạng Gold.', 3, NULL),
    (67, 23, '2026-11-24 09:40:00', 'Phone', 'Khách đặt phòng Gia đình 2 đêm đầu tháng 12.', 3, NULL),
    (68, 5, '2026-11-24 11:05:00', 'FrontDesk', 'Trả phòng 403, +1200 điểm, lên hạng Gold.', 3, NULL),
    (69, 10, '2026-11-29 10:16:00', 'FrontDesk', 'Trả phòng 404, +1800 điểm, lên hạng Gold.', 3, NULL);

-- 1 ended on 31/10; 2 and 3 run into December. SegmentCode is the Code of an ISegmentStrategy (BIRTHDAY, LAPSED, VIP).
INSERT INTO campaigns (Id, Name, SegmentCode, Offer, StartDate, EndDate, CreatedById, CreatedAt) VALUES
    (1, 'Chúc mừng sinh nhật tháng 10', 'BIRTHDAY', 'Giảm 20% giá phòng và tặng bánh sinh nhật khi lưu trú trong tháng 10.', '2026-10-01', '2026-10-31', 2, '2026-09-28 08:30:00'),
    (2, 'Mời khách cũ quay lại', 'LAPSED', 'Tặng một bữa tối cho hai người khi đặt từ 2 đêm trước 15/12.', '2026-11-15', '2026-12-15', 2, '2026-11-13 09:00:00'),
    (3, 'Tri ân khách VIP cuối năm', 'VIP', 'Nâng hạng phòng miễn phí và trả phòng muộn đến 15:00 cho mọi kỳ lưu trú tháng 12.', '2026-11-20', '2026-12-31', 2, '2026-11-18 14:00:00');

-- Targets are the segment at StartDate, minus customers without MarketingConsent (Q11). SentAt = campaign CreatedAt.
-- Responses recorded by the customer care agents; some targets have not answered yet.
INSERT INTO campaign_targets (CampaignId, CustomerId, Channel, SentAt, Response, RespondedAt, RecordedById) VALUES
    (1, 5, 'Email', '2026-09-28 08:30:00', 'Booked', '2026-09-29 09:15:00', 4),
    (1, 14, 'Email', '2026-09-28 08:30:00', 'Booked', '2026-10-10 10:30:00', 4),
    (1, 17, 'Phone', '2026-09-28 08:30:00', 'Booked', '2026-10-01 15:20:00', 5),
    (1, 20, 'Email', '2026-09-28 08:30:00', 'Booked', '2026-09-30 11:00:00', 4),
    (1, 25, 'Phone', '2026-09-28 08:30:00', 'Interested', '2026-10-03 16:45:00', 5),
    (1, 29, 'Email', '2026-09-28 08:30:00', NULL, NULL, NULL),
    (2, 6, 'Phone', '2026-11-13 09:00:00', 'Interested', '2026-11-18 10:05:00', 5),
    (2, 8, 'Email', '2026-11-13 09:00:00', NULL, NULL, NULL),
    (3, 1, 'Email', '2026-11-18 14:00:00', 'Booked', '2026-11-21 09:30:00', 4),
    (3, 2, 'Email', '2026-11-18 14:00:00', 'Interested', '2026-11-25 14:20:00', 5),
    (3, 3, 'Phone', '2026-11-18 14:00:00', NULL, NULL, NULL);
