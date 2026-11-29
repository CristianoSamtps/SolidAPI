using SolidApi.Database;
using SolidApi.Models;

namespace SolidApi.Repositories;

/// <summary>
/// Acesso à tabela Channels. Os canais são sempre identificados pelo
/// resource-name da aplicação e do canal (os Id da BD nunca saem daqui).
/// </summary>
public class ChannelRepository
{
    private readonly SolidDatabase _database;

    public ChannelRepository(SolidDatabase database)
    {
        _database = database;
    }

    // Consultar um canal pelo nome, dentro da aplicação
    public ChannelResource? GetByName(string app, string channel)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            SELECT c.ResourceName, c.ResourceDesc, c.DtCreation
            FROM Channels c
            JOIN Applications a ON a.Id = c.ApplicationId
            WHERE a.ResourceName = $app
              AND c.ResourceName = $channel;";

        command.Parameters.AddWithValue("$app", app);
        command.Parameters.AddWithValue("$channel", channel);

        using var reader = command.ExecuteReader();

        if (!reader.Read())
            return null;

        return new ChannelResource
        {
            ResourceName = reader.GetString(0),
            ResourceDesc = reader.IsDBNull(1) ? null : reader.GetString(1),
            DtCreation = reader.GetString(2)
        };
    }

    // Verificar se já existe um canal com aquele nome na aplicação
    public bool Exists(string app, string channel) => GetByName(app, channel) != null;

    // Criar um canal; devolve false se a aplicação não existir
    public bool Create(string app, ChannelResource channel)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        // INSERT ... SELECT: se a aplicação não existir não insere nada (0 linhas)
        command.CommandText = @"
            INSERT INTO Channels (ApplicationId, ResourceName, ResourceDesc, DtCreation)
            SELECT Id, $name, $desc, $creation
            FROM Applications
            WHERE ResourceName = $app;";

        command.Parameters.AddWithValue("$app", app);
        command.Parameters.AddWithValue("$name", channel.ResourceName);
        command.Parameters.AddWithValue("$desc", (object?)channel.ResourceDesc ?? DBNull.Value);
        command.Parameters.AddWithValue("$creation", channel.DtCreation);

        return command.ExecuteNonQuery() > 0;
    }

    // Atualizar a descrição de um canal; devolve false se o canal não existir
    public bool UpdateDesc(string app, string channel, string? desc)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            UPDATE Channels
            SET ResourceDesc = $desc
            WHERE ResourceName = $channel
              AND ApplicationId = (SELECT Id FROM Applications WHERE ResourceName = $app);";

        command.Parameters.AddWithValue("$app", app);
        command.Parameters.AddWithValue("$channel", channel);
        command.Parameters.AddWithValue("$desc", (object?)desc ?? DBNull.Value);

        return command.ExecuteNonQuery() > 0;
    }

    // Apagar um canal (os data-records e subscriptions vão em cascata);
    // devolve false se o canal não existir
    public bool Delete(string app, string channel)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            DELETE FROM Channels
            WHERE ResourceName = $channel
              AND ApplicationId = (SELECT Id FROM Applications WHERE ResourceName = $app);";

        command.Parameters.AddWithValue("$app", app);
        command.Parameters.AddWithValue("$channel", channel);

        return command.ExecuteNonQuery() > 0;
    }
}
