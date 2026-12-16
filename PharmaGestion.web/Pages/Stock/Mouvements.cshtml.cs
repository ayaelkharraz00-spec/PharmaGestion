using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Stock
{
    public class MouvementsModel : PageModel
    {
        private readonly PharmaDbContext _context;
        public MouvementsModel(PharmaDbContext context) => _context = context;

        [BindProperty]
        public MouvementForm Input { get; set; } = new();
        public SelectList Lots { get; set; } = default!;
        public List<MouvementStock> Liste { get; set; } = new();
        public Dictionary<int, string> NomsLots { get; set; } = new();

        public class MouvementForm
        {
            [Range(1, int.MaxValue, ErrorMessage = "Choisissez un lot")]
            public int LotId { get; set; }

            [Required]
            public string Type { get; set; } = "Sortie";

            [Range(0, 100000, ErrorMessage = "La quantité ne peut pas être négative")]
            public int Quantite { get; set; }

            [Required(ErrorMessage = "Le motif est obligatoire")]
            public string Motif { get; set; } = string.Empty;
        }

        public async Task OnGetAsync() => await ChargerAsync();

        public async Task<IActionResult> OnPostAsync()
        {
            var lot = await _context.Lots.FindAsync(Input.LotId);
            var utilisateur = await _context.Utilisateurs.FirstOrDefaultAsync(); // provisoire (F01)
            int difference = 0;

            if (lot == null || utilisateur == null)
                ModelState.AddModelError("", "Lot ou utilisateur introuvable");
            else if (Input.Type == "Ajustement")
                difference = Input.Quantite - lot.Quantite; // quantité réelle comptée
            else if (Input.Quantite <= 0)
                ModelState.AddModelError("Input.Quantite", "La quantité doit être positive");
            else if (Input.Type == "Entrée")
                difference = Input.Quantite;
            else if (Input.Type == "Sortie" && Input.Quantite <= lot.Quantite)
                difference = -Input.Quantite;
            else
                ModelState.AddModelError("Input.Quantite", "Stock insuffisant ou type invalide");

            if (!ModelState.IsValid)
            {
                await ChargerAsync();
                return Page();
            }

            lot!.Quantite += difference;

            _context.MouvementsStock.Add(new MouvementStock
            {
                ProduitId = lot.ProduitId,
                LotId = lot.Id,
                Type = Input.Type,
                Quantite = difference,
                Motif = Input.Motif,
                Date = DateTime.Now,
                UtilisateurId = utilisateur!.Id
            });
            await _context.SaveChangesAsync(); // lot + mouvement enregistrés ensemble

            return RedirectToPage();
        }

        private async Task ChargerAsync()
        {
            var lots = await _context.Lots.Include(l => l.Produit).ToListAsync();
            NomsLots = lots.ToDictionary(l => l.Id, l => $"{l.Produit?.Nom} - {l.NumeroLot} (qté {l.Quantite})");
            Lots = new SelectList(NomsLots, "Key", "Value");
            Liste = await _context.MouvementsStock.OrderByDescending(m => m.Date).ToListAsync();
        }
    }
}