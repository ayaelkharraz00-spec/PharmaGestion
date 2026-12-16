using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Catalogue
{
    public class IndexModel : PageModel
    {
        private readonly PharmaDbContext _context;

        public IndexModel(PharmaDbContext context)
        {
            _context = context;
        }

        public List<Produit> Produits { get; set; } = new();

        public async Task OnGetAsync()
        {
            Produits = await _context.Produits
                .Include(p => p.Categorie)
                .OrderBy(p => p.Nom)
                .ToListAsync();
        }

        // Désactiver ou réactiver : on ne supprime jamais un produit
        public async Task<IActionResult> OnPostBasculerAsync(int id)
        {
            var produit = await _context.Produits.FindAsync(id);
            if (produit == null)
                return NotFound();

            produit.Actif = !produit.Actif;
            await _context.SaveChangesAsync();

            return RedirectToPage();
        }
    }
}