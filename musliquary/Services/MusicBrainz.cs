using System.Net;
using System.Reflection.Metadata;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Transactions;
using musliquary.Data;
using musliquary.Models;
using Npgsql;
using NpgsqlTypes;

public class MusicBrainz
{
    private readonly Db db;
    
    public MusicBrainz(Db db)
    {
        this.db = db;
    }


    public async Task fillInMadeBy(string mid, string rid)
    {
        if(!string.IsNullOrWhiteSpace(mid) || !string.IsNullOrWhiteSpace(rid))
        {
            string sqlMadeBy = """
            
            INSERT INTO made_by (rid, maker_mid) VALUES
            (@rid, @mid) ON CONFLICT (rid, maker_mid) DO NOTHING;

            """;
            await using var connection = db.CreateConnection();

            await connection.OpenAsync();

            await using var madeByCommand = new NpgsqlCommand(sqlMadeBy, connection);

            madeByCommand.Parameters.Add("rid", NpgsqlDbType.Varchar)
                .Value = (object?) rid;

            madeByCommand.Parameters.Add("mid", NpgsqlDbType.Varchar)
            .Value = (object?) mid;

            int insert = await madeByCommand.ExecuteNonQueryAsync();  
        }



    }

    public async Task insertSong(MiniArtist artist)
    {
        
        if(artist.Mid == " " || artist.Mid == null)
        {
            Console.WriteLine("Ooops, we had an issue");
            return;
        }

        string url = $"https://musicbrainz.org/ws/2/recording?query=arid:{artist.Mid}+AND+isrc:*&fmt=json&limit=10";

        using HttpClient client = new HttpClient();

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "CSE412MusicApp/1.0 (curbati@asu.edu)");

        client.Timeout = TimeSpan.FromSeconds(30);

        const int retireAmount = 5;

        int attempts = 0;

        string json_data = "";

        for (int attempt = 1; attempt <= retireAmount; attempt++)
        {
            try
            {
                using var response = await client.GetAsync(url);

                Console.WriteLine($"Status: {response.StatusCode}");
                Console.WriteLine($"Content: {response.Content.Headers.ContentType}");

                json_data= await response.Content.ReadAsStringAsync();

                Console.WriteLine(json_data);

                response.EnsureSuccessStatusCode();

                break;


            }catch(HttpRequestException ex)
                when (ex.StatusCode != HttpStatusCode.Accepted
                    && attempt < retireAmount)
            {
                
                Console.WriteLine("MusicBrainz is failing");

                await Task.Delay(5000);


            }

            await Task.Delay(1500);

        }
        
        if(attempts >= 4)
        {
            
            Console.WriteLine("MusicBrainz hates us");
            return;

        }

        using JsonDocument doc = JsonDocument.Parse(json_data);

        List<SongDot> songs = doc.RootElement
            .GetProperty("recordings")
            .Deserialize<List<SongDot>>() ?? new(); 
        
        await using var connection = db.CreateConnection();

        await connection.OpenAsync();



        string sqlFindgenre = """
        
        SELECT gid FROM genre WHERE
        name LIKE @name LIMIT 1;

        """;



        string sqlSong ="""
        INSERT INTO song (rid, recording_date, isrc, country, gid, name)
        VALUES (@rid, @recording_date, @isrc, @country, @gid, @name)
        ON CONFLICT (rid) DO NOTHING;
        """;

        foreach(var song in songs)
        {

            string? gid = "911c7bbb-172d-4df8-9478-dbff4296e791";
            
            var tagsOrdered = song.tags?
            .OrderByDescending(c => c.count)
            .ToList() ?? new();

            foreach(var tag in tagsOrdered)
            {
                

                await using var genCommand = new NpgsqlCommand(sqlFindgenre, connection);

                genCommand.Parameters.AddWithValue("name", $"%{tag.name}%");

                var temp = (await genCommand.ExecuteScalarAsync())?.ToString();

                if(gid != null)
                {
                    Console.WriteLine($"Gid:{gid}");
                    gid = temp;
                    break;

                }
                
            }
            
            //Get country
            await using var getCountry = new NpgsqlCommand(
                $"""
                SELECT country FROM music_maker WHERE mid='{artist.Mid}' 
                """,
                connection
            );

            string? country = (await getCountry.ExecuteScalarAsync()) as string;


            await using var songCommand = new NpgsqlCommand(sqlSong, connection);

            //Something dumb is happening. gid is some how becoming null. 
            if(string.IsNullOrWhiteSpace(gid))
            {
                gid = "911c7bbb-172d-4df8-9478-dbff4296e791";
            }

            songCommand.Parameters.Add("gid", NpgsqlDbType.Varchar)
            .Value = (object?) gid;

            songCommand.Parameters.Add("name", NpgsqlDbType.Varchar)
            .Value = (object?) song.name ?? DBNull.Value;
            
            songCommand.Parameters.Add("rid", NpgsqlDbType.Varchar)
            .Value = (object?) song.rid;

            songCommand.Parameters.Add("recording_date", NpgsqlDbType.Varchar)
            .Value = (object?) song.releaseDate ?? DBNull.Value;

            songCommand.Parameters.Add("name", NpgsqlDbType.Varchar)
            .Value = (object?) song.name ?? DBNull.Value;

            songCommand.Parameters.Add("country", NpgsqlDbType.Varchar)
            .Value = (object?) country ?? DBNull.Value;

            songCommand.Parameters.Add("isrc", NpgsqlDbType.Varchar)
            .Value = (object?) song.isrcs?.FirstOrDefault() ?? DBNull.Value;

            int insert = await songCommand.ExecuteNonQueryAsync();

            await fillInMadeBy(artist.Mid, song.rid);


        }


    }

    public async Task insertGenre()
    {
        
        int offset = 0;
        int limit = 100;
        int sizeOfResponse = 100;

        while( sizeOfResponse >= limit)
        {
            
            string url = $"https://musicbrainz.org/ws/2/genre/all?fmt=json&limit=100&offset={offset}";

            using HttpClient client = new HttpClient();

            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "CSE412MusicApp/1.0 (curbati@asu.edu)");

            client.Timeout = TimeSpan.FromSeconds(30);

            const int retireAmount = 5;

            int attempts = 0;

            string json_data = "";

            for (int attempt = 1; attempt <= retireAmount; attempt++)
            {
                try
                {
                    using var response = await client.GetAsync(url);

                    Console.WriteLine($"Status: {response.StatusCode}");
                    Console.WriteLine($"Content: {response.Content.Headers.ContentType}");

                    json_data= await response.Content.ReadAsStringAsync();

                    Console.WriteLine(json_data);

                    response.EnsureSuccessStatusCode();

                    break;


                }catch(HttpRequestException ex)
                    when (ex.StatusCode != HttpStatusCode.Accepted
                        && attempt < retireAmount)
                {
                    
                    Console.WriteLine("MusicBrainz is failing genre");

                    await Task.Delay(5000);


                }

                await Task.Delay(1500);
            }
            
            if(attempts >= 4)
            {
                
                Console.WriteLine("MusicBrainz hates us");
                return;

            }

            using JsonDocument doc = JsonDocument.Parse(json_data);

            var gen = doc.RootElement
                .GetProperty("genres")
                .Deserialize<List<GenreDot>>() ?? new();

            sizeOfResponse = gen.Count;

            await using var connection = db.CreateConnection();

            await connection.OpenAsync();

            foreach(var genre in gen)
            {
                


                string sqlGen = """
                
                INSERT INTO genre (gid, name) VALUES
                (@gid, @name) ON CONFLICT (gid) DO NOTHING;
                
                """;

                await using var command =
                new NpgsqlCommand(sqlGen, connection);

                command.Parameters.Add("gid", NpgsqlDbType.Varchar)
                .Value = (object?) genre.gid;

                command.Parameters.Add("name", NpgsqlDbType.Varchar)
                .Value = (object?) genre.name;

                int insert = await command.ExecuteNonQueryAsync();

            }

            offset = offset + 100;

            await Task.Delay(1500);     

        }


    }

    public async Task insertAristsOrBand(MiniArtist artist)
    {
        
        if(artist.Mid == " " || artist.Mid == null)
        {
            Console.WriteLine("Ooops, we had an issue");
            return;
        }

        string url = $"https://musicbrainz.org/ws/2/artist/{artist.Mid}?fmt=json";

        using HttpClient client = new HttpClient();

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "CSE412MusicApp/1.0 (curbati@asu.edu)");

        client.Timeout = TimeSpan.FromSeconds(30);

        const int retireAmount = 5;

        int attempts = 0;

        string json_data = "";

        for (int attempt = 1; attempt <= retireAmount; attempt++)
        {
            try
            {
                using var response = await client.GetAsync(url);

                Console.WriteLine($"Status: {response.StatusCode}");
                Console.WriteLine($"Content: {response.Content.Headers.ContentType}");

                json_data= await response.Content.ReadAsStringAsync();

                Console.WriteLine(json_data);

                response.EnsureSuccessStatusCode();

                break;


            }catch(HttpRequestException ex)
                when (ex.StatusCode != HttpStatusCode.Accepted
                    && attempt < retireAmount)
            {
                
                Console.WriteLine("MusicBrainz is failing");

                await Task.Delay(5000);


            }

        }
        
        if(attempts >= 4)
        {
            
            Console.WriteLine("MusicBrainz hates us");
            return;

        }
        
        MusicMakersDOT maker = JsonSerializer.Deserialize<MusicMakersDOT>(json_data)
        ??  throw new Exception("Didn't deserialize.");

        await using var connection = db.CreateConnection();

        await connection.OpenAsync();

        await using var txn = await connection.BeginTransactionAsync();


        Console.WriteLine("Starting insert");

        string parentSql = """
        
        INSERT INTO music_maker (mid, name, country)
            VALUES (@mid, @name, @country)
            ON CONFLICT (mid) DO NOTHING;
            
        """;

        await using var command =
            new NpgsqlCommand(parentSql, connection, txn);

        command.Parameters.Add("mid", NpgsqlDbType.Varchar)
            .Value = (object?)maker.mid;

        command.Parameters.Add("name", NpgsqlDbType.Varchar)
            .Value = (object?)maker.name ?? DBNull.Value;

        command.Parameters.Add("country", NpgsqlDbType.Varchar)
            .Value = (object?)maker.country ?? DBNull.Value;
        

        int insert = await command.ExecuteNonQueryAsync();


        Console.WriteLine($"Row inserted? : {insert}");

        //See if the type of group and person
        if(maker.type == "Group")
        {
            string sqlBand = """
            
            INSERT INTO band (mid, formed_date)
            VALUES (@mid, @date)
            ON CONFLICT (mid) DO NOTHING;
            
            """;

            await using var bandCommand =
                new NpgsqlCommand(sqlBand, connection,txn);

            bandCommand.Parameters.Add("mid", NpgsqlDbType.Varchar)
            .Value = (object?)maker.mid ?? DBNull.Value;

            using JsonDocument doc = JsonDocument.Parse(json_data);

            //Get start date if exists.
            string stingDate = doc.RootElement
                .GetProperty("life-span")
                .GetProperty("begin")
                .GetString();

            maker.date = DateOnly.TryParseExact(
                stingDate, "yyyy-MM-dd", out var date) ? date : null;


            bandCommand.Parameters.Add("date", NpgsqlDbType.Date)
                .Value = (object?)maker.date ?? DBNull.Value;

            await bandCommand.ExecuteNonQueryAsync();
            await txn.CommitAsync();

            await createPartOfRelation(maker.mid);
        }
        else
        {
            
            string artistSql ="""
            
            INSERT INTO artist (mid, gender, birth_date)
            VALUES (@mid, @gender, @birth_date)
            ON CONFLICT (mid) DO NOTHING;
            
            """;

            await using var artistCommand = 
                new NpgsqlCommand(artistSql, connection, txn);

            artistCommand.Parameters.Add("mid", NpgsqlDbType.Varchar)
            .Value = (object?)maker.mid;

            artistCommand.Parameters.Add("gender", NpgsqlDbType.Varchar)
            .Value = (object?)maker.gender ?? DBNull.Value;

            using JsonDocument doc = JsonDocument.Parse(json_data);

            //Get start date if exists.
            string stingDate = doc.RootElement
                .GetProperty("life-span")
                .GetProperty("begin")
                .GetString();

            maker.date = DateOnly.TryParseExact(
                stingDate, "yyyy-MM-dd", out var date) ? date : null;


            artistCommand.Parameters.Add("birth_date", NpgsqlDbType.Date)
                .Value = (object?)maker.date ?? DBNull.Value;

            await artistCommand.ExecuteNonQueryAsync();
            await txn.CommitAsync();
        }

    }


    public async Task createPartOfRelation(string mid)
    {

        string url = $"https://musicbrainz.org/ws/2/artist/{mid}?inc=artist-rels&fmt=json";

        using HttpClient client = new HttpClient();

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "CSE412MusicApp/1.0 (curbati@asu.edu)");

        client.Timeout = TimeSpan.FromSeconds(30);

        const int retireAmount = 5;

        int attempts = 0;

        string json_data = "";

        for (int attempt = 1; attempt <= retireAmount; attempt++)
        {
            try
            {
                using var response = await client.GetAsync(url);

                Console.WriteLine($"Status: {response.StatusCode}");
                Console.WriteLine($"Content: {response.Content.Headers.ContentType}");

                json_data= await response.Content.ReadAsStringAsync();

                Console.WriteLine(json_data);

                response.EnsureSuccessStatusCode();

                break;


            }catch(HttpRequestException ex)
                when (ex.StatusCode != HttpStatusCode.Accepted
                    && attempt < retireAmount)
            {
                
                Console.WriteLine("MusicBrainz is failing");

                await Task.Delay(5000);


            }

        }
        
        if(attempts >= 4)
        {
            
            Console.WriteLine("MusicBrainz hates us");
            return;

        }

        using var doc = JsonDocument.Parse(json_data);

        var rel = doc.RootElement
            .GetProperty("relations")
            .Deserialize<List<BandDot>>() ?? new();

        await using var connection = db.CreateConnection();

        await connection.OpenAsync();

        foreach(var obj in rel)
        {
            
            if(obj.type != "member of band")
                continue;

            if(obj.direction != "backward")
                continue;

            if(obj.artist == null)
                continue;

            MiniArtist mini = new();

            mini.Mid = obj.artist.id;

            await insertAristsOrBand(mini);


            string sqlMakereal = 
            """
            INSERT INTO part_of (begin_date, end_date, band_mid, artist_mid)
            VALUES (@begin_date, @end_date, @band_mid, @artist_mid)
            ON CONFLICT (band_mid, artist_mid) DO NOTHING;
                    
            """;
            
            await using var partCommand = 
                new NpgsqlCommand(sqlMakereal, connection);

            partCommand.Parameters.Add("begin_date", NpgsqlDbType.Varchar)
            .Value = (object?) obj.begin ?? DBNull.Value;

            partCommand.Parameters.Add("end_date", NpgsqlDbType.Varchar)
            .Value = (object?) obj.end ?? DBNull.Value;

            partCommand.Parameters.Add("band_mid", NpgsqlDbType.Varchar)
            .Value = (object?) mid;

            partCommand.Parameters.Add("artist_mid", NpgsqlDbType.Varchar)
            .Value = (object?) mini.Mid;

            await partCommand.ExecuteNonQueryAsync();
            

        }



        //Help api fail less.
        await Task.Delay(1000);

    }

    ///Seeds the database with top 100 songs from ListenBrainz API
    /// https://listenbrainz.readthedocs.io/en/latest/users/api/statistics.html#get--1-stats-sitewide-recordings
    public async Task SeedData()
    {   

        await using var connection = db.CreateConnection();

        await connection.OpenAsync();

        string sqlCheck = "SELECT COUNT(*) FROM music_maker";

        await using var command = new NpgsqlCommand(sqlCheck, connection);

        long result = Convert.ToInt64(await command.ExecuteScalarAsync());

        if(result >= 50)
        {
            Console.WriteLine("We got top 50 already");
            return;
        }

        using HttpClient client = new HttpClient();

        //Turn this up or down to pull more artists and bands.
        //The api is slow, you have been warned.
        int limit = 10;

        string apiUrl = $"https://api.listenbrainz.org/1/stats/sitewide/artists?range=all_time&count={limit}";

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "CSE412MusicApp/1.0 (curbati@asu.edu)");

        client.Timeout = TimeSpan.FromSeconds(30);


        const int retireAmount = 5;

        string json_data = "";

        int attempts = 0;

        for (int attempt = 1; attempt <= retireAmount; attempt++)
        {
            Console.WriteLine($"Waiting for api response: {attempt}");
            
            try
            {
                json_data = await client.GetStringAsync(apiUrl);

                Console.WriteLine("First API passed");

                break;
            }
            catch(HttpRequestException ex)
                when (ex.StatusCode != System.Net.HttpStatusCode.Accepted && attempt < retireAmount)

            {
                await Task.Delay(5000);
                Console.WriteLine(ex);
            }

            attempts++;

        }

        if(attempts >= 4)
        {
            Console.WriteLine("Api is down");
            return;
        }


        await insertGenre();

        

        using JsonDocument doc = JsonDocument.Parse(json_data);

        List<MiniArtist>? list_of_songs = doc.RootElement
            .GetProperty("payload")
            .GetProperty("artists")
            .Deserialize <List<MiniArtist>>() ?? new();

        
        

        for(int i = 0; i < list_of_songs.Count; i++)
        {
            Console.WriteLine($"Name:{list_of_songs[i].Mid}");
            await insertAristsOrBand(list_of_songs[i]);
            await Task.Delay(1500);     
        }


        for(int i = 0; i < list_of_songs.Count; i++)
        {
            Console.WriteLine("Testing song");
            await insertSong(list_of_songs[i]);
            Console.WriteLine("Testing song success");  
            await Task.Delay(1500); 
        }



        

        

    }

    


}