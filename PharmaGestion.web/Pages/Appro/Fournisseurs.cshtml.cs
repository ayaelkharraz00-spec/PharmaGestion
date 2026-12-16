using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Appro
{
    public class FournisseursModel : PageModel
    {
        private readonly PharmaDbContext _context;
        public FournisseursModel(PharmaDbContext context) => _context = context;

        [BindProperty]
        public FournisseurForm Input { get; set; } = new();
        public List<Fournisseur> Liste { get; set; } = new();

        public class FournisseurForm
        {
            public int Id { get; set; } // 0 = nouveau

            [Required(ErrorMessage = "Le nom est obligatoire")]
            public string Nom { get; set; } = string.Empty;

            [Required(ErrorMessage = "Le téléphone est obligatoire")]
            public string Telephone { get; set; } = string.Empty;

            [Required, EmailAddress(ErrorMessage = "Courriel invalide")]
            public string Courriel { get; set; } = string.Empty;

            public string? Adresse { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id != null)
            {
                var f = await _context.Fournisseurs.FindAsync(id);
                if (f == null) return NotFound();

                Input = new FournisseurForm
                {
                    Id = f.Id,
                    Nom = f.Nom,
                    Telephone = f.Telephone,
                    Courriel = f.Courriel,
                    Adresse = f.Adresse
                };
            }

            await ChargerAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await ChargerAsync();
                return Page();
            }

            Fournisseur? f;
            if (Input.Id == 0)
            {
                f = new Fournisseur();
                _context.Fournisseurs.Add(f);
            }
            else
            {
                f = await _context.Fournisseurs.FindAsync(Input.Id);
                if (f == null) return NotFound();
            }

            f.Nom = Input.Nom;
            f.Telephone = Input.Telephone;
            f.Courriel = Input.Courriel;
            f.Adresse = Input.Adresse;

            await _context.SaveChangesAsync();
            return RedirectToPage(new { id = (int?)null });
        }

        private async Task ChargerAsync() =>
            Liste = await _context.Fournisseurs.OrderBy(f => f.Nom).ToListAsync();
    }
}