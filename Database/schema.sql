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
-- Columns, types, CHECKs and ON DELETE follow docs/analysis/06-erd.md, section 3.2. Every CHECK on a state,
-- tier or reason lists the names used in code (enums ContactChannel, BookingStatus, PointReason,
-- RedemptionStatus, CampaignResponse; MembershipTier.TierName). Rules that span several rows (Q8 no
-- overlapping stays, Q10 enough points) are checked by the Domain inside the writing transaction; the CHECKs
-- here are the second barrier for one row.
-- interactions.TicketId, point_transactions.TicketId and the *ById columns point to TV1 tables (06-erd.md, section 4).

-- Catalog. PricePerNight is the current price; bookings copy it into RatePerNight (06-erd.md, section 6).
CREATE TABLE room_types (
    Id            INTEGER PRIMARY KEY,
    Name          TEXT    NOT NULL UNIQUE,
    PricePerNight INTEGER NOT NULL CHECK (PricePerNight > 0),
    Capacity      INTEGER NOT NULL CHECK (Capacity > 0)
);

-- A room keeps its row while it has stays (RESTRICT from bookings and tickets).
CREATE TABLE rooms (
    Id         INTEGER PRIMARY KEY,
    Number     TEXT    NOT NULL UNIQUE,
    Floor      INTEGER NOT NULL CHECK (Floor > 0),
    RoomTypeId INTEGER NOT NULL REFERENCES room_types (Id) ON DELETE RESTRICT
);
CREATE INDEX ix_rooms_RoomTypeId ON rooms (RoomTypeId);

-- Tier is stored on purpose although points could give it: a tier is never lowered (Q9), and TV1 reads it
-- in batches for SLA (ICustomerDirectory). Only Customer.EarnPoints changes it. The point balance is not
-- stored: it is the sum of point_transactions.
CREATE TABLE customers (
    Id               INTEGER PRIMARY KEY,
    FullName         TEXT    NOT NULL,
    Phone            TEXT    NOT NULL UNIQUE CHECK (length(Phone) = 10),
    Email            TEXT    NOT NULL UNIQUE,
    IdentityNumber   TEXT    NOT NULL UNIQUE,
    Nationality      TEXT    NOT NULL,
    DateOfBirth      TEXT,
    MarketingConsent INTEGER NOT NULL DEFAULT 0 CHECK (MarketingConsent IN (0, 1)),
    Tier             TEXT    NOT NULL DEFAULT 'Standard' CHECK (Tier IN ('Standard', 'Silver', 'Gold', 'VIP')),
    Notes            TEXT    NOT NULL DEFAULT '',
    CreatedAt        TEXT    NOT NULL
);

-- A stay is never deleted, only cancelled. RatePerNight is a historical copy of the room type price.
-- Dates as 'yyyy-MM-dd' compare in time order, so CheckOutDate > CheckInDate works on TEXT.
CREATE TABLE bookings (
    Id           INTEGER PRIMARY KEY,
    CustomerId   INTEGER NOT NULL REFERENCES customers (Id) ON DELETE RESTRICT,
    RoomId       INTEGER NOT NULL REFERENCES rooms (Id) ON DELETE RESTRICT,
    CheckInDate  TEXT    NOT NULL,
    CheckOutDate TEXT    NOT NULL,
    RatePerNight INTEGER NOT NULL CHECK (RatePerNight > 0),
    Status       TEXT    NOT NULL CHECK (Status IN ('Reserved', 'CheckedIn', 'CheckedOut', 'Cancelled')),
    CreatedById  INTEGER NOT NULL REFERENCES employees (Id) ON DELETE RESTRICT,
    CreatedAt    TEXT    NOT NULL,
    CheckedInAt  TEXT,
    CheckedOutAt TEXT,
    CHECK (CheckOutDate > CheckInDate),
    CHECK ((Status IN ('CheckedIn', 'CheckedOut')) = (CheckedInAt IS NOT NULL)),
    CHECK ((Status = 'CheckedOut') = (CheckedOutAt IS NOT NULL))
);
CREATE INDEX ix_bookings_CustomerId ON bookings (CustomerId);
CREATE INDEX ix_bookings_RoomId ON bookings (RoomId);
CREATE INDEX ix_bookings_CreatedById ON bookings (CreatedById);

