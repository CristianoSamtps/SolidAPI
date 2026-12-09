using SolidApi.Database;
using SolidApi.Models;

namespace SolidApi.Repositories;

/// <summary>
/// Acesso à tabela DataRecords.
/// Os data-records são sempre identificados pelo resource-name da aplicação, do canal e do próprio data-record
/// (os Id da BD nunca saem daqui).
/// </summary>
public class DataRecordRepository
{
    private readonly SolidDatabase _database;

    public DataRecordRepository(SolidDatabase database)
    {
        _database = database;
    }

    // Consultar um data-record pelo nome, dentro do canal
    public DataRecordResource? GetByName(string app, string channel, string record)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            SELECT d.ResourceName, d.ContentType, d.Content, d.DtCreation, d.DtExpiration
            FROM DataRecords d
            JOIN Channels c ON c.Id = d.ChannelId
            JOIN Applications a ON a.Id = c.ApplicationId
            WHERE a.ResourceName = $app
              AND c.ResourceName = $channel
              AND d.ResourceName = $record;";

        command.Parameters.AddWithValue("$app", app);
        command.Parameters.AddWithValue("$channel", channel);
        command.Parameters.AddWithValue("$record", record);

        using var reader = command.ExecuteReader();

        if (!reader.Read())
            return null;

        return new DataRecordResource
        {
            ResourceName = reader.GetString(0),
            ContentType = reader.GetString(1),
            Content = reader.GetString(2),
            DtCreation = reader.GetString(3),

            // NULL na BD = não expira; para o cliente aparece vazio
            DtExpiration = reader.IsDBNull(4) ? "" : reader.GetString(4)
        };
    }

    // Verificar se já existe um data-record com aquele nome no canal
    public bool Exists(string app, string channel, string record) =>
        GetByName(app, channel, record) != null;

    // Criar um data-record; devolve false se o canal não existir
    public bool Create(string app, string channel, DataRecordResource record)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        // Se o canal não existir não insere nada 
        command.CommandText = @"
            INSERT INTO DataRecords (ChannelId, ResourceName, ContentType, Content, DtCreation, DtExpiration)
            SELECT c.Id, $name, $contentType, $content, $creation, $expiration
            FROM Channels c
            JOIN Applications a ON a.Id = c.ApplicationId
            WHERE a.ResourceName = $app
              AND c.ResourceName = $channel;";

        command.Parameters.AddWithValue("$app", app);
        command.Parameters.AddWithValue("$channel", channel);
        command.Parameters.AddWithValue("$name", record.ResourceName);
        command.Parameters.AddWithValue("$contentType", record.ContentType);
        command.Parameters.AddWithValue("$content", record.Content);
        command.Parameters.AddWithValue("$creation", record.DtCreation);
        
        // dt-expiration vazio = NULL na BD (não expira)
        command.Parameters.AddWithValue("$expiration",
            record.DtExpiration == "" ? DBNull.Value : record.DtExpiration);

        return command.ExecuteNonQuery() > 0;
    }

    // Apagar um data-record; devolve false se não existir
    public bool Delete(string app, string channel, string record)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            DELETE FROM DataRecords
            WHERE ResourceName = $record
              AND ChannelId = (
                  SELECT c.Id
                  FROM Channels c
                  JOIN Applications a ON a.Id = c.ApplicationId
                  WHERE a.ResourceName = $app
                    AND c.ResourceName = $channel);";

        command.Parameters.AddWithValue("$app", app);
        command.Parameters.AddWithValue("$channel", channel);
        command.Parameters.AddWithValue("$record", record);

        return command.ExecuteNonQuery() > 0;
    }

    // Listar os data-records cujo dt-expiration já passou (app, canal e nome de cada um).
    // As datas estão todas no formato yyyy-MM-ddTHH:mm:ss, por isso comparar texto funciona
    public List<(string App, string Channel, string Record)> GetExpired(string now)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            SELECT a.ResourceName, c.ResourceName, d.ResourceName
            FROM DataRecords d
            JOIN Channels c ON c.Id = d.ChannelId
            JOIN Applications a ON a.Id = c.ApplicationId
            WHERE d.DtExpiration IS NOT NULL
              AND d.DtExpiration <> ''
              AND d.DtExpiration <= $now;";

        command.Parameters.AddWithValue("$now", now);

        var expired = new List<(string App, string Channel, string Record)>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            expired.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));

        return expired;
    }
}
