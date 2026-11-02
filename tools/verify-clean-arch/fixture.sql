CREATE TABLE demo.ref_widget_kind (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    code        VARCHAR(50)  NOT NULL,
    name        VARCHAR(200) NOT NULL
);

CREATE TABLE demo.widget (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    name        VARCHAR(200) NOT NULL,
    note        TEXT,
    kind_id     INT          NOT NULL REFERENCES demo.ref_widget_kind(id),
    color_id    INT          REFERENCES demo.ref_widget_color(id),
    priority    SMALLINT     NOT NULL,
    ext_uid     UUID,
    ratio       DOUBLE PRECISION,
    valid_from  DATE,
    icon_id     INT          REFERENCES sys.custom_icon(id),
    is_active   BOOLEAN      NOT NULL DEFAULT TRUE,
    is_deleted  BOOLEAN      NOT NULL DEFAULT FALSE,
    deleted_at  TIMESTAMPTZ,
    deleted_by  INT          REFERENCES org.employee(id),
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT now(),
    created_by  INT          REFERENCES org.employee(id),
    updated_at  TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_by  INT          REFERENCES org.employee(id)
);

CREATE TABLE demo.widget_note (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    widget_id   INT          NOT NULL REFERENCES demo.widget(id),
    note        TEXT,
    flag        BOOLEAN      NOT NULL DEFAULT FALSE
);

CREATE TABLE demo.widget_opt (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    widget_id   INT,
    label       TEXT,
    enabled     BOOLEAN      NOT NULL DEFAULT FALSE
);

CREATE TABLE demo.widget_log (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    message     TEXT         NOT NULL,
    is_deleted  BOOLEAN      NOT NULL DEFAULT FALSE,
    deleted_at  TIMESTAMPTZ,
    deleted_by  INT          REFERENCES org.employee(id)
);

CREATE TABLE demo.version (id SERIAL PRIMARY KEY, tenant_id INT NOT NULL REFERENCES sys.tenant(id), label VARCHAR(50) NOT NULL);

CREATE TABLE demo.widget_tag (id SERIAL PRIMARY KEY, tenant_id INT NOT NULL REFERENCES sys.tenant(id), widget_id INT NOT NULL REFERENCES demo.widget(id), tag VARCHAR(50) NOT NULL, is_active BOOLEAN NOT NULL DEFAULT TRUE);

-- Task 23: display-имя FK по колонкам цели (Q-8): i18n name → Field(), ФИО → concat_ws; + demo.widget.color_id
-- demo.widget_event — определение Task 22 + owner_id (при слиянии с дорожкой Task 22 оставить одну таблицу с owner_id)
CREATE TABLE demo.ref_widget_color (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    name        VARCHAR(100) NOT NULL,
    name_kg     VARCHAR(100),
    name_en     VARCHAR(100)
);

CREATE TABLE demo.widget_owner (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    last_name   VARCHAR(100) NOT NULL,
    first_name  VARCHAR(100) NOT NULL,
    middle_name VARCHAR(100)
);

CREATE TABLE demo.widget_event (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    title       TEXT         NOT NULL,
    starts_at   TIMESTAMPTZ  NOT NULL,
    ends_at     TIMESTAMP,
    owner_id    INT          REFERENCES demo.widget_owner(id)
);

-- Task 25 (Q-9b, review T24): child referencing parent via audit-FK first, then a regular NOT NULL FK
CREATE TABLE demo.widget_audit_child (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    created_by  INT          REFERENCES demo.widget_owner(id),
    owner_id    INT          NOT NULL REFERENCES demo.widget_owner(id),
    note        TEXT
);

-- Task 27b
CREATE TABLE demo.widget_doc (
    id              SERIAL PRIMARY KEY,
    tenant_id       INT          NOT NULL REFERENCES sys.tenant(id),
    title           VARCHAR(200) NOT NULL,
    delete_confirm  TEXT,
    widget_id       INT          REFERENCES demo.widget(id),
    widget          VARCHAR(100)
);

-- Task 38 (Q-38): краевые имена маршрутов — цифра в имени (address-line-1s, не address-line1s),
-- плюрализация -us (order-statuses), вторая схема (fin.* → ref-currencies, схема в маршрут не входит)
-- demo.address_line_1 — единственная сущность-индикатор дрейфа entity_name↔table_name: только на ней
-- маршрут от entity_name (AddressLine1 → address-line1s) расходится с маршрутом от table_name. Не удалять.
CREATE TABLE demo.address_line_1 (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    name        VARCHAR(200) NOT NULL
);

CREATE TABLE demo.order_status (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    name        VARCHAR(200) NOT NULL
);

CREATE TABLE fin.ref_currency (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    name        VARCHAR(200) NOT NULL
);

-- Task 54 (Q-51): FK без схемы (REFERENCES ref_widget_kind(id) при demo.ref_widget_kind) — фронт резолвит цель как бэк
CREATE TABLE demo.widget_badge (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    label       VARCHAR(100) NOT NULL,
    kind_id     INT          NOT NULL REFERENCES ref_widget_kind(id)
);
