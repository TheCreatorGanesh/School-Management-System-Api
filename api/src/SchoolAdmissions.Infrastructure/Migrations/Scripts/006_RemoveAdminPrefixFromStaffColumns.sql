-- Migration to remove admin prefixes from staff table columns
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'staff' AND column_name = 'adminname') THEN
        ALTER TABLE staff RENAME COLUMN adminname TO name;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'staff' AND column_name = 'adminemail') THEN
        ALTER TABLE staff RENAME COLUMN adminemail TO email;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'staff' AND column_name = 'adminrole') THEN
        ALTER TABLE staff RENAME COLUMN adminrole TO role;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'staff' AND column_name = 'adminphone') THEN
        ALTER TABLE staff RENAME COLUMN adminphone TO phone;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'staff' AND column_name = 'admindept') THEN
        ALTER TABLE staff RENAME COLUMN admindept TO dept;
    END IF;
END $$;
