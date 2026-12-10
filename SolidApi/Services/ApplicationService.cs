using SolidApi.Helpers;
using SolidApi.Models;
using SolidApi.Repositories;

namespace SolidApi.Services;

public class ApplicationService
{
    private readonly ApplicationRepository _applications;

    public ApplicationService(ApplicationRepository applications)
    {
        _applications = applications;
    }

    public (string Path, ApplicationResource Resource) Create(ResourceRequest request)
    {
        var DtCreation = Clock.NowIso();

        if (request.ResType != "application")
            throw new ArgumentException("res-type obrigatório: use \"application\" para criar uma aplicação");

        string name = request.ResourceName?.Trim() ?? "";
        if (name.Contains('/'))
            throw new ArgumentException("resource-name não pode conter '/'.");

        if (name == "" || _applications.Exists(name))
        {
            do
            {
                name = "app-" + Guid.NewGuid().ToString("N")[..8];
            }
            while (_applications.Exists(name));
        }

        if (!_applications.Create(request.ResourceDesc, name, DtCreation))
            throw new InvalidOperationException("Não foi possível criar a aplicação");

        return ($"/api/solid/{name}", Get(name));
    }

    public ApplicationResource Get(string applicationName) =>
        _applications.GetByName(applicationName) ?? throw new KeyNotFoundException("Aplicação não encontrada.");

    public ApplicationResource Update(string app, ResourceRequest request)
    {
        if (request.ResType != "application")
            throw new ArgumentException("res-type obrigatório: use \"application\" para atualizar uma aplicação.");

        if (!string.IsNullOrWhiteSpace(request.ResourceName) && request.ResourceName != app)
            throw new ArgumentException("Não é possível mudar o resource-name de uma aplicação.");

        if (!_applications.UpdateDesc(request.ResourceDesc, app))
            throw new KeyNotFoundException("Aplicação não encontrada.");

        return Get(app);
    }

    public void Delete(string app)
    {
        if (!_applications.Delete(app))
            throw new KeyNotFoundException("Aplicação não encontrada.");
    }

}