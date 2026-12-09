using Microsoft.AspNetCore.Mvc;
using SolidApi.Models;

namespace SolidApi.Controllers;

[ApiController]
[Route("api/test-notifications")]
public class TestNotificationController : ControllerBase
{
    [HttpPost]
    public IActionResult Receive([FromBody] Notification notification)
    {
        Console.WriteLine("===== NOTIFICAÇÃO RECEBIDA =====");
        Console.WriteLine($"Evento: {notification.Event}");
        Console.WriteLine($"Data Record: {notification.DataRecord.ResourceName}");
        Console.WriteLine($"Caminho: {notification.Path}");
        Console.WriteLine("================================");

        return Ok(new
        {
            message = "Notificação recebida com sucesso!",
            notification
        });
    }
}