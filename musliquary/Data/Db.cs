using Npgsql;

namespace musliquary.Data;

public class Db
{
    private readonly NpgsqlDataSource _dataSource;

    // Reads the connection string from appsettings or docker-compose
    public Db(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection");
        _dataSource = NpgsqlDataSource.Create(connectionString);
    }

    // Each page opens its own connection and closes it when done
    public NpgsqlConnection CreateConnection()
    {
        return _dataSource.CreateConnection();
    }
}
