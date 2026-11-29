using Microsoft.AspNetCore.Mvc;
using SolidApi.Models;
using SolidApi.Services;

namespace SolidApi.Controllers;

/// <summary>
/// POST /api/solid/{app}/{channel}: cria um filho do canal.
/// O enunciado usa o mesmo URI para criar data-records e subscrições, por isso
/// existe só esta ação, que decide pelo res-type e chama o serviço certo.
/// </summary>
[ApiController]
[Route("api/solid/{app}/{channel}")]
public class ChannelItemsController : ControllerBase
{
    private readonly SubscriptionService _subscriptions;

    public ChannelItemsController(SubscriptionService subscriptions)
    {
        _subscriptions = subscriptions;
    }

    /// <summary>
    /// Cria um data-record ou uma subscription no canal, conforme o res-type do pedido.
    /// </summary>
    /// <remarks>
    /// res-type "data-record": content-type, content e dt-expiration (opcional).
    /// res-type "subscription": evt (1 = criação, 2 = eliminação), endpoint (URL HTTP ou broker MQTT)
    /// e dt-expiration (opcional). Se o resource-name vier vazio ou repetido, o middleware gera um.
    /// A subscription criada fica em /api/solid/{app}/{channel}/subs/{nome} (header Location).
    /// </remarks>
    /// <param name="app">resource-name da aplicação.</param>
    /// <param name="channel">resource-name do canal (pai).</param>
    /// <param name="body">Corpo do recurso a criar; o res-type decide o tipo.</param>
    /// <response code="201">Recurso criado, tal como ficou gravado.</response>
    /// <response code="400">res-type inválido ou propriedades inválidas (evt, endpoint, dt-expiration).</response>
    /// <response code="404">A aplicação ou o canal não existem.</response>
    /// <response code="409">Conflito com os dados já gravados.</response>
    /// <response code="501">Criação de data-records ainda não implementada.</response>
    [HttpPost]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(SubscriptionResource), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(DataRecordResource), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status501NotImplemented)]
    public IActionResult Create(string app, string channel, [FromBody] ResourceRequest body)
    {
        switch (body.ResType)
        {
            case "subscription":
                var subscription = new SubscriptionResource
                {
                    ResourceName = body.ResourceName ?? "",
                    Evt = body.Evt ?? 0,
                    Endpoint = body.Endpoint,
                    DtExpiration = body.DtExpiration ?? ""
                };
                var created = _subscriptions.Create(app, channel, subscription);
                return Created(created.Path, created.Resource);

            case "data-record":
                // TODO (data-records): chamar aqui o DataRecordService.Create
                return StatusCode(501, new { error = "Criação de data-records ainda não implementada." });

            default:
                return BadRequest(new { error = "res-type deve ser data-record ou subscription neste nível." });
        }
    }
}
