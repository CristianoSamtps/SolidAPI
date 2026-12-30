using SolidApi.Database;

namespace SolidApi.Repositories;

public class DiscoveryRepository
{
    private readonly SolidDatabase _database;

    public DiscoveryRepository(SolidDatabase database)
    {
        _database = database;
    }

    public List<string> GetApplications()
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        
        command.CommandText = @"SELECT ResourceName FROM Applications";
        using var reader = command.ExecuteReader();

        var appList = new List<string>();
        while(reader.Read())
        {
            appList.Add($"/api/solid/{reader.GetString(0)}");
        }
        return appList;
    }

    public List<string> GetChannels(string? app)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"SELECT a.ResourceName, c.ResourceName
        FROM Channels c
        JOIN Applications a ON a.Id = c.ApplicationId
        WHERE ($app IS NULL OR a.ResourceName = $app)";

        //"usa a app; se for null, usa o vazio da base de dados"
        command.Parameters.AddWithValue("$app", (object?)app ?? DBNull.Value);

        using var reader = command.ExecuteReader();

        var channelList = new List<string>();
        while(reader.Read())
        {
            channelList.Add($"/api/solid/{reader.GetString(0)}/{reader.GetString(1)}");
        }
        return channelList;
    }

    public List<string> GetDataRecords(string? app, string? channel)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"SELECT a.ResourceName, c.ResourceName, dr.ResourceName
        FROM Channels c
        JOIN Applications a ON a.Id = c.ApplicationId
        JOIN DataRecords dr ON dr.ChannelId = c.id
        WHERE ($app IS NULL OR a.ResourceName = $app) AND ($channel IS NULL OR c.ResourceName = $channel)";

        command.Parameters.AddWithValue("$app", (object?)app ?? DBNull.Value);
        command.Parameters.AddWithValue("$channel", (object?)channel ?? DBNull.Value);

        using var reader = command.ExecuteReader();

        var channelDtr = new List<string>();
        while(reader.Read())
        {
            channelDtr.Add($"/api/solid/{reader.GetString(0)}/{reader.GetString(1)}/{reader.GetString(2)}");
        }
        return channelDtr;
    }
}
