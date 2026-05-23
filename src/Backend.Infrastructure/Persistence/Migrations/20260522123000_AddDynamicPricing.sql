ALTER TABLE charging_sessions
    ADD COLUMN IF NOT EXISTS applied_price_per_kwh numeric(12,2),
    ADD COLUMN IF NOT EXISTS pricing_snapshot_json jsonb;

ALTER TABLE chargers
    ADD COLUMN IF NOT EXISTS dynamic_pricing_enabled boolean NOT NULL DEFAULT true;

ALTER TABLE stations
    ADD COLUMN IF NOT EXISTS dynamic_pricing_enabled boolean NOT NULL DEFAULT true;

CREATE TABLE IF NOT EXISTS pricing_rules (
    id uuid PRIMARY KEY,
    name varchar(255) NOT NULL,
    description text NULL,
    rule_type varchar(50) NOT NULL,
    scope_type varchar(50) NOT NULL,
    station_id uuid NULL REFERENCES stations(id) ON DELETE CASCADE,
    charger_id uuid NULL REFERENCES chargers(id) ON DELETE CASCADE,
    priority integer NOT NULL,
    multiplier numeric(8,4) NULL,
    fixed_price_per_kwh numeric(12,2) NULL,
    min_price_per_kwh numeric(12,2) NULL,
    max_price_per_kwh numeric(12,2) NULL,
    start_at timestamptz NULL,
    end_at timestamptz NULL,
    is_active boolean NOT NULL DEFAULT true,
    created_by uuid NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NULL
);

CREATE TABLE IF NOT EXISTS pricing_time_windows (
    id uuid PRIMARY KEY,
    pricing_rule_id uuid NOT NULL REFERENCES pricing_rules(id) ON DELETE CASCADE,
    day_of_week integer NULL,
    start_time time NOT NULL,
    end_time time NOT NULL,
    multiplier numeric(8,4) NOT NULL DEFAULT 1,
    fixed_price_per_kwh numeric(12,2) NULL,
    label varchar(100) NULL
);

CREATE TABLE IF NOT EXISTS pricing_occupancy_rules (
    id uuid PRIMARY KEY,
    pricing_rule_id uuid NOT NULL REFERENCES pricing_rules(id) ON DELETE CASCADE,
    min_occupancy_rate numeric(5,2) NOT NULL,
    max_occupancy_rate numeric(5,2) NOT NULL,
    multiplier numeric(8,4) NOT NULL DEFAULT 1,
    label varchar(100) NULL
);

CREATE TABLE IF NOT EXISTS pricing_holidays (
    id uuid PRIMARY KEY,
    pricing_rule_id uuid NOT NULL REFERENCES pricing_rules(id) ON DELETE CASCADE,
    name varchar(255) NOT NULL,
    holiday_date date NOT NULL,
    start_time time NULL,
    end_time time NULL,
    multiplier numeric(8,4) NOT NULL DEFAULT 1,
    fixed_price_per_kwh numeric(12,2) NULL
);

CREATE TABLE IF NOT EXISTS pricing_calculation_logs (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL,
    station_id uuid NOT NULL REFERENCES stations(id) ON DELETE RESTRICT,
    charger_id uuid NOT NULL REFERENCES chargers(id) ON DELETE RESTRICT,
    session_id uuid NULL REFERENCES charging_sessions(id) ON DELETE SET NULL,
    base_price_per_kwh numeric(12,2) NOT NULL,
    time_multiplier numeric(8,4) NOT NULL DEFAULT 1,
    occupancy_multiplier numeric(8,4) NOT NULL DEFAULT 1,
    holiday_multiplier numeric(8,4) NOT NULL DEFAULT 1,
    final_price_per_kwh numeric(12,2) NOT NULL,
    occupancy_rate numeric(5,2) NOT NULL,
    applied_rules_json jsonb NOT NULL DEFAULT '[]'::jsonb,
    calculated_at timestamptz NOT NULL DEFAULT now()
);
