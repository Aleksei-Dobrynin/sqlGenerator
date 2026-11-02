-- ============================================================================
-- fixture_real.sql -- regression fixture on REAL reference DDL (Task 12 Step 2, decision Q-26)
--
-- Source: D:\Practice\core_clean_arch_template\DB_Migration\Template_v1_migration_Core.sql
-- Column lists, types, NULL/DEFAULT, UNIQUE and FK clauses are copied verbatim; only the
-- schema and table names are changed (all tables moved to schema regr):
--   task.ref_task_status -> regr.ref_work_item_status  (i18n reference: name_ru/name_kg/name_en)
--   org.employee         -> regr.staff_member          (full name: last/first/middle_name, DATE)
--   org.bank_account     -> regr.settlement_account
--   task.meeting         -> regr.work_meeting          (DATE + TIME, deferred multi-ADD ALTER)
--   task.task            -> regr.work_item
--   task.assignee        -> regr.work_item_assignee    (TIMESTAMPTZ assigned_at, table-level UNIQUE)
-- Why (Q-26): the goal is to check column structures and types of real tables, not name
-- collisions with modules that already exist in the reference project (Task, BankAccount,
-- Employee...). Generating an entity that already exists in the target project is a
-- documented limitation, so the new names match no C# class / TS module of the reference.
-- FKs between the selected tables are renamed consistently (work_item.status_id, .meeting_id,
-- work_item_assignee.task_id, .employee_id). FKs to tables outside the selection are kept as is
-- (sys.tenant, org.company, org.department, org.ref_employee_position, fin.ref_currency,
-- task.ref_meeting_type, task.ref_task_priority, sys.custom_svg_icon, auth.user_account,
-- fs.file and the audit columns
-- created_by/updated_by/deleted_by -> org.employee): they exercise the "FK target is not
-- generated" branch.
-- Not included: reference tables rejected by #error (no tenant_id, Q-18b) -- sys.tenant,
-- auth.permission, auth.refresh_token, auth.password_reset_token, doc.template_query,
-- doc.template_placeholder.
-- ============================================================================

CREATE TABLE regr.ref_work_item_status (
    id              SERIAL PRIMARY KEY,
    tenant_id       INT          NOT NULL REFERENCES sys.tenant(id),
    name            VARCHAR(255) NOT NULL,
    description     TEXT,
    name_ru         VARCHAR(255),
    name_kg         VARCHAR(255),
    name_en         VARCHAR(255),
    description_ru  TEXT,
    description_kg  TEXT,
    description_en  TEXT,
    code            VARCHAR(50)  NOT NULL,
    sort_order      INT          NOT NULL DEFAULT 0,
    foreground_color VARCHAR(30),
    background_color VARCHAR(30),
    icon_color      VARCHAR(30),
    svg_icon_id     INT          REFERENCES sys.custom_svg_icon(id),
    is_active       BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    created_by      INT          REFERENCES org.employee(id),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_by      INT          REFERENCES org.employee(id),
    UNIQUE (tenant_id, code)
);

CREATE TABLE regr.staff_member (
    id              SERIAL PRIMARY KEY,
    tenant_id       INT          NOT NULL REFERENCES sys.tenant(id),
    company_id      INT          NOT NULL REFERENCES org.company(id),
    department_id   INT          REFERENCES org.department(id),
    position_id     INT          NOT NULL REFERENCES org.ref_employee_position(id),
    user_account_id INT,
    last_name       VARCHAR(100) NOT NULL,
    first_name      VARCHAR(100) NOT NULL,
    middle_name     VARCHAR(100),
    phone           VARCHAR(50),
    email           VARCHAR(255),
    hire_date       DATE         NOT NULL,
    dismiss_date    DATE,
    photo_path      TEXT,
    is_active       BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    created_by      INT,
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_by      INT
);

-- Deferred FK: staff_member.user_account_id -> auth.user_account (as in the reference)
ALTER TABLE regr.staff_member
    ADD CONSTRAINT fk_staff_member_user_account
    FOREIGN KEY (user_account_id) REFERENCES auth.user_account(id);

