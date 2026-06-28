-- Schema for Staff/Faculty, Classes, and Notifications read models.
-- Columns are lowercase to match EventFlow PostgreSQL read model conventions.

-- 1. Staff table
CREATE TABLE IF NOT EXISTS staff (
    aggregateid VARCHAR(128) NOT NULL,
    createtime TIMESTAMPTZ NOT NULL,
    updatedtime TIMESTAMPTZ NOT NULL,
    lastaggregatesequencenumber INT NOT NULL,
    employeeid VARCHAR(128) NOT NULL,
    username VARCHAR(128) NOT NULL,
    adminname VARCHAR(256) NOT NULL,
    adminemail VARCHAR(256) NOT NULL,
    adminrole VARCHAR(256) NOT NULL,
    adminphone VARCHAR(128) NOT NULL,
    admindept VARCHAR(256) NOT NULL,
    lastpasswordreset VARCHAR(128) NOT NULL,
    twofactorenabled BOOLEAN NOT NULL,
    lastlogin TIMESTAMPTZ NULL,
    lastloginip VARCHAR(128) NULL,
    passwordhash VARCHAR(256) NOT NULL,
    emailalerts BOOLEAN NOT NULL,
    systemmessages BOOLEAN NOT NULL,
    weeklysummary BOOLEAN NOT NULL,
    professionalbio TEXT NULL,
    photourl TEXT NULL,
    status VARCHAR(50) NOT NULL,
    onboardedat TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_staff PRIMARY KEY (aggregateid)
);

CREATE UNIQUE INDEX IF NOT EXISTS ix_staff_username ON staff (username);
CREATE UNIQUE INDEX IF NOT EXISTS ix_staff_employeeid ON staff (employeeid);

-- 2. Class table
CREATE TABLE IF NOT EXISTS class (
    aggregateid VARCHAR(128) NOT NULL,
    createtime TIMESTAMPTZ NOT NULL,
    updatedtime TIMESTAMPTZ NOT NULL,
    lastaggregatesequencenumber INT NOT NULL,
    classid VARCHAR(128) NOT NULL,
    employeeid VARCHAR(128) NOT NULL,
    classname VARCHAR(256) NOT NULL,
    studentcount INT NOT NULL,
    scheduletime VARCHAR(128) NOT NULL,
    room VARCHAR(128) NOT NULL,
    scheduledays VARCHAR(128) NOT NULL,
    CONSTRAINT pk_class PRIMARY KEY (aggregateid)
);

CREATE INDEX IF NOT EXISTS ix_class_employeeid ON class (employeeid);

-- 3. Notification table
CREATE TABLE IF NOT EXISTS notification (
    aggregateid VARCHAR(128) NOT NULL,
    createtime TIMESTAMPTZ NOT NULL,
    updatedtime TIMESTAMPTZ NOT NULL,
    lastaggregatesequencenumber INT NOT NULL,
    notificationid VARCHAR(128) NOT NULL,
    employeeid VARCHAR(128) NOT NULL,
    title VARCHAR(256) NOT NULL,
    message TEXT NOT NULL,
    type VARCHAR(50) NOT NULL,
    createdat TIMESTAMPTZ NOT NULL,
    read BOOLEAN NOT NULL,
    CONSTRAINT pk_notification PRIMARY KEY (aggregateid)
);

CREATE INDEX IF NOT EXISTS ix_notification_employeeid ON notification (employeeid);
