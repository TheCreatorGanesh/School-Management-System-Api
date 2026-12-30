-- Add mustresetpassword column to staff table
ALTER TABLE staff ADD COLUMN IF NOT EXISTS mustresetpassword BOOLEAN NOT NULL DEFAULT TRUE;
