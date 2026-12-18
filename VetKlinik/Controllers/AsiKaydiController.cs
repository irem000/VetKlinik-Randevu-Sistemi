using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class AsiKaydiController : Controller
    {
        private readonly VetKlinikDbContext _context;

        public AsiKaydiController(VetKlinikDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var kayitlar = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToListAsync();

            return View(kayitlar);
        }
    }
}
