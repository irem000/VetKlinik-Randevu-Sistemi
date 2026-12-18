using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    public class VeterinerController : Controller
    {
        private readonly VetKlinikDbContext _context;

        public VeterinerController(VetKlinikDbContext context)
        {
            _context = context;
        }

        private bool IsClinicStaff()
        {
            return User?.Identity?.IsAuthenticated == true &&
                   (User.IsInRole("Veteriner") || User.IsInRole("Admin"));
        }

        private async Task LoadKliniklerSelectListAsync(int? selectedId = null)
        {
            var klinikler = await _context.Klinikler
                .OrderBy(k => k.Ad)
                .ToListAsync();

            ViewBag.KlinikId = new SelectList(klinikler, "Id", "Ad", selectedId);
        }

        // GET: Veteriner
        public async Task<IActionResult> Index()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            ViewBag.IsClinicStaff = IsClinicStaff();
            return View(veterinerler);
        }

        // GET: Veteriner/Create
        public async Task<IActionResult> Create()
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            await LoadKliniklerSelectListAsync();
            return View();
        }

        // POST: Veteriner/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Veteriner veteriner)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            ModelState.Remove(nameof(Veteriner.Klinik));

            if (ModelState.IsValid)
            {
                _context.Add(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            await LoadKliniklerSelectListAsync(veteriner.KlinikId);
            return View(veteriner);
        }

        // GET: Veteriner/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (id == null) return NotFound();

            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner == null) return NotFound();

            await LoadKliniklerSelectListAsync(veteriner.KlinikId);
            return View(veteriner);
        }

        // POST: Veteriner/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Veteriner veteriner)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (id != veteriner.Id) return NotFound();

            ModelState.Remove(nameof(Veteriner.Klinik));

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(veteriner);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Veterinerler.AnyAsync(e => e.Id == veteriner.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            await LoadKliniklerSelectListAsync(veteriner.KlinikId);
            return View(veteriner);
        }

        // GET: Veteriner/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (id == null) return NotFound();

            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (veteriner == null) return NotFound();

            return View(veteriner);
        }

        // POST: Veteriner/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner != null)
            {
                _context.Veterinerler.Remove(veteriner);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /Veteriner/Musaitlikler/5
        public async Task<IActionResult> Musaitlikler(int id)
        {
            var vet = await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            var saatler = await _context.VeterinerMusaitlikleri
                .Where(m => m.VeterinerId == id)
                .OrderBy(m => m.Gun)
                .ThenBy(m => m.BaslangicSaati)
                .ToListAsync();

            ViewBag.Veteriner = vet;
            ViewBag.IsClinicStaff = IsClinicStaff();
            return View(saatler);
        }

        // POST: /Veteriner/MusaitlikEkle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeOnly baslangicSaati, TimeOnly bitisSaati)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (bitisSaati <= baslangicSaati)
            {
                TempData["Hata"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
                return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
            }

            bool cakisiyorMu = await _context.VeterinerMusaitlikleri.AnyAsync(m =>
                m.VeterinerId == veterinerId &&
                m.Gun == gun &&
                m.AktifMi &&
                baslangicSaati < m.BitisSaati &&
                bitisSaati > m.BaslangicSaati);

            if (cakisiyorMu)
            {
                TempData["Hata"] = "Bu gün için girilen saat aralığı mevcut müsaitlikle çakışıyor.";
                return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
            }

            _context.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
            {
                VeterinerId = veterinerId,
                Gun = gun,
                BaslangicSaati = baslangicSaati,
                BitisSaati = bitisSaati,
                AktifMi = true
            });
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Müsaitlik aralığı eklendi.";
            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }

        // POST: /Veteriner/MusaitlikSil
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            var kayit = await _context.VeterinerMusaitlikleri.FindAsync(id);
            if (kayit != null)
            {
                _context.VeterinerMusaitlikleri.Remove(kayit);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Müsaitlik aralığı silindi.";
            }

            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }
    }
}
