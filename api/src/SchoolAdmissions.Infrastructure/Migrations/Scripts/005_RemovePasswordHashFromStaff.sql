-- Migration to drop passwordhash from staff table
ALTER TABLE staff DROP COLUMN IF EXISTS passwordhash;
