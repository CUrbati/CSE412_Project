-- Synthetic sample data (analytics rows are created by the trigger)
INSERT INTO users (email, password) VALUES
 ('andrew@asu.edu',  'AQAAAAIAAYagAAAAEAECAwQFBgcICQoLDA0ODxB0F+WM8wRebMWVL5H09lY3hE/OdkEoDsVUg+h02IYkug=='),
 ('chester@asu.edu', '$2b$10$v2Rf8zIo1Al4qYx0bCdEfPgHiJkLmNoPqRsTuVwXyZa1234567890b'),
 ('marco@asu.edu',   '$2b$10$w3Sg9aJp2Bm5rZy1cDeFgQhIjKlMnOpQrStUvWxYzAb2345678901c'),
 ('abhinav@asu.edu', '$2b$10$x4Th0bKq3Cn6sAz2dEfGhRiJkLmNoPqRsTuVwXyZaBc3456789012d'),
 ('guest@asu.edu',   'AQAAAAIAAYagAAAAEAECAwQFBgcICQoLDA0ODxB0F+WM8wRebMWVL5H09lY3hE/OdkEoDsVUg+h02IYkug==');

INSERT INTO playlist (uid, name, description) VALUES
 (1, 'Study Beats',     'Instrumentals for long study sessions'),
 (1, 'Road Trip',       'Windows down'),
 (1, 'Workout',         NULL),
 (2, 'Classic Rock',    'Essentials'),
 (2, 'Chill',           NULL),
 (3, 'Jazz Nights',     'Late evening listening'),
 (4, 'Throwbacks',      '2000s favorites'),
 (4, 'Road Trip',       'Same name as another user, allowed');
