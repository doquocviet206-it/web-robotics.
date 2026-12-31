using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using web_robotics.Services;

namespace web_robotics.Controllers;

public sealed class TranslationController(TranslationService translations, ILogger<TranslationController> logger) : ControllerBase
{
    [HttpPost("/translation/en")]
    [EnableRateLimiting("translation")]
    [RequestSizeLimit(32 * 1024)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> English([FromBody] string? source, CancellationToken token)
    {
        if (!ModelState.IsValid || source == null || source.Length is < 2 or > TranslationService.MaxLength)
            return BadRequest();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromMinutes(2));
        try
        {
            var english = await translations.GetEnglishAsync(source, deadline.Token);
            if (english != null) return Ok(new { english });
            return translations.Available ? NoContent() : StatusCode(503);
        }
        catch (InvalidDataException)
        {
            // A single unusable segment should not prevent translation of the rest of the page.
            return NoContent();
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("English translation unavailable ({Reason}).", ex.GetType().Name);
            return StatusCode(503);
        }
    }
}
