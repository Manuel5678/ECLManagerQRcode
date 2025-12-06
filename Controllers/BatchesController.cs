using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EclQrCodeManagerAPI.Data;

namespace EclQrCodeManagerAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BatchesController : ControllerBase
    {
        private readonly IBatchService _batchService;
        private readonly IShortCodeGenerator _shortCodeGenerator;
        private readonly ILogger<BatchesController> _logger;
        private readonly AppDbContext _dbContext;

        public BatchesController(IBatchService batchService, IShortCodeGenerator shortCodeGenerator, ILogger<BatchesController> logger, AppDbContext dbContext)
        {
            _batchService = batchService;
            _shortCodeGenerator = shortCodeGenerator;
            _logger = logger;
            _dbContext = dbContext;
        }

        [HttpPost("create-manual")]
        //[Authorize]
        [AllowAnonymous]
        public async Task<IActionResult> CreateBatch([FromBody] BatchCreationRequest request)
        {
            try
            {
                if (request is null)
                    return BadRequest(new { message = "Request body is required." });

                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                if (request.UrlCount <= 0)
                    return BadRequest(new { message = "URL count must be greater than zero." });

                if (request.UrlCount > 5000)
                    return BadRequest(new { message = "Maximum URL count is 5000." });

                // Generate unique codes and ensure no duplicates
                var codesSet = new HashSet<string>(_shortCodeGenerator.GenerateCodes(request.UrlCount));
                while (codesSet.Count < request.UrlCount)
                {
                    var more = _shortCodeGenerator.GenerateCodes(request.UrlCount - codesSet.Count);
                    foreach (var c in more) codesSet.Add(c);
                }
                var codes = codesSet.ToList();

                // Safe parse for user id claim
                var userIdClaim = User?.FindFirst("UserId")?.Value;
                int userId = 0;
                if (!string.IsNullOrEmpty(userIdClaim))
                    int.TryParse(userIdClaim, out userId);

                var batch = new Batch
                {
                    BatchName = request.BatchName,
                    Description = request.Description,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = User?.Identity?.Name,
                    ExpirationDate = request.ExpirationDate ?? new DateTime(2099, 12, 31),
                    UrlCount = request.UrlCount,
                    UserId = userId
                };

                await _batchService.CreateBatchAsync(batch, codes);

                return Ok(new { message = "Batch created successfully.", batchId = batch.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating batch");
                return StatusCode(500, new { message = "An error occurred while creating the batch." });
            }
        }

        [HttpGet("short-urls")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllShortUrls()
        {
            try
            {
                // Return distinct generated short URLs to remove duplicates
                var shortUrls = await _dbContext.ShortUrls
                    .Select(s => new
                    {
                        s.GeneratedShortUrl,
                        s.DestinationUrl
                    })
                    .Distinct()
                    .ToListAsync();

                // Return the list (empty list is valid)
                return Ok(shortUrls);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all short URLs");
                return StatusCode(500, new { message = "An error occurred while retrieving the short URLs." });
            }
        }
    }
}