using SolidApi.Helpers;
using SolidApi.Models;
using SolidApi.Repositories;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace SolidApi.Services;

/// <summary>
/// Regras de negócio dos data-records.
/// Os erros são exceções que o SolidExceptionHandler converte: ArgumentException -> 400, KeyNotFoundException -> 404.
/// Os data-records são imutáveis: não há Update.
/// </summary>
public class DataRecordService
{
    public static readonly string[] ValidContentTypes = { "application/json", "application/xml", "text/plain" };

    private readonly DataRecordRepository _records;
    private readonly ChannelRepository _channels;

    public DataRecordService(DataRecordRepository records, ChannelRepository channels)
    {
        _records = records;
        _channels = channels;
    }

    /// <summary>
    /// Cria um data-record no canal. Se o nome vier vazio ou já existir no canal, gera um nome único.
    /// Devolve o path e o recurso gravado.
    /// </summary>
    public (string Path, DataRecordResource Resource) Create(string app, string channel, ResourceRequest request)
    {
        // res-type obrigatório e tem de ser "data-record"
        if (request.ResType != "data-record")
            throw new ArgumentException("res-type obrigatório: use \"data-record\" para criar um data-record.");

        // O canal (e a aplicação) têm de existir
        if (!_channels.Exists(app, channel))
            throw new KeyNotFoundException("Canal não encontrado.");

        // content-type só pode ser um dos três formatos do enunciado
        if (request.ContentType == null || !ValidContentTypes.Contains(request.ContentType))
            throw new ArgumentException(
                "content-type inválido: use application/json, application/xml ou text/plain.");

        // content obrigatório
        if (request.Content == null)
            throw new ArgumentException("content obrigatório.");
        // O content tem de estar de acordo com o content-type
        ValidateContent(request.ContentType, request.Content);

        // Nome vazio, repetido ou "subs" (reservado para as subscrições) -> gerar um nome único
        string name = request.ResourceName?.Trim() ?? "";

        if (name.Contains('/'))
            throw new ArgumentException("resource-name não pode conter '/'.");

        if (name == "" || name == "subs" || _records.Exists(app, channel, name))
        {
            do
            {
                name = "dr-" + Guid.NewGuid().ToString("N")[..8];
            }
            while (_records.Exists(app, channel, name));
        }

        // Gravar com o dt-creation gerado pelo middleware (hora local).
        // dt-expiration vazio = não expira; data inválida ou no passado -> 400
        var record = new DataRecordResource
        {
            ResourceName = name,
            ContentType = request.ContentType,
            Content = request.Content,
            DtCreation = Clock.NowIso(),
            DtExpiration = Clock.NormalizeExpiration(request.DtExpiration) ?? ""
        };

        if (!_records.Create(app, channel, record))
            throw new KeyNotFoundException("Canal não encontrado.");

        // TODO (notificações): avisar as subscriptions de criação (evt = 1) do canal

        // Devolver o que ficou gravado na BD
        return ($"/api/solid/{app}/{channel}/{name}", Get(app, channel, name));

    }

    /// <summary>Devolve o data-record ou 404.</summary>
    public DataRecordResource Get(string app, string channel, string record) =>
        _records.GetByName(app, channel, record)
        ?? throw new KeyNotFoundException("Data-record não encontrado.");

    /// <summary>Apaga o data-record e devolve-o tal como estava.</summary>
    public DataRecordResource Delete(string app, string channel, string record)
    {
        DataRecordResource existing = Get(app, channel, record);

        if (!_records.Delete(app, channel, record))
            throw new KeyNotFoundException("Data-record não encontrado.");

        // TODO (notificações): avisar as subscriptions de eliminação (evt = 2) do canal.
        // Fica aqui (e não no controller) para servir também a expiração automática.

        return existing;
    }

    // Verifica se o content é JSON ou XML válido, conforme o content-type.
    // text/plain aceita qualquer texto.
    private static void ValidateContent(string contentType, string content)
    {
        if (contentType == "application/json")
        {
            try
            {
                using JsonDocument json = JsonDocument.Parse(content);
            }
            catch (JsonException)
            {
                throw new ArgumentException("content não é JSON válido.");
            }
        }
        else if (contentType == "application/xml")
        {
            try
            {
                XDocument.Parse(content);
            }
            catch (XmlException)
            {
                throw new ArgumentException("content não é XML válido.");
            }
        }
    }
}

