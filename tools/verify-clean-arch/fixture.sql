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

-- Task 25 (Q-9b, review T24): child referencing parent via audit-FK first, then a regular NOT NULL FK
CREATE TABLE demo.widget_audit_child (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    created_by  INT          REFERENCES demo.widget_owner(id),
    owner_id    INT          NOT NULL REFERENCES demo.widget_owner(id),
    note        TEXT
);
