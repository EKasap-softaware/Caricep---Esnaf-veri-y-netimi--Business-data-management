using ksp1.Models;
using Microsoft.AspNetCore.Mvc;

namespace ksp1.Controllers.Api.Mobile
{
    [Route("api/mobile/odeme-takvimi")]
    public class MobileOdemeTakvimiController : MobileApiControllerBase
    {
        public MobileOdemeTakvimiController(Context context) : base(context)
        {
        }

        [HttpGet]
        public async Task<IActionResult> GetCalendar([FromQuery] int? year, [FromQuery] int? month)
        {
            var response = await MobileApiSupport.BuildPaymentCalendarAsync(Context, CurrentUserId, year, month);
            return Success(response);
        }
    }
}