CREATE TABLE regr.settlement_account (
    id              SERIAL PRIMARY KEY,
    tenant_id       INT          NOT NULL REFERENCES sys.tenant(id),
    company_id      INT          NOT NULL REFERENCES org.company(id),
    bank_name       VARCHAR(255) NOT NULL,
    bank_account    VARCHAR(50)  NOT NULL,
    bik             VARCHAR(20)  NOT NULL,
    currency_id     INT          NOT NULL REFERENCES fin.ref_currency(id),
    is_primary      BOOLEAN      NOT NULL DEFAULT FALSE,
    is_active       BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    created_by      INT          REFERENCES org.employee(id),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_by      INT          REFERENCES org.employee(id),
    is_deleted      BOOLEAN      NOT NULL DEFAULT FALSE,
    deleted_at      TIMESTAMPTZ,
    deleted_by      INT          REFERENCES org.employee(id)
);

CREATE TABLE regr.work_meeting (
    id              SERIAL PRIMARY KEY,
    tenant_id       INT          NOT NULL REFERENCES sys.tenant(id),
    meeting_type_id INT          NOT NULL REFERENCES task.ref_meeting_type(id),
    title           VARCHAR(500) NOT NULL,
    meeting_date    DATE         NOT NULL,
    meeting_time    TIME,
    duration_minutes INT,
    zoom_meeting_id VARCHAR(100),
    zoom_join_url   TEXT,
    zoom_password   VARCHAR(50),
    video_file_id   INT,
    audio_file_id   INT,
    notes           TEXT,
    is_deleted      BOOLEAN      NOT NULL DEFAULT FALSE,
    deleted_at      TIMESTAMPTZ,
    deleted_by      INT          REFERENCES org.employee(id),
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    created_by      INT          NOT NULL REFERENCES org.employee(id),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_by      INT          REFERENCES org.employee(id)
);

-- Deferred FK: work_meeting video/audio -> fs.file (as in the reference: one ALTER, two ADD)
ALTER TABLE regr.work_meeting
    ADD CONSTRAINT fk_work_meeting_video_file FOREIGN KEY (video_file_id) REFERENCES fs.file(id),
    ADD CONSTRAINT fk_work_meeting_audio_file FOREIGN KEY (audio_file_id) REFERENCES fs.file(id);

CREATE TABLE regr.work_item (
    id              SERIAL PRIMARY KEY,
    tenant_id       INT          NOT NULL REFERENCES sys.tenant(id),
    title           VARCHAR(500) NOT NULL,
    description     TEXT,
    object_id       INT,
    contract_id     INT,
    stage_item_id   INT,
    meeting_id      INT          REFERENCES regr.work_meeting(id),
    status_id       INT          NOT NULL REFERENCES regr.ref_work_item_status(id),
    priority_id     INT          NOT NULL REFERENCES task.ref_task_priority(id),
    deadline        DATE,
    notify_days_before INT,
    status_note     TEXT,
    is_deleted      BOOLEAN      NOT NULL DEFAULT FALSE,
    deleted_at      TIMESTAMPTZ,
    deleted_by      INT          REFERENCES org.employee(id),
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    created_by      INT          NOT NULL REFERENCES org.employee(id),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_by      INT          REFERENCES org.employee(id)
);

CREATE TABLE regr.work_item_assignee (
    id              SERIAL PRIMARY KEY,
    tenant_id       INT          NOT NULL REFERENCES sys.tenant(id),
    task_id         INT          NOT NULL REFERENCES regr.work_item(id),
    employee_id     INT          NOT NULL REFERENCES regr.staff_member(id),
    is_responsible  BOOLEAN      NOT NULL DEFAULT FALSE,
    assigned_at     TIMESTAMPTZ  NOT NULL DEFAULT now(),
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    created_by      INT          REFERENCES org.employee(id),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_by      INT          REFERENCES org.employee(id),
    UNIQUE (task_id, employee_id)
);
