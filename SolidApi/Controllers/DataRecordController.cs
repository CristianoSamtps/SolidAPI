using Microsoft.AspNetCore.Mvc;
using SolidApi.Models;
using SolidApi.Services;

namespace SolidApi.Controllers;

/// <summary>
/// Data-record: consultar e apagar (no URI do data-record).
/// O GET também responde ao discovery (devolve sempre [], um data-record não tem filhos).
/// O POST em /api/solid/{app}/{channel} (criar) está no ChannelItemsController.
/// Não há PUT: os data-records são imutáveis.
/// </summary>
[ApiController]
[Route("api/solid")]
[Produces("application/json")]
public class DataRecordController : ControllerBase
{
    private readonly DataRecordService _records;
    private readonly DiscoveryService _discovery;
    private readonly NotificationService _notifications;

    public DataRecordController(DataRecordService records, DiscoveryService discovery, NotificationService notifications)
    {
        _records = records;
        _discovery = discovery;
        _notifications = notifications;
    }

    /// <summary>
    /// Devolve um data-record; com o header solid-discovery devolve [].
    /// </summary>
    /// <remarks>
    /// Um data-record não pode conter outros recursos, por isso qualquer discovery
    /// válido (application, channel, data-record ou subscription) devolve [] com 200.
    /// </remarks>
    /// <param name="application">resource-name da aplicação.</param>
    /// <param name="channel">resource-name do canal.</param>
    /// <param name="record">resource-name do data-record.</param>
    /// <param name="discovery">Opcional: application, channel, data-record ou subscription.</param>
    /// <response code="200">O data-record, ou [] no caso do discovery.</response>
    /// <response code="400">Valor de solid-discovery inválido.</response>
    /// <response code="404">A aplicação, o canal ou o data-record não existem.</response>
    [HttpGet("{application}/{channel}/{record}")]
    [ProducesResponseType(typeof(DataRecordResource), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetDataRecord(
        string application,
        string channel,
        string record,
        [FromHeader(Name = "solid-discovery")] string? discovery)
    {
        DataRecordResource dataRecord = _records.Get(application, channel, record);

        if (discovery != null)
        {
            // Valida o tipo pedido (400 se for inválido); a lista fica sempre vazia
            _discovery.Find(discovery, application, channel);
            return Ok(new List<string>());
        }

        return Ok(dataRecord);
    }

    /// <summary>
    /// Apaga um data-record.
    /// </summary>
    /// <param name="application">resource-name da aplicação.</param>
    /// <param name="channel">resource-name do canal.</param>
    /// <param name="record">resource-name do data-record.</param>
    /// <response code="204">Data-record apagado.</response>
    /// <response code="404">A aplicação, o canal ou o data-record não existem.</response>
    [HttpDelete("{application}/{channel}/{record}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDataRecord(
        string application,
        string channel,
        string record)
    {
        var deletedRecord = _records.Delete(application, channel, record);

        await _notifications.NotifyAsync(
            application,
            channel,
            2,
            deletedRecord);

        return NoContent();
    }
}
