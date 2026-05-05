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

        // BREAKING CHANGE: Added required 'sensorType' parameter
        // BREAKING CHANGE: Response now wrapped in 'data' envelope
        // BREAKING CHANGE: 'ReadingTime' renamed to 'Timestamp'
        [HttpGet("{equipmentId}")]
        public async Task<IActionResult> GetReading(int equipmentId, [FromQuery] string sensorType)
        {
            if (string.IsNullOrEmpty(sensorType))
                return BadRequest("sensorType parameter is required");

            AWSXRayRecorder.Instance.AddAnnotation("equipmentId", equipmentId.ToString());
            AWSXRayRecorder.Instance.AddAnnotation("sensorType", sensorType);
            await Task.Delay(_rng.Next(50, 500));

            if (_rng.NextDouble() < 0.05)
                return StatusCode(503, new { Error = $"Sensor timeout for equipment {equipmentId}" });

            return Ok(new
            {
                Data = new
                {
                    EquipmentId = equipmentId,
                    SensorType = sensorType,
                    Temperature = Math.Round(200 + _rng.NextDouble() * 100, 2),
                    Vibration = Math.Round(_rng.NextDouble() * 10, 3),
                    Pressure = Math.Round(100 + _rng.NextDouble() * 50, 2),
                    Timestamp = DateTime.UtcNow  // Renamed from ReadingTime
                },
                Metadata = new
                {
                    Version = "2.0",
                    Unit = "metric"
                }
            });
        }

        // BREAKING CHANGE: 'ids' parameter renamed to 'equipmentIds'
        // BREAKING CHANGE: Response wrapped in envelope with pagination
        [HttpGet("bulk")]
        public async Task<IActionResult> GetBulkReadings([FromQuery] string equipmentIds, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        {
            AWSXRayRecorder.Instance.AddAnnotation("bulkRequest", "true");
            await Task.Delay(_rng.Next(100, 600));
            var idList = (equipmentIds ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
            var readings = idList.Select(id => new
            {
                EquipmentId = int.Parse(id),
                Temperature = Math.Round(200 + _rng.NextDouble() * 100, 2),
                Vibration = Math.Round(_rng.NextDouble() * 10, 3),
                Pressure = Math.Round(100 + _rng.NextDouble() * 50, 2),
                Timestamp = DateTime.UtcNow  // Renamed from ReadingTime
            });
            return Ok(new
            {
                Data = readings,
                Pagination = new { Page = page, PageSize = pageSize, Total = idList.Length }
            });
        }
    }
}
