#The following python script generates synthetic data to populate the genre, song, and makers table. 
import random
import uuid
from datetime import date, timedelta

random.seed(42)

NUM_GENRES = 30
NUM_SONGS = 300
NUM_MAKERS = 60
NUM_BANDS = 15

genres = [str(uuid.uuid4()) for _ in range(NUM_GENRES)]
makers = [str(uuid.uuid4()) for _ in range(NUM_MAKERS)]

def sql(value):
    if value is None:
        return "NULL"
    return "'" + str(value).replace("'", "''") + "'"

with open("synthetic_seed.sql", "w", encoding="utf-8") as f:

    f.write("TRUNCATE TABLE"
    "genre, music_maker, artist, band, part_of, song, playlist, made_by RESTART IDENTITY CASCADE;\n")


    # Genrate rows for genres table
    for gid in genres:
        f.write(
            f"INSERT INTO genre (gid) VALUES ({sql(gid)});\n"
        )

    # Generate rows for music maker table
    for i, mid in enumerate(makers):
        country = random.choice(["US", "GB", "CA", "AU"])
        f.write(
            f"INSERT INTO music_maker (mid, name, country) VALUES ({sql(mid)}, {sql('Artist ' + str(i+1))}, {sql(country)});\n"
        )

        #Generate Arist table
        if( i <= NUM_MAKERS - NUM_BANDS):
            birth_date = (
                date(1950, 1, 1)
                + timedelta(days=random.randint(0, 20000))
            ).isoformat()

            gender = random.choice(["Male", "Female", "Other"])

            f.write(
                f"INSERT INTO artist (mid, gender, birth_date) VALUES ({sql(mid)}, {sql(gender)}, {sql(birth_date)});\n"
            )

        #Generate Band table
        else:
            formed_date = (
                date(1970, 1, 1)
                + timedelta(days=random.randint(0, 20000))
            ).isoformat()

            f.write(
                f"INSERT INTO band (mid, formed_date) VALUES ({sql(mid)}, {sql(formed_date)});\n"
            )

    #Generate junction table Part_of for the many-to-many relationship between bands and artists
    for i in range(NUM_BANDS):
        band_mid = makers[NUM_MAKERS - NUM_BANDS + i]
        artist_mids = random.sample(makers[:NUM_MAKERS - NUM_BANDS], random.randint(1, 5))
        for artist_mid in artist_mids:
            f.write(
                f"INSERT INTO part_of (band_mid, artist_mid) VALUES ({sql(band_mid)}, {sql(artist_mid)});\n"
            )
    

    # Generate Song table rows
    for i in range(NUM_SONGS):
        rid = str(uuid.uuid4())
        gid = random.choice(genres)

        recording_date = (
            date(2000, 1, 1)
            + timedelta(days=random.randint(0, 9000))
        ).isoformat()

        isrc = f"USAAA{random.randint(0, 99):02d}{i:05d}"
        country = random.choice(["US", "GB", "CA", "AU"])

        
        if random.random() < 0.1:
            recording_date = None
        if random.random() < 0.1:
            isrc = None
        if random.random() < 0.1:
            country = None

        f.write(
            f"INSERT INTO song (rid, recording_date, isrc, country, gid) VALUES ({', '.join(sql(x) for x in [rid, recording_date, isrc, country, gid])});\n"
        )

        
        selected_makers = random.sample(
            makers, random.choice([1, 2])
        )
        # Create junction table for the made by relationship
        for mid in selected_makers:
            f.write(
                f"INSERT INTO made_by (rid, maker_mid) VALUES ({sql(rid)}, {sql(mid)});\n"
            )

