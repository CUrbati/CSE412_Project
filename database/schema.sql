CREATE TABLE IF NOT EXISTS music_maker(

    mid VARCHAR(36) PRIMARY KEY,
    name VARCHAR(255) NOT NULL,
    country VARCHAR(255) NOT NULL

)

CREATE TABLE IF NOT EXISTS artist(

    mid VARCHAR(36) PRIMARY KEY,
    gender VARCHAR(10) NULL,
    birth_date DATE NULL,
    FOREIGN KEY (mid) REFERENCES music_maker(mid) ON DELETE CASCADE

)

CREATE TABLE IF NOT EXISTS band(

    mid VARCHAR(36) PRIMARY KEY,
    formed_date DATE NULL,
    FOREIGN KEY (mid) REFERENCES music_maker(mid) ON DELETE CASCADE
)
/*
    This table represents the many-to-many relationship between bands and artisit.
    The band requires an artist to be a part of it, and an artist can be part of multiple bands.
*/
CREATE TABLE IF NOT EXISTS part_of (

    begin_date DATE NULL,
    end_date DATE NULL,

    band_mid VARCHAR(36),
    artist_mid VARCHAR(36),

    PRIMARY KEY (band_mid, artist_mid),
    FOREIGN KEY (band_mid) REFERENCES band(mid) ON DELETE CASCADE,
    FOREIGN KEY (artist_mid) REFERENCES artist(mid) ON DELETE CASCADE
)