-- Contact history. EmployeeId is NULL only for rows the system writes itself (observer, channel 'System').
-- TicketId is set when closing a ticket wrote the row (Q12, L2).
CREATE TABLE interactions (
    Id         INTEGER PRIMARY KEY,
    CustomerId INTEGER NOT NULL REFERENCES customers (Id) ON DELETE RESTRICT,
    OccurredAt TEXT    NOT NULL,
    Channel    TEXT    NOT NULL CHECK (Channel IN ('FrontDesk', 'Phone', 'Email', 'System')),
    Summary    TEXT    NOT NULL,
    EmployeeId INTEGER REFERENCES employees (Id) ON DELETE RESTRICT,
    TicketId   INTEGER REFERENCES tickets (Id) ON DELETE RESTRICT,
    CHECK ((Channel = 'System') = (EmployeeId IS NULL))
);
CREATE INDEX ix_interactions_CustomerId ON interactions (CustomerId);
CREATE INDEX ix_interactions_EmployeeId ON interactions (EmployeeId);
CREATE INDEX ix_interactions_TicketId ON interactions (TicketId);

-- Catalog. Quantity >= 0 stops two receptionists from both taking the last item (Q10).
CREATE TABLE rewards (
    Id         INTEGER PRIMARY KEY,
    Name       TEXT    NOT NULL UNIQUE,
    PointsCost INTEGER NOT NULL CHECK (PointsCost > 0),
    MinTier    TEXT    NOT NULL CHECK (MinTier IN ('Standard', 'Silver', 'Gold', 'VIP')),
    Quantity   INTEGER NOT NULL CHECK (Quantity >= 0),
    IsActive   INTEGER NOT NULL CHECK (IsActive IN (0, 1))
);

-- n-n customer-reward with attributes. Own Id, not a composite key: a customer may redeem the same reward
-- more than once. PointsSpent is a historical copy of rewards.PointsCost.
CREATE TABLE reward_redemptions (
    Id            INTEGER PRIMARY KEY,
    CustomerId    INTEGER NOT NULL REFERENCES customers (Id) ON DELETE RESTRICT,
    RewardId      INTEGER NOT NULL REFERENCES rewards (Id) ON DELETE RESTRICT,
    PointsSpent   INTEGER NOT NULL CHECK (PointsSpent > 0),
    RedeemedAt    TEXT    NOT NULL,
    Status        TEXT    NOT NULL CHECK (Status IN ('Completed', 'Cancelled')),
    ProcessedById INTEGER NOT NULL REFERENCES employees (Id) ON DELETE RESTRICT
);
CREATE INDEX ix_reward_redemptions_CustomerId ON reward_redemptions (CustomerId);
CREATE INDEX ix_reward_redemptions_RewardId ON reward_redemptions (RewardId);
CREATE INDEX ix_reward_redemptions_ProcessedById ON reward_redemptions (ProcessedById);

-- Point ledger: one row per change, never updated. Each reason has exactly its own source column, as the
-- PointTransaction.For... methods build it. A cancelled redemption adds a positive 'Redemption' row with the
-- same RedemptionId, so the two rows cancel out in R3.
CREATE TABLE point_transactions (
    Id           INTEGER PRIMARY KEY,
    CustomerId   INTEGER NOT NULL REFERENCES customers (Id) ON DELETE RESTRICT,
    Points       INTEGER NOT NULL CHECK (Points <> 0),
    Reason       TEXT    NOT NULL CHECK (Reason IN ('Stay', 'Goodwill', 'Redemption')),
    BookingId    INTEGER REFERENCES bookings (Id) ON DELETE RESTRICT,
    TicketId     INTEGER REFERENCES tickets (Id) ON DELETE RESTRICT,
    RedemptionId INTEGER REFERENCES reward_redemptions (Id) ON DELETE RESTRICT,
    CreatedAt    TEXT    NOT NULL,
    CHECK (
           (Reason = 'Stay'       AND Points > 0 AND BookingId IS NOT NULL    AND TicketId IS NULL  AND RedemptionId IS NULL)
        OR (Reason = 'Goodwill'   AND Points > 0 AND TicketId IS NOT NULL     AND BookingId IS NULL AND RedemptionId IS NULL)
        OR (Reason = 'Redemption'                AND RedemptionId IS NOT NULL AND BookingId IS NULL AND TicketId IS NULL)
    )
);
CREATE INDEX ix_point_transactions_CustomerId ON point_transactions (CustomerId);
CREATE INDEX ix_point_transactions_BookingId ON point_transactions (BookingId);
CREATE INDEX ix_point_transactions_TicketId ON point_transactions (TicketId);
CREATE INDEX ix_point_transactions_RedemptionId ON point_transactions (RedemptionId);
-- Points for a stay are earned once per booking (Q9), goodwill points once per ticket (Q12).
CREATE UNIQUE INDEX ux_points_stay ON point_transactions (BookingId) WHERE Reason = 'Stay';
CREATE UNIQUE INDEX ux_points_goodwill ON point_transactions (TicketId) WHERE Reason = 'Goodwill';

