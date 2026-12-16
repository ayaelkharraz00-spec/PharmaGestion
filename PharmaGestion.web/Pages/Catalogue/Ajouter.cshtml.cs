using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Catalogue
{
    public class AjouterModel : PageModel
    {
        private readonly PharmaDbContext _context;

        public AjouterModel(PharmaDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public ProduitForm Input { get; set; } = new();

        public SelectList Categories { get; set; } = default!;

        [TempData]
        public string? Message { get; set; }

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

        public async Task OnGetAsync()
        {
            await ChargerCategoriesAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (await _context.Produits.AnyAsync(p => p.CodeBarres == Input.CodeBarres))
                ModelState.AddModelError("Input.CodeBarres", "Ce code-barres existe déjà");

            if (await _context.Produits.AnyAsync(p => p.Reference == Input.Reference))
                ModelState.AddModelError("Input.Reference", "Cette référence existe déjà");

            if (!ModelState.IsValid)
            {
                await ChargerCategoriesAsync();
                return Page();
            }

            var produit = new Produit
            {
                Nom = Input.Nom,
                CodeBarres = Input.CodeBarres,
                Reference = Input.Reference,
                PrixVente = Input.PrixVente,
                SeuilAlerte = Input.SeuilAlerte,
                CategorieId = Input.CategorieId,
                Actif = true
            };

            _context.Produits.Add(produit);
            await _context.SaveChangesAsync();

            Message = "Produit ajouté avec succès";
            return RedirectToPage();
        }

        private async Task ChargerCategoriesAsync()
        {
            var liste = await _context.Categories.OrderBy(c => c.Nom).ToListAsync();
            Categories = new SelectList(liste, "Id", "Nom");
        }
    }
}