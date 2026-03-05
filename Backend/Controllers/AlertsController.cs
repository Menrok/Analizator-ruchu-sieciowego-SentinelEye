using Microsoft.AspNetCore.Mvc;
using Backend.Services;
using Backend.Models;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AlertsController : ControllerBase
{
    private readonly ZeekNoticeService _noticeService;

    public AlertsController(ZeekNoticeService noticeService)
    {
        _noticeService = noticeService;
    }

    [HttpGet]
    public ActionResult<IEnumerable<Alert>> Get()
    {
        return Ok(_noticeService.GetAlerts());
    }

    [HttpPost("mark-read/{id}")]
    public IActionResult MarkRead(Guid id)
    {
        _noticeService.MarkAsRead(id);
        return Ok();
    }
}