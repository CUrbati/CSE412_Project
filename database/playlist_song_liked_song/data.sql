-- Sample data built from songs, users and playlists that already exist
INSERT INTO playlist_song (playlist_id, rid, position) SELECT p.playlist_id, s.rid, s.n FROM playlist p JOIN LATERAL (SELECT x.rid, ROW_NUMBER() OVER (ORDER BY x.rid) AS n FROM (SELECT rid FROM song ORDER BY rid OFFSET (p.playlist_id * 3) LIMIT 4) x) s ON true ON CONFLICT (playlist_id, rid) DO NOTHING;
INSERT INTO liked_song (uid, rid) SELECT u.uid, s.rid FROM users u JOIN LATERAL (SELECT rid FROM song ORDER BY rid OFFSET (u.uid * 2) LIMIT 3) s ON true ON CONFLICT (uid, rid) DO NOTHING;