-- SegmentCode has no foreign key: a segment is an ISegmentStrategy class in code, not a row.
CREATE TABLE campaigns (
    Id          INTEGER PRIMARY KEY,
    Name        TEXT    NOT NULL,
    SegmentCode TEXT    NOT NULL,
    Offer       TEXT    NOT NULL,
    StartDate   TEXT    NOT NULL,
    EndDate     TEXT    NOT NULL,
    CreatedById INTEGER NOT NULL REFERENCES employees (Id) ON DELETE RESTRICT,
    CreatedAt   TEXT    NOT NULL,
    CHECK (EndDate >= StartDate)
);
CREATE INDEX ix_campaigns_CreatedById ON campaigns (CreatedById);

-- n-n campaign-customer with attributes; part of the campaign (composition), hence CASCADE. The composite key
-- is rule Q11 (a customer once per campaign). CampaignId leads the key, so it needs no index of its own.
CREATE TABLE campaign_targets (
    CampaignId   INTEGER NOT NULL REFERENCES campaigns (Id) ON DELETE CASCADE,
    CustomerId   INTEGER NOT NULL REFERENCES customers (Id) ON DELETE RESTRICT,
    Channel      TEXT    NOT NULL CHECK (Channel IN ('FrontDesk', 'Phone', 'Email', 'System')),
    SentAt       TEXT    NOT NULL,
    Response     TEXT    CHECK (Response IN ('Interested', 'Booked', 'Declined')),
    RespondedAt  TEXT,
    RecordedById INTEGER REFERENCES employees (Id) ON DELETE RESTRICT,
    PRIMARY KEY (CampaignId, CustomerId),
    CHECK ((Response IS NULL) = (RespondedAt IS NULL)),
    CHECK ((Response IS NULL) = (RecordedById IS NULL))
);
CREATE INDEX ix_campaign_targets_CustomerId ON campaign_targets (CustomerId);
CREATE INDEX ix_campaign_targets_RecordedById ON campaign_targets (RecordedById);

-- Hotel service catalogue (laundry, spa, breakfast, pick-up). A service is switched off with IsActive, never
-- deleted, because service_usages keeps pointing at it.
CREATE TABLE hotel_services (
    Id       INTEGER PRIMARY KEY,
    Name     TEXT    NOT NULL UNIQUE,
    Category TEXT    NOT NULL,
    Price    INTEGER NOT NULL CHECK (Price > 0),
    IsActive INTEGER NOT NULL CHECK (IsActive IN (0, 1))
);

-- A guest's use of a service during a stay (n-n booking-service with attributes). Own Id: the same service can be
-- used many times in one stay. UnitPrice is a historical copy of hotel_services.Price, as RatePerNight is for
-- bookings. Rows are only added.
CREATE TABLE service_usages (
    Id           INTEGER PRIMARY KEY,
    BookingId    INTEGER NOT NULL REFERENCES bookings (Id) ON DELETE RESTRICT,
    ServiceId    INTEGER NOT NULL REFERENCES hotel_services (Id) ON DELETE RESTRICT,
    Quantity     INTEGER NOT NULL CHECK (Quantity > 0),
    UnitPrice    INTEGER NOT NULL CHECK (UnitPrice > 0),
    UsedAt       TEXT    NOT NULL,
    RecordedById INTEGER NOT NULL REFERENCES employees (Id) ON DELETE RESTRICT
);
CREATE INDEX ix_service_usages_BookingId ON service_usages (BookingId);
CREATE INDEX ix_service_usages_ServiceId ON service_usages (ServiceId);
CREATE INDEX ix_service_usages_RecordedById ON service_usages (RecordedById);
