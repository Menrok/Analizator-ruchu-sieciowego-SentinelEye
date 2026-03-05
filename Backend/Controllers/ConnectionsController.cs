using Microsoft.AspNetCore.Mvc;
using Backend.Services;
using Backend.Models;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ConnectionsController : ControllerBase
{
    private readonly ZeekLogService _logService;

    public ConnectionsController(ZeekLogService logService)
    {
        _logService = logService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<Connection>>> Get([FromQuery] ConnectionQuery query)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _logService.GetPagedConnections(query);

        return Ok(result);
    }

    [HttpGet("kpi")]
    public ActionResult<NetworkKpi> GetKpi()
    {
        return Ok(_logService.GetCurrentKpi());
    }

    [HttpGet("top-talkers")]
    public ActionResult<IEnumerable<object>> GetTopTalkers()
    {
        var result = _logService.GetTopTalkers();
        return Ok(result);
    }
}