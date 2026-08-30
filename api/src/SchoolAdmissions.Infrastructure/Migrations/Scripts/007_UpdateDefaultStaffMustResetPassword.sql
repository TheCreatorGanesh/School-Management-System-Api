-- Update default seeded staff email, username, and mustresetpassword
UPDATE staff 
SET username = 'test@rest.com',
    email = 'test@rest.com',
    mustresetpassword = FALSE 
WHERE LOWER(username) IN ('theonenftminter@gmail.com', 'test@rest.com') 
   OR LOWER(email) IN ('theonenftminter@gmail.com', 'test@rest.com');
