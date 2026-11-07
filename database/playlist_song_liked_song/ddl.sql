-- Contains (Playlist M:N Song) and Likes (User M:N Song) junction tables
CREATE TABLE IF NOT EXISTS playlist_song (playlist_id INTEGER NOT NULL REFERENCES playlist(playlist_id) ON DELETE CASCADE, rid VARCHAR(36) NOT NULL REFERENCES song(rid) ON DELETE CASCADE, position INTEGER NOT NULL CHECK (position > 0), added_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP, PRIMARY KEY (playlist_id, rid), CONSTRAINT playlist_position_unique UNIQUE (playlist_id, position) DEFERRABLE INITIALLY DEFERRED);
CREATE TABLE IF NOT EXISTS liked_song (uid INTEGER NOT NULL REFERENCES users(uid) ON DELETE CASCADE, rid VARCHAR(36) NOT NULL REFERENCES song(rid) ON DELETE CASCADE, liked_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP, PRIMARY KEY (uid, rid));
CREATE INDEX IF NOT EXISTS idx_playlist_song_rid ON playlist_song(rid);
CREATE INDEX IF NOT EXISTS idx_liked_song_rid ON liked_song(rid);
