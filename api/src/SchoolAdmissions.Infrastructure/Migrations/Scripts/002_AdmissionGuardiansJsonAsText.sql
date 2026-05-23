-- EventFlow/Dapper persists guardians as a string parameter; use TEXT instead of JSONB.
ALTER TABLE admission
    ALTER COLUMN guardiansjson TYPE TEXT USING guardiansjson::text;

ALTER TABLE admission
    ALTER COLUMN guardiansjson SET DEFAULT '[]';
