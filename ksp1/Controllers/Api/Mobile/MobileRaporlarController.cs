using ksp1.Models;
using Microsoft.AspNetCore.Mvc;

namespace ksp1.Controllers.Api.Mobile
{
    [Route("api/mobile/raporlar")]
    public class MobileRaporlarController : MobileApiControllerBase
    {
        public MobileRaporlarController(Context context) : base(context)
        {
        }

        [HttpGet("kategoriler")]
        public async Task<IActionResult> GetCategoryReports()
        {
            return Success(await MobileApiSupport.BuildCategoryReportAsync(Context, CurrentUserId));
        }
    }
}
