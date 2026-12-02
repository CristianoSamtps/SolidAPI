using SolidApi.Helpers;
using SolidApi.Models;
using SolidApi.Repositories;

namespace SolidApi.Services;

/// <summary>
/// Regras de negócio dos canais. Os erros são exceções que o
/// SolidExceptionHandler converte: ArgumentException -> 400,
/// KeyNotFoundException -> 404.
/// </summary>
public class ChannelService
{
    private readonly ChannelRepository _channels;
    private readonly ApplicationRepository _applications;

    public ChannelService(ChannelRepository channels, ApplicationRepository applications)
    {
        _channels = channels;
        _applications = applications;
    }

    /// <summary>
    /// Cria um canal na aplicação. Se o nome vier vazio ou já existir na aplicação,
    /// gera um nome único (secção 2.4 do enunciado). Devolve o path e o recurso gravado.
    /// </summary>
    public (string Path, ChannelResource Resource) Create(string app, ResourceRequest request)
    {
        // 1. res-type obrigatório e tem de ser "channel"
        if (request.ResType != "channel")
            throw new ArgumentException("res-type obrigatório: use \"channel\" para criar um canal.");

        // 2. A aplicação tem de existir
        if (_applications.GetByName(app) == null)
            throw new KeyNotFoundException("Aplicação não encontrada.");

        // 3. Nome vazio ou repetido -> gerar um nome único
        string name = request.ResourceName?.Trim() ?? "";

        if (name.Contains('/'))
            throw new ArgumentException("resource-name não pode conter '/'.");

        if (name == "" || _channels.Exists(app, name))
        {
            do
            {
                name = "channel-" + Guid.NewGuid().ToString("N")[..8];
            }
            while (_channels.Exists(app, name));
        }

        // 4. Gravar com o dt-creation gerado pelo middleware (hora local)
        var channel = new ChannelResource
        {
            ResourceName = name,
            ResourceDesc = request.ResourceDesc,
            DtCreation = Clock.NowIso()
        };

        if (!_channels.Create(app, channel))
            throw new KeyNotFoundException("Aplicação não encontrada.");

        // 5. Devolver o que ficou gravado na BD
        return ($"/api/solid/{app}/{name}", Get(app, name));
    }

    /// <summary>Devolve o canal ou lança 404.</summary>
    public ChannelResource Get(string app, string channel) =>
        _channels.GetByName(app, channel)
        ?? throw new KeyNotFoundException("Canal não encontrado.");

    /// <summary>
    /// Atualiza um canal. Só o resource-desc pode mudar (decisão do grupo):
    /// o resource-name identifica o recurso no URI e o dt-creation é do middleware.
    /// </summary>
    public ChannelResource Update(string app, string channel, ResourceRequest request)
    {
        if (request.ResType != "channel")
            throw new ArgumentException("res-type obrigatório: use \"channel\" para atualizar um canal.");

        if (!string.IsNullOrWhiteSpace(request.ResourceName) && request.ResourceName != channel)
            throw new ArgumentException("Não é possível mudar o resource-name de um canal.");

        if (!_channels.UpdateDesc(app, channel, request.ResourceDesc))
            throw new KeyNotFoundException("Canal não encontrado.");

        return Get(app, channel);
    }

    /// <summary>Apaga o canal (e, em cascata, os seus data-records e subscriptions).</summary>
    public void Delete(string app, string channel)
    {
        if (!_channels.Delete(app, channel))
            throw new KeyNotFoundException("Canal não encontrado.");
    }
}
