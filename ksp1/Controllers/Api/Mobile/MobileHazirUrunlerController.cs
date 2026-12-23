using ksp1.Infrastructure;
using ksp1.Models;
using ksp1.Models.ApiResponses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers.Api.Mobile
{
    [Route("api/mobile/hazir-urunler")]
    public class MobileHazirUrunlerController : MobileApiControllerBase
    {
        public MobileHazirUrunlerController(Context context) : base(context)
        {
        }

        [HttpGet]
        public async Task<IActionResult> GetReadyProducts()
        {
            return Success(await MobileApiSupport.BuildReadyItemsAsync(Context, CurrentUserId));
        }

        [HttpPost]
        [TekKayit]
        public async Task<IActionResult> CreateReadyProduct([FromBody] MobileReadyProductCreateRequest request)
        {
            var name = request.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                return Failure("Urun adi zorunludur.");
            }

            var existing = await ScopedHazirUrunler
                .FirstOrDefaultAsync(x => x.Ad.ToLower() == name.ToLower());

            if (existing != null)
            {
                return Success(new MobileReadyProductResponse
                {
                    Name = existing.Ad,
                    Unit = existing.VarsayilanBirim ?? "Adet"
                }, "Bu urun zaten hazir listede var.");
            }

            var product = new HazirUrun
            {
                OwnerAdminId = CurrentUserId,
                Ad = name,
                VarsayilanBirim = string.IsNullOrWhiteSpace(request.Unit) ? "Adet" : request.Unit.Trim()
            };

            Context.HazirUrunler.Add(product);
            AddAuditLog("HazirUrun", "Create", $"{product.Ad} hazir urunu eklendi.");
            await Context.SaveChangesAsync();

            return Success(new MobileReadyProductResponse
            {
                Name = product.Ad,
                Unit = product.VarsayilanBirim ?? "Adet"
            }, "Hazir urun eklendi.");
        }
    }
}
