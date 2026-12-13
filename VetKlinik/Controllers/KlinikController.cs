using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    public class KlinikController : Controller
    {
        private readonly VetKlinikDbContext _context;

        public KlinikController(VetKlinikDbContext context)
        {
            _context = context;
        }

        private bool IsClinicStaff()
        {
            if (User?.Identity?.IsAuthenticated != true)
                return false;

            var email = User.FindFirstValue(ClaimTypes.Email)
                        ?? User.Identity.Name
                        ?? string.Empty;

            return email.Contains("@vetklinik", StringComparison.OrdinalIgnoreCase);
        }

        // GET: /Klinik
        public async Task<IActionResult> Index()
        {
            ViewBag.IsClinicStaff = IsClinicStaff();
            var klinikler = await _context.Klinikler.ToListAsync();
            return View(klinikler);
        }

        // GET: /Klinik/Create
        public IActionResult Create()
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            return View();
        }

        // POST: /Klinik/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Klinik klinik)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (ModelState.IsValid)
            {
                _context.Add(klinik);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(klinik);
        }

        // GET: /Klinik/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (id == null) return NotFound();

            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            return View(klinik);
        }

        // POST: /Klinik/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Klinik klinik)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (id != klinik.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(klinik);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(klinik);
        }

        // GET: /Klinik/Delete/5 (Varsa onay sayfasýný açar, yetkisizleri engeller)
        public async Task<IActionResult> Delete(int? id)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (id == null) return NotFound();

            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            return View(klinik);
        }

        // POST: /Klinik/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik != null)
            {
                _context.Klinikler.Remove(klinik);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}