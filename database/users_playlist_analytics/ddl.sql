

CREATE TABLE IF NOT EXISTS users (
    uid      SERIAL       PRIMARY KEY,
    email    VARCHAR(255) NOT NULL UNIQUE,
    password VARCHAR(255) NOT NULL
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
