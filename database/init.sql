CREATE TABLE IF NOT EXISTS music_maker(

    mid VARCHAR(36) PRIMARY KEY,
    name VARCHAR(255) NOT NULL,
    country VARCHAR(255) NULL

);

CREATE TABLE IF NOT EXISTS artist(

    mid VARCHAR(36) PRIMARY KEY,
    gender VARCHAR(10) NULL,
    birth_date DATE NULL,
    FOREIGN KEY (mid) REFERENCES music_maker(mid) ON DELETE CASCADE

);

CREATE TABLE IF NOT EXISTS band(

    mid VARCHAR(36) PRIMARY KEY,
    formed_date DATE NULL,
    FOREIGN KEY (mid) REFERENCES music_maker(mid) ON DELETE CASCADE
);
/*
    This table represents the many-to-many relationship between bands and artisit.
    The band requires an artist to be a part of it, and an artist can be part of multiple bands.
*/
CREATE TABLE IF NOT EXISTS part_of (

    /*
    Updated from date to string to capture more information.
    */
    begin_date VARCHAR(36) NULL,
    end_date VARCHAR(36) NULL,

    band_mid VARCHAR(36),
    artist_mid VARCHAR(36),

    PRIMARY KEY (band_mid, artist_mid),
    FOREIGN KEY (band_mid) REFERENCES band(mid) ON DELETE CASCADE,
    FOREIGN KEY (artist_mid) REFERENCES artist(mid) ON DELETE CASCADE
);
    
CREATE TABLE IF NOT EXISTS genre(
    gid VARCHAR(36) NOT NULL PRIMARY KEY,
    name VARCHAR(50)
);

CREATE TABLE IF NOT EXISTS song(
    rid VARCHAR(36) NOT NULL PRIMARY KEY,
    recording_date VARCHAR(20) NULL,
    isrc VARCHAR(12) NULL,
    country VARCHAR(255) NULL,
    gid VARCHAR(36) NOT NULL,
    name VARCHAR(100),
    FOREIGN KEY (gid) REFERENCES genre(gid)
);

CREATE TABLE IF NOT EXISTS made_by (
    rid VARCHAR(36) NOT NULL,
    maker_mid VARCHAR(36) NOT NULL,
    PRIMARY KEY (rid, maker_mid),
    FOREIGN KEY (rid)  REFERENCES song(rid) ON DELETE CASCADE,
    FOREIGN KEY (maker_mid) REFERENCES music_maker(mid) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS users (
    uid      SERIAL       PRIMARY KEY,
    email    VARCHAR(255) NOT NULL UNIQUE,
    password VARCHAR(255) NOT NULL,
    first_name VARCHAR(100),
    last_name VARCHAR(100),
    favorite_genre_gid VARCHAR(36),
    FOREIGN KEY (favorite_genre_gid) REFERENCES genre(gid) ON DELETE SET NULL
);

CREATE TABLE IF NOT EXISTS playlist (
    playlist_id SERIAL       PRIMARY KEY,
    uid         INT          NOT NULL,
    name        VARCHAR(100) NOT NULL,
    description VARCHAR(500) NULL,
    created_at  TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (uid) REFERENCES users(uid) ON DELETE CASCADE,
    UNIQUE (uid, name)
);


CREATE TABLE IF NOT EXISTS analytics (
    uid           INT          PRIMARY KEY,
    top_genre_gid VARCHAR(36)  NULL,
    top_location  VARCHAR(255) NULL,
    updated_at    TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (uid)           REFERENCES users(uid)  ON DELETE CASCADE,
    FOREIGN KEY (top_genre_gid) REFERENCES genre(gid)  ON DELETE SET NULL
);


CREATE OR REPLACE FUNCTION create_analytics_for_user() RETURNS trigger AS $$
BEGIN
    INSERT INTO analytics (uid) VALUES (NEW.uid);
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_users_create_analytics ON users;
CREATE TRIGGER trg_users_create_analytics
AFTER INSERT ON users
FOR EACH ROW EXECUTE FUNCTION create_analytics_for_user();

-- Contains (Playlist M:N Song) and Likes (User M:N Song) junction tables
CREATE TABLE IF NOT EXISTS playlist_song (playlist_id INTEGER NOT NULL REFERENCES playlist(playlist_id) ON DELETE CASCADE, rid VARCHAR(36) NOT NULL REFERENCES song(rid) ON DELETE CASCADE, position INTEGER NOT NULL CHECK (position > 0), added_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP, PRIMARY KEY (playlist_id, rid), CONSTRAINT playlist_position_unique UNIQUE (playlist_id, position) DEFERRABLE INITIALLY DEFERRED);
CREATE TABLE IF NOT EXISTS liked_song (uid INTEGER NOT NULL REFERENCES users(uid) ON DELETE CASCADE, rid VARCHAR(36) NOT NULL REFERENCES song(rid) ON DELETE CASCADE, liked_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP, PRIMARY KEY (uid, rid));
CREATE INDEX IF NOT EXISTS idx_playlist_song_rid ON playlist_song(rid);
CREATE INDEX IF NOT EXISTS idx_liked_song_rid ON liked_song(rid);

CREATE OR REPLACE VIEW v_playlist_summary AS
SELECT p.playlist_id, p.uid, p.name, p.description, p.created_at,
       COUNT(ps.rid) AS song_count
FROM playlist p
LEFT JOIN playlist_song ps ON ps.playlist_id = p.playlist_id
GROUP BY p.playlist_id, p.uid, p.name, p.description, p.created_at;

