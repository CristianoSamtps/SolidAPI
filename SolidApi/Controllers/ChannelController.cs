using Microsoft.AspNetCore.Mvc;
using SolidApi.Models;
using SolidApi.Services;

namespace SolidApi.Controllers;

/// <summary>
/// Channel: criar (POST no URI da aplicação), consultar, atualizar e apagar
/// (no URI do canal). O GET do canal também responde ao discovery.
/// O POST em /api/solid/{app}/{channel} (criar filhos) está no ChannelItemsController.
/// </summary>
[ApiController]
[Route("api/solid")]
[Produces("application/json")]
public class ChannelController : ControllerBase
{
    private readonly ChannelService _channels;
    private readonly DiscoveryService _discovery;

    public ChannelController(ChannelService channels, DiscoveryService discovery)
    {
        _channels = channels;
        _discovery = discovery;
    }

    /// <summary>
    /// Cria um canal dentro de uma aplicação.
    /// </summary>
    /// <remarks>
    /// O res-type é obrigatório e tem de ser "channel". Se o resource-name vier vazio
    /// ou já existir na aplicação, o middleware gera um nome único. O dt-creation é
    /// sempre gerado pelo middleware. A resposta traz o canal tal como ficou gravado.
    /// </remarks>
    /// <param name="application">resource-name da aplicação (pai).</param>
    /// <param name="request">Corpo com res-type, resource-name (opcional) e resource-desc.</param>
    /// <response code="201">Canal criado; o header Location tem o path do canal.</response>
    /// <response code="400">res-type em falta ou diferente de "channel".</response>
    /// <response code="404">A aplicação não existe.</response>
    [HttpPost("{application}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ChannelResource), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult CreateChannel(string application, [FromBody] ResourceRequest request)
    {
        var created = _channels.Create(application, request);
        return Created(created.Path, created.Resource);
    }

    /// <summary>
    /// Devolve um canal; com o header solid-discovery devolve os paths encontrados dentro dele.
    /// </summary>
    /// <remarks>
    /// solid-discovery: data-record ou subscription devolve os filhos do canal
    /// (as subscriptions incluem o nó "subs"); application ou channel devolve [] com 200.
    /// </remarks>
    /// <param name="application">resource-name da aplicação.</param>
    /// <param name="channel">resource-name do canal.</param>
    /// <param name="discovery">Opcional: application, channel, data-record ou subscription.</param>
    /// <response code="200">O canal, ou a lista de paths no caso do discovery.</response>
    /// <response code="400">Valor de solid-discovery inválido.</response>
    /// <response code="404">A aplicação ou o canal não existem.</response>
    [HttpGet("{application}/{channel}")]
    [ProducesResponseType(typeof(ChannelResource), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetChannel(
        string application,
        string channel,
        [FromHeader(Name = "solid-discovery")] string? discovery)
    {
        if (discovery != null)
            return Ok(_discovery.Find(discovery, application, channel));

        return Ok(_channels.Get(application, channel));
    }

    /// <summary>
    /// Atualiza um canal (só o resource-desc pode mudar).
    /// </summary>
    /// <param name="application">resource-name da aplicação.</param>
    /// <param name="channel">resource-name do canal.</param>
    /// <param name="request">Corpo com res-type "channel" e o novo resource-desc.</param>
    /// <response code="200">O canal atualizado, tal como ficou gravado.</response>
    /// <response code="400">res-type em falta/errado ou tentativa de mudar o resource-name.</response>
    /// <response code="404">A aplicação ou o canal não existem.</response>
    [HttpPut("{application}/{channel}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ChannelResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult UpdateChannel(
        string application,
        string channel,
        [FromBody] ResourceRequest request)
    {
        return Ok(_channels.Update(application, channel, request));
    }

    /// <summary>
    /// Apaga um canal, com os seus data-records e subscriptions.
    /// </summary>
    /// <param name="application">resource-name da aplicação.</param>
    /// <param name="channel">resource-name do canal.</param>
    /// <response code="204">Canal apagado.</response>
    /// <response code="404">A aplicação ou o canal não existem.</response>
    [HttpDelete("{application}/{channel}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult DeleteChannel(string application, string channel)
    {
        _channels.Delete(application, channel);
        return NoContent();
    }
}
