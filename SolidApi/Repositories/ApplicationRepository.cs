using SolidApi.Database;
using SolidApi.Models;

namespace SolidApi.Repositories;

/// <summary>
/// Acesso à tabela Applications.
/// </summary>
public class ApplicationRepository
{
    private readonly SolidDatabase _database;

    public ApplicationRepository(SolidDatabase database)
    {
        _database = database;
    }

    // Consultar uma application pelo nome
    public ApplicationResource? GetByName(string resourceName)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            SELECT ResourceName, ResourceDesc, DtCreation
            FROM Applications
            WHERE ResourceName = $name;
        ";

        command.Parameters.AddWithValue("$name", resourceName);

        using var reader = command.ExecuteReader();

        if (!reader.Read())
            return null;

        // Cria o objeto, preenche-o com os valores da linha que veio da BD e entrega-o a quem chamou o GetByName, transforma uma linha da tabela num objeto C#
        return new ApplicationResource
        {
            ResourceName = reader.GetString(0),
            ResourceDesc = reader.IsDBNull(1) ? null : reader.GetString(1),
            DtCreation = reader.GetString(2)
        };
    }

    public bool Create(string? resourceDesc, string resourceName, string resourceDtCreation)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            INSERT INTO Applications (ResourceName,ResourceDesc,DtCreation)
            VALUES($name,$desc,$dtCreation);
        ";

        command.Parameters.AddWithValue("$name", resourceName);
        command.Parameters.AddWithValue("$desc", (object?)resourceDesc ?? DBNull.Value);
        command.Parameters.AddWithValue("$dtCreation", resourceDtCreation);

        int rowsAffected = command.ExecuteNonQuery();
        return rowsAffected > 0;
    }

    public bool UpdateDesc(string? resourceDesc, string resourceName)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            UPDATE Applications 
            SET ResourceDesc = $desc 
            WHERE ResourceName = $name;
        ";
        command.Parameters.AddWithValue("$desc", (object?)resourceDesc ?? DBNull.Value);
        command.Parameters.AddWithValue("$name", resourceName);

        int rowsAffected = command.ExecuteNonQuery();
        return rowsAffected > 0;
    }

    public bool Delete(string resourceName)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            DELETE FROM Applications
            WHERE ResourceName = $name;
        ";
        command.Parameters.AddWithValue("$name", resourceName);

        int rowsAffected = command.ExecuteNonQuery();
        return rowsAffected > 0;
    }

    //Exists para ser usado pelo post e nao criar algo que já existe
    public bool Exists(string resourceName) => GetByName(resourceName) != null;

}
