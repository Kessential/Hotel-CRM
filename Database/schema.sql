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
-- Columns, types, CHECKs and ON DELETE follow docs/analysis/06-erd.md, section 2. Index names: ix_<table>_<Column>.
-- tickets.CustomerId, tickets.RoomId and surveys.BookingId point to TV2 tables (06-erd.md, section 4):
-- SQLite accepts a foreign key to a table that does not exist yet and checks it only when a row is written.

-- Catalog. Code is the fixed key used to route tickets (GUEST, HOUSE, ENG, FRONT); Id may differ between loads.
CREATE TABLE departments (
    Id   INTEGER PRIMARY KEY,
    Code TEXT    NOT NULL UNIQUE,
    Name TEXT    NOT NULL UNIQUE
);

-- One table for the four Employee subclasses; Role picks the class. A locked account keeps its row (IsActive = 0)
-- because nine RESTRICT foreign keys point here.
CREATE TABLE employees (
    Id           INTEGER PRIMARY KEY,
    Username     TEXT    NOT NULL COLLATE NOCASE UNIQUE,
    PasswordHash TEXT    NOT NULL,
    Salt         TEXT    NOT NULL,
    FullName     TEXT    NOT NULL,
    Phone        TEXT    NOT NULL CHECK (length(Phone) = 10),
    Email        TEXT    NOT NULL,
    Role         TEXT    NOT NULL CHECK (Role IN ('Administrator', 'Manager', 'Receptionist', 'Agent')),
    DepartmentId INTEGER NOT NULL REFERENCES departments (Id) ON DELETE RESTRICT,
    IsActive     INTEGER NOT NULL DEFAULT 1 CHECK (IsActive IN (0, 1))
);
CREATE INDEX ix_employees_DepartmentId ON employees (DepartmentId);

-- One table for the three SupportTicket subclasses. Type has no CHECK on purpose: the ticket type is the
-- extension point (one factory per type), State is rule Q1 and has one.
CREATE TABLE tickets (
    Id              INTEGER PRIMARY KEY,
    Type            TEXT    NOT NULL,
    CustomerId      INTEGER NOT NULL REFERENCES customers (Id) ON DELETE RESTRICT,
    RoomId          INTEGER REFERENCES rooms (Id) ON DELETE RESTRICT,
    Title           TEXT    NOT NULL,
    Description     TEXT    NOT NULL DEFAULT '',
    Priority        TEXT    NOT NULL CHECK (Priority IN ('Low', 'Medium', 'High', 'Urgent')),
    State           TEXT    NOT NULL DEFAULT 'Open' CHECK (State IN ('Open', 'InProgress', 'Resolved', 'Closed')),
    AssignedAgentId INTEGER REFERENCES employees (Id) ON DELETE RESTRICT,
    CreatedById     INTEGER NOT NULL REFERENCES employees (Id) ON DELETE RESTRICT,
    CreatedAt       TEXT    NOT NULL,
    DueAt           TEXT    NOT NULL,
    ResolvedAt      TEXT,
    ResolutionNote  TEXT,
    ClosedAt        TEXT,
    CHECK (Type <> 'Maintenance' OR RoomId IS NOT NULL),
    CHECK (State = 'Open' OR AssignedAgentId IS NOT NULL),
    CHECK (DueAt > CreatedAt),
    CHECK (State NOT IN ('Resolved', 'Closed') OR ResolvedAt IS NOT NULL),
    CHECK ((ResolvedAt IS NULL) = (ResolutionNote IS NULL)),
    CHECK ((State = 'Closed') = (ClosedAt IS NOT NULL))
);
CREATE INDEX ix_tickets_CustomerId ON tickets (CustomerId);
CREATE INDEX ix_tickets_RoomId ON tickets (RoomId);
CREATE INDEX ix_tickets_AssignedAgentId ON tickets (AssignedAgentId);
CREATE INDEX ix_tickets_CreatedById ON tickets (CreatedById);

-- n-n ticket-employee with attributes: one row per action. Part of the ticket (composition), hence CASCADE.
CREATE TABLE ticket_logs (
    Id         INTEGER PRIMARY KEY,
    TicketId   INTEGER NOT NULL REFERENCES tickets (Id) ON DELETE CASCADE,
    EmployeeId INTEGER NOT NULL REFERENCES employees (Id) ON DELETE RESTRICT,
    Action     TEXT    NOT NULL CHECK (Action IN ('Create', 'Assign', 'Start', 'Resolve', 'Close', 'Reopen')),
    FromState  TEXT    CHECK (FromState IN ('Open', 'InProgress', 'Resolved', 'Closed')),
    ToState    TEXT    NOT NULL CHECK (ToState IN ('Open', 'InProgress', 'Resolved', 'Closed')),
    Note       TEXT    NOT NULL DEFAULT '',
    At         TEXT    NOT NULL,
    CHECK ((Action = 'Create') = (FromState IS NULL)),
    CHECK (Action <> 'Resolve' OR Note <> '')
);
CREATE INDEX ix_ticket_logs_TicketId ON ticket_logs (TicketId);
CREATE INDEX ix_ticket_logs_EmployeeId ON ticket_logs (EmployeeId);

-- Catalog. A criterion is retired (IsActive = 0), never deleted: old scores still count in R5.
CREATE TABLE survey_criteria (
    Id       INTEGER PRIMARY KEY,
    Name     TEXT    NOT NULL UNIQUE,
    IsActive INTEGER NOT NULL DEFAULT 1 CHECK (IsActive IN (0, 1))
);

-- One survey per stay (UNIQUE BookingId, Q5). The UNIQUE index also serves the foreign key.
CREATE TABLE surveys (
    Id           INTEGER PRIMARY KEY,
    BookingId    INTEGER NOT NULL UNIQUE REFERENCES bookings (Id) ON DELETE RESTRICT,
    Status       TEXT    NOT NULL DEFAULT 'Pending' CHECK (Status IN ('Pending', 'Completed')),
    CreatedAt    TEXT    NOT NULL,
    CompletedAt  TEXT,
    RecordedById INTEGER REFERENCES employees (Id) ON DELETE RESTRICT,
    Comment      TEXT    NOT NULL DEFAULT '',
    CHECK ((Status = 'Completed') = (CompletedAt IS NOT NULL)),
    CHECK ((Status = 'Completed') = (RecordedById IS NOT NULL))
);
CREATE INDEX ix_surveys_RecordedById ON surveys (RecordedById);

-- n-n survey-criterion with a score. The composite key means one score per criterion per survey;
-- SurveyId leads the key, so only CriterionId needs its own index.
CREATE TABLE survey_answers (
    SurveyId    INTEGER NOT NULL REFERENCES surveys (Id) ON DELETE CASCADE,
    CriterionId INTEGER NOT NULL REFERENCES survey_criteria (Id) ON DELETE RESTRICT,
    Score       INTEGER NOT NULL CHECK (Score BETWEEN 1 AND 5),
    PRIMARY KEY (SurveyId, CriterionId)
);
CREATE INDEX ix_survey_answers_CriterionId ON survey_answers (CriterionId);

-- ===== [TV2] customers, interactions, room_types, rooms, bookings, point_transactions, rewards,
--             reward_redemptions, campaigns, campaign_targets =====
