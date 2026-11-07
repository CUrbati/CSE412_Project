-- a user creates a new playlist
INSERT INTO playlist (uid, name, description)
VALUES (5, 'My First Playlist', 'Created from the web app');

-- rename a playlist and edit its description
UPDATE playlist
SET name = 'Deep Focus', description = 'Renamed from Study Beats'
WHERE uid = 1 AND name = 'Study Beats';

-- playlists per user, including users with none
SELECT u.email, COUNT(p.playlist_id) AS playlist_count
FROM users u
LEFT JOIN playlist p ON p.uid = u.uid
GROUP BY u.uid, u.email
ORDER BY playlist_count DESC, u.email;

-- search playlists by name. partial, case-insensitive
SELECT p.playlist_id, p.name, u.email AS owner
FROM playlist p
JOIN users u ON u.uid = p.uid
WHERE p.name ILIKE '%road%';

-- delete one playlist
DELETE FROM playlist WHERE uid = 1 AND name = 'Workout';

-- delete a user: playlists and analytics are removed by ON DELETE CASCADE
DELETE FROM users WHERE email = 'guest@asu.edu';
