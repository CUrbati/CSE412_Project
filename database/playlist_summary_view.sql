CREATE OR REPLACE VIEW v_playlist_summary AS
SELECT p.playlist_id, p.uid, p.name, p.description, p.created_at,
       COUNT(ps.rid) AS song_count
FROM playlist p
LEFT JOIN playlist_song ps ON ps.playlist_id = p.playlist_id
GROUP BY p.playlist_id, p.uid, p.name, p.description, p.created_at;
