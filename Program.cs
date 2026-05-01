using System;
using System.Threading.Tasks;
using Amazon.XRay.Recorder.Core;
using Amazon.XRay.Recorder.Handlers.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
var app = builder.Build();
app.UseXRay("ppops-sensor-svc");
app.MapControllers();
app.MapGet("/health", () => "healthy");
app.Run();

namespace SensorSvc.Controllers
{
    [ApiController]
    [Route("api/sensor")]
    public class SensorController : ControllerBase
    {
        private static readonly Random _rng = new();

        [HttpGet("{equipmentId}")]
        public async Task<IActionResult> GetReading(int equipmentId)
        {
            AWSXRayRecorder.Instance.AddAnnotation("equipmentId", equipmentId.ToString());
            await Task.Delay(_rng.Next(50, 500));

            if (_rng.NextDouble() < 0.05)
                return StatusCode(503, new { Error = $"Sensor timeout for equipment {equipmentId}" });

            return Ok(new
            {
                EquipmentId = equipmentId,
                Temperature = Math.Round(200 + _rng.NextDouble() * 100, 2),
                Vibration = Math.Round(_rng.NextDouble() * 10, 3),
                Pressure = Math.Round(100 + _rng.NextDouble() * 50, 2),
                ReadingTime = DateTime.UtcNow
            });
        }

        [HttpGet("bulk")]
        public async Task<IActionResult> GetBulkReadings([FromQuery] string ids)
        {
            AWSXRayRecorder.Instance.AddAnnotation("bulkRequest", "true");
            await Task.Delay(_rng.Next(100, 600));
            var idList = (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
            var readings = idList.Select(id => new
            {
                EquipmentId = int.Parse(id),
                Temperature = Math.Round(200 + _rng.NextDouble() * 100, 2),
                Vibration = Math.Round(_rng.NextDouble() * 10, 3),
                Pressure = Math.Round(100 + _rng.NextDouble() * 50, 2),
                ReadingTime = DateTime.UtcNow
            });
            return Ok(readings);
        }
    }
}
