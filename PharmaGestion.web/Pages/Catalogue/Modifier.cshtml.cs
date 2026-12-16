using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;

namespace PharmaGestion.web.Pages.Catalogue
{
    public class ModifierModel : PageModel
    {
        private readonly PharmaDbContext _context;

        public ModifierModel(PharmaDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public ProduitForm Input { get; set; } = new();

        public SelectList Categories { get; set; } = default!;

        public class ProduitForm
        {
            [Required(ErrorMessage = "Le nom est obligatoire")]
            public string Nom { get; set; } = string.Empty;

            [Required(ErrorMessage = "Le code-barres est obligatoire")]
            public string CodeBarres { get; set; } = string.Empty;

            [Required(ErrorMessage = "La référence est obligatoire")]
            public string Reference { get; set; } = string.Empty;

            [Range(0.01, 100000, ErrorMessage = "Le prix doit être positif")]
            public decimal PrixVente { get; set; }

            [Range(0, 100000, ErrorMessage = "Le seuil doit être positif ou nul")]
            public int SeuilAlerte { get; set; }

            public int? CategorieId { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var produit = await _context.Produits.FindAsync(id);
            if (produit == null)
                return NotFound();

            Input = new ProduitForm
            {
                Nom = produit.Nom,
                CodeBarres = produit.CodeBarres,
                Reference = produit.Reference,
                PrixVente = produit.PrixVente,
                SeuilAlerte = produit.SeuilAlerte,
                CategorieId = produit.CategorieId
            };

            await ChargerCategoriesAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            var produit = await _context.Produits.FindAsync(id);
            if (produit == null)
                return NotFound();

            // On vérifie les doublons chez les AUTRES produits
            if (await _context.Produits.AnyAsync(p => p.Id != id && p.CodeBarres == Input.CodeBarres))
                ModelState.AddModelError("Input.CodeBarres", "Ce code-barres existe déjà");

            if (await _context.Produits.AnyAsync(p => p.Id != id && p.Reference == Input.Reference))
                ModelState.AddModelError("Input.Reference", "Cette référence existe déjà");

            if (!ModelState.IsValid)
            {
                await ChargerCategoriesAsync();
                return Page();
            }

            produit.Nom = Input.Nom;
            produit.CodeBarres = Input.CodeBarres;
            produit.Reference = Input.Reference;
            produit.PrixVente = Input.PrixVente;
            produit.SeuilAlerte = Input.SeuilAlerte;
            produit.CategorieId = Input.CategorieId;

            await _context.SaveChangesAsync();
            return RedirectToPage("Index");
        }

        private async Task ChargerCategoriesAsync()
        {
            var liste = await _context.Categories.OrderBy(c => c.Nom).ToListAsync();
            Categories = new SelectList(liste, "Id", "Nom");
        }
    }
}