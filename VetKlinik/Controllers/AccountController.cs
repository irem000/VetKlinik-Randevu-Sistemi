using Microsoft.AspNetCore.Authentication;
// Çerez tabanlý giriþ ve çýkýþ (SignInAsync / SignOutAsync) iþlemlerini yapmak için eklenir.
using Microsoft.AspNetCore.Mvc;
// Controller ve IActionResult sýnýflarýný kullanmak için eklenir.
using System.Security.Claims;
// Kullanýcý kimlik bilgilerini (Claim) oluþturmak için eklenir.

namespace VetKlinik.Controllers
{
    // /Account adresine gelen istekleri karþýlayan denetleyici sýnýfýdýr.
    public class AccountController : Controller
    {
        // /Account/Login adresine girildiðinde geliþtirme amaçlý örnek bir kullanýcýyla oturum açar ve ReturnUrl'e yönlendirir.
        public async Task<IActionResult> Login(string? returnUrl = "/")
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, "TestKullanici"),
                new Claim(ClaimTypes.Role, "User")
            };
            // Kullanýcýnýn adýný ve rolünü taþýyan kimlik taleplerini oluþturur.

            var identity = new ClaimsIdentity(claims, "Cookies");
            // Oluþturulan kimlik bilgilerini "Cookies" þemasýna baðlar.

            await HttpContext.SignInAsync("Cookies", new ClaimsPrincipal(identity));
            // Tarayýcýya kimlik doðrulama çerezi yazar ve kullanýcýyý giriþ yapmýþ sayar.

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            // Güvenli bir yerel dönüþ adresi varsa kullanýcýyý oraya (örneðin /EvcilHayvan) geri gönderir.

            return RedirectToAction("Index", "Home");
            // Dönüþ adresi yoksa ana sayfaya yönlendirir.
        }
    }
}