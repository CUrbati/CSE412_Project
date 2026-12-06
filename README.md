# CSE412_Project

# Requirments
- Docker Compose
    - https://docs.docker.com/compose/install/
- Docker
    - https://docs.docker.com/desktop/
- .NET 10 SDK (VERSION 10.0.114)
    - https://dotnet.microsoft.com/en-us/download/dotnet/10.0
- Git
    - https://git-scm.com/install/

# Verify Installation
```
docker --version
docker compsoe version
dotnet --version
git --version
```
# How to Use
## Step 1
Configure .env 
```
POSTGRES_PASSWORD=example

PGADMIN_EMAIL=example
PGADMIN_PASSWORD=example
```
## Step 2
From the project root, run:
```
docker compose up --build -d
```

This starts three containers:
- PostgresSQL 17
- pgAdmin4
- ASP/NET Core MVC (.NET 10)

## Sample data and demo login
On a fresh database the containers load the schema, 300 sample songs with artists and bands, five sample users with playlists, and sample playlist songs and likes automatically. The files run in this order:
1. database/init.sql (tables, trigger and view)
2. database/seed.sql (genres, artists, bands, songs)
3. database/users_playlist_analytics/data.sql (users and playlists)
4. database/playlist_song_liked_song/data.sql (playlist songs and likes)

Demo logins for the web app (andrew@asu.edu already has three sample playlists):

| Email | Password |
|-------|----------|
| andrew@asu.edu | Guest1234 |
| guest@asu.edu | Guest1234 |

The initialization files only run when the database volume is first created. To reload everything from scratch (this deletes local data):
```
docker compose down -v
docker compose up --build -d
```

To regenerate the song data, run `python3 database/data.py`. It writes database/synthetic_seed.sql. Remove its TRUNCATE line and save it as database/seed.sql.

## Step 3
Verify containers
```
docker compose ps
```
All containers should be running and report healthy.

## Step 4
Access the Applications

| Service | Address|
|---------|--------|
| MVC Web Application | http://localhost:8080|
|---------|--------|
| pgAdmin | http://localhost:5050|
|---------|--------|
| Postgres | localhost:5432 |
|---------|--------|

## Connecting pgAdmin to PostgreSql
1. Open http://localhost:5050
1. Log in with the PGADMIN_EMAIL and PGADMIN_PASSWORD from .env.
1. Right click Servers -> Register -> Server
1. Enter the following connection information:

| Setting | Value |
|---------|-------|
| Name    | Your choice|
|---------|-------|
| Port    | 5432  |
|---------|-------|
| Maintenance Database | musliquary_db |
|---------|-------|
| Username | postgres |
|---------|-------|
| Password | POSTGRES_PASSWORD |
|---------|-------|

## Common Docker Commands
### Start conainers:
```
docker compose up -d
```
### Rebuild and start containers: 
```
docker compose up --build -d
```
### Stop and remove containers: 
```
docker compose down
```
### Check container status:
```
docker compose ps
```

### View Container logs:
```
docker compose logs
```

### View specific container logs:
```
docker compose logs -f {container name}
```

## Database Management
To access PostgreSql through the terminal directly:
```
docker exec -it postgres_cse412 psql -U postgres -d musliquary_db
```
## Important Notes
- docker compose down stops and removes containers without deleteing named volumes.
- Do not run docker compose down -v unless you want to delete the local database and pgAdmin volumes.
- Docker is slow so the first build might take a bit.
- Each developer basically has their own database, unless we want to host the db at some point. 
