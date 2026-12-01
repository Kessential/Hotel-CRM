-- Hotel CRM: database schema (SQLite).
--
-- DatabaseInitializer (HotelCRM.DAL) runs this file, then seed.sql, when the database file does not
-- exist yet: both in one transaction with PRAGMA defer_foreign_keys = ON, so foreign keys are checked
-- at commit and the two blocks below may come in either order. The connection itself turns on
-- foreign_keys, WAL and busy_timeout; this file only creates tables and indexes.
--
-- Conventions (docs/analysis/06-erd.md, section 3.1):
--   tables: plural snake_case; columns: PascalCase, same name as the C# property;
--   key: Id INTEGER PRIMARY KEY, except pure n-n tables (composite key);
--   money: INTEGER (VND); date: TEXT 'yyyy-MM-dd'; timestamp: TEXT 'yyyy-MM-dd HH:mm:ss';
--   true/false: INTEGER 0/1 with CHECK; state, tier, role: TEXT holding the constant name used in code;
--   every foreign key column has an index; ON DELETE CASCADE for composition, RESTRICT otherwise.
--
-- Each member writes only in their own block (CLAUDE.md, "Phân công").

-- ===== [TV1] departments, employees, tickets, ticket_logs, survey_criteria, surveys, survey_answers =====

-- ===== [TV2] customers, interactions, room_types, rooms, bookings, point_transactions, rewards,
--             reward_redemptions, campaigns, campaign_targets =====
