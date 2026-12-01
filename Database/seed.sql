-- Hotel CRM: sample data (SQLite), loaded right after schema.sql.
--
-- DatabaseInitializer (HotelCRM.DAL) runs schema.sql and this file in one transaction with
-- PRAGMA defer_foreign_keys = ON, so a row may point to a row of the other block that is inserted
-- later. Sample text is in Vietnamese. Password hashes come from: dotnet run tools/HashPassword.cs
--
-- Each member writes only in their own block (CLAUDE.md, "Phân công").

-- ===== [TV1] departments, employees, tickets, ticket_logs, survey_criteria, surveys, survey_answers =====

-- ===== [TV2] customers, interactions, room_types, rooms, bookings, point_transactions, rewards,
--             reward_redemptions, campaigns, campaign_targets =====
