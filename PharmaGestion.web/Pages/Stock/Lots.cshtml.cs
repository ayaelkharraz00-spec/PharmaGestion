using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Stock
{
    public class LotsModel : PageModel
    {
        private readonly PharmaDbContext _context;
        public LotsModel(PharmaDbContext context) => _context = context;

        [BindProperty]
        public LotForm Input { get; set; } = new();
        public SelectList Produits { get; set; } = default!;
        public List<Lot> Liste { get; set; } = new();

        public class LotForm
        {
            [Range(1, int.MaxValue, ErrorMessage = "Choisissez un produit")]
            public int ProduitId { get; set; }

            [Required(ErrorMessage = "Le numéro de lot est obligatoire")]
            public string NumeroLot { get; set; } = string.Empty;

            public DateTime DateExpiration { get; set; } = DateTime.Today.AddYears(1);

            [Range(1, 100000, ErrorMessage = "La quantité doit être positive")]
            public int Quantite { get; set; }
        }

        public async Task OnGetAsync() => await ChargerAsync();

        public async Task<IActionResult> OnPostAsync()
        {
            if (!await _context.Produits.AnyAsync(p => p.Id == Input.ProduitId && p.Actif))
                ModelState.AddModelError("Input.ProduitId", "Produit introuvable ou désactivé");

            if (await _context.Lots.AnyAsync(l => l.ProduitId == Input.ProduitId && l.NumeroLot == Input.NumeroLot))
                ModelState.AddModelError("Input.NumeroLot", "Ce lot existe déjà pour ce produit");

            // Provisoire : à remplacer par l'utilisateur connecté (F01)
            var utilisateur = await _context.Utilisateurs.FirstOrDefaultAsync();
            if (utilisateur == null)
                ModelState.AddModelError("", "Aucun utilisateur dans la base");

            if (!ModelState.IsValid)
            {
                await ChargerAsync();
                return Page();
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            var lot = new Lot
            {
                ProduitId = Input.ProduitId,
                NumeroLot = Input.NumeroLot,
                DateExpiration = Input.DateExpiration,
                Quantite = Input.Quantite,
                Statut = Input.DateExpiration.Date <= DateTime.Today ? "Quarantaine" : "EnStock"
            };
            _context.Lots.Add(lot);
            await _context.SaveChangesAsync();

            _context.MouvementsStock.Add(new MouvementStock
            {
                ProduitId = lot.ProduitId,
                LotId = lot.Id,
                Type = "Entrée",
                Quantite = lot.Quantite,
                Motif = "Ajout d'un lot",
                Date = DateTime.Now,
                UtilisateurId = utilisateur!.Id
            });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return RedirectToPage();
        }

        private async Task ChargerAsync()
        {
            var produits = await _context.Produits.Where(p => p.Actif).OrderBy(p => p.Nom).ToListAsync();
            Produits = new SelectList(produits, "Id", "Nom");
            Liste = await _context.Lots.Include(l => l.Produit).OrderBy(l => l.DateExpiration).ToListAsync();
        }
    }
}