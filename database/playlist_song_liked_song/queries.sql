-- Q1 READ: songs on a playlist in order, with artist
SELECT p.name AS playlist, ps.position, s.isrc, m.name AS artist FROM playlist p JOIN playlist_song ps ON ps.playlist_id = p.playlist_id JOIN song s ON s.rid = ps.rid JOIN made_by mb ON mb.rid = s.rid JOIN music_maker m ON m.mid = mb.maker_mid WHERE p.playlist_id = 1 ORDER BY ps.position;
-- Q2 READ: most liked songs
SELECT s.isrc, m.name AS artist, COUNT(*) AS likes FROM liked_song l JOIN song s ON s.rid = l.rid JOIN made_by mb ON mb.rid = s.rid JOIN music_maker m ON m.mid = mb.maker_mid GROUP BY s.isrc, m.name ORDER BY likes DESC, s.isrc LIMIT 3;
-- Q3 CREATE: like a song
INSERT INTO liked_song (uid, rid) SELECT 1, rid FROM song ORDER BY rid DESC LIMIT 1 ON CONFLICT (uid, rid) DO NOTHING;
-- Q4 CREATE: add a song to the end of playlist 1
INSERT INTO playlist_song (playlist_id, rid, position) SELECT 1, s.rid, (SELECT COALESCE(MAX(position), 0) + 1 FROM playlist_song WHERE playlist_id = 1) FROM song s WHERE s.rid NOT IN (SELECT rid FROM playlist_song WHERE playlist_id = 1) ORDER BY s.rid LIMIT 1;
-- Q5 UPDATE: swap the first two songs on playlist 1
UPDATE playlist_song SET position = CASE position WHEN 1 THEN 2 WHEN 2 THEN 1 END WHERE playlist_id = 1 AND position IN (1, 2);
-- Q6 DELETE: remove the last song from playlist 1
DELETE FROM playlist_song WHERE playlist_id = 1 AND position = (SELECT MAX(position) FROM playlist_song WHERE playlist_id = 1);
-- Q7 DELETE: unlike a song
DELETE FROM liked_song WHERE uid = 1 AND rid = (SELECT MIN(rid) FROM liked_song WHERE uid = 1);
