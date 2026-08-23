-- One row per admission application (student enrollment).
-- Column names are lowercase to match EventFlow PostgreSQL read-model SQL generation.
CREATE TABLE IF NOT EXISTS admission (
    aggregateid VARCHAR(128) NOT NULL,
    createtime TIMESTAMPTZ NOT NULL,
    updatedtime TIMESTAMPTZ NOT NULL,
    lastaggregatesequencenumber INT NOT NULL,
    admissionid VARCHAR(128) NOT NULL,
    kidfullname TEXT NOT NULL,
    kiddateofbirth DATE NOT NULL,
    grade VARCHAR(50) NOT NULL,
    academicyear VARCHAR(20) NOT NULL,
    status VARCHAR(50) NOT NULL,
    startedat TIMESTAMPTZ NOT NULL,
    submittedat TIMESTAMPTZ NULL,
    reviewstartedat TIMESTAMPTZ NULL,
    decidedat TIMESTAMPTZ NULL,
    reviewingofficerid VARCHAR(64) NULL,
    decidingofficerid VARCHAR(64) NULL,
    decisionremarks TEXT NULL,
    guardiansjson TEXT NOT NULL DEFAULT '[]',
    CONSTRAINT pk_admission PRIMARY KEY (aggregateid)
);

CREATE INDEX IF NOT EXISTS ix_admission_admissionid ON admission (admissionid);
