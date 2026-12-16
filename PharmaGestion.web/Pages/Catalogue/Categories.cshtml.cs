using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Catalogue
{
    public class CategoriesModel : PageModel
    {
        private readonly PharmaDbContext _context;

        public CategoriesModel(PharmaDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public CategorieForm Input { get; set; } = new();

        public List<Categorie> Liste { get; set; } = new();

        public class CategorieForm
        {
            public int Id { get; set; } // 0 = nouvelle catégorie

            [Required(ErrorMessage = "Le nom est obligatoire")]
            public string Nom { get; set; } = string.Empty;

            public string? Description { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id != null)
            {
                var categorie = await _context.Categories.FindAsync(id);
                if (categorie == null)
                    return NotFound();

                Input = new CategorieForm
                {
                    Id = categorie.Id,
                    Nom = categorie.Nom,
                    Description = categorie.Description
                };
            }

            await ChargerListeAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (await _context.Categories.AnyAsync(c => c.Id != Input.Id && c.Nom == Input.Nom))
                ModelState.AddModelError("Input.Nom", "Cette catégorie existe déjà");

            if (!ModelState.IsValid)
            {
                await ChargerListeAsync();
                return Page();
            }

            if (Input.Id == 0)
            {
                _context.Categories.Add(new Categorie
                {
                    Nom = Input.Nom,
                    Description = Input.Description
                });
            }
            else
            {
                var categorie = await _context.Categories.FindAsync(Input.Id);
                if (categorie == null)
                    return NotFound();

                categorie.Nom = Input.Nom;
                categorie.Description = Input.Description;
            }

            await _context.SaveChangesAsync();
            return RedirectToPage(new { id = (int?)null });
        }

        private async Task ChargerListeAsync()
        {
            Liste = await _context.Categories.OrderBy(c => c.Nom).ToListAsync();
        }
    }
}