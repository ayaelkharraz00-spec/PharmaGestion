using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Appro
{
    public class ReceptionModel : PageModel
    {
        private readonly PharmaDbContext _context;
        public ReceptionModel(PharmaDbContext context) => _context = context;

        [BindProperty]
        public ReceptionForm Input { get; set; } = new();
        public SelectList Lignes { get; set; } = default!;

        [TempData]
        public string? Message { get; set; }

        public class ReceptionForm
        {
            [Range(1, int.MaxValue, ErrorMessage = "Choisissez une commande")]
            public int LigneId { get; set; }

            [Required(ErrorMessage = "Le numéro de lot est obligatoire")]
            public string NumeroLot { get; set; } = string.Empty;

            public DateTime DateExpiration { get; set; } = DateTime.Today.AddYears(1);

            [Range(1, 100000, ErrorMessage = "La quantité doit être positive")]
            public int Quantite { get; set; }
        }

        public async Task OnGetAsync() => await ChargerAsync();

        public async Task<IActionResult> OnPostAsync()
        {
            var ligne = await _context.LignesCommande.FindAsync(Input.LigneId);
            var utilisateur = await _context.Utilisateurs.FirstOrDefaultAsync(); // provisoire (F01)
            Lot? lot = null;

            if (ligne == null || utilisateur == null)
                ModelState.AddModelError("", "Commande ou utilisateur introuvable");
            else
            {
                if (Input.Quantite > ligne.QuantiteCommandee - ligne.QuantiteRecue)
                    ModelState.AddModelError("Input.Quantite", "Écart : quantité supérieure au reste à recevoir");

                lot = await _context.Lots.FirstOrDefaultAsync(l =>
                    l.ProduitId == ligne.ProduitId && l.NumeroLot == Input.NumeroLot);

                if (lot != null && lot.DateExpiration.Date != Input.DateExpiration.Date)
                    ModelState.AddModelError("Input.DateExpiration", "Ce lot existe avec une autre date");
            }

            if (!ModelState.IsValid)
            {
                await ChargerAsync();
                return Page();
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            bool perime = Input.DateExpiration.Date <= DateTime.Today;

            if (lot == null)
            {
                lot = new Lot
                {
                    ProduitId = ligne!.ProduitId,
                    NumeroLot = Input.NumeroLot,
                    DateExpiration = Input.DateExpiration,
                    Statut = perime ? "Quarantaine" : "EnStock"
                };
                _context.Lots.Add(lot);
            }
            lot.Quantite += Input.Quantite;
            await _context.SaveChangesAsync();

            _context.MouvementsStock.Add(new MouvementStock
            {
                ProduitId = lot.ProduitId,
                LotId = lot.Id,
                Type = "Entrée",
                Quantite = Input.Quantite,
                Motif = "Réception de commande",
                Date = DateTime.Now,
                UtilisateurId = utilisateur!.Id
            });

            ligne!.QuantiteRecue += Input.Quantite;
            int reste = ligne.QuantiteCommandee - ligne.QuantiteRecue;

            var commande = await _context.CommandesAchat.FindAsync(ligne.CommandeAchatId);
            commande!.Statut = reste == 0 ? "Reçue" : "Reçue partiellement";

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            Message = reste == 0 ? "Réception complète" : $"Écart : il reste {reste} unités à recevoir";
            return RedirectToPage();
        }

        private async Task ChargerAsync()
        {
            var lignes = await (from l in _context.LignesCommande
                                join p in _context.Produits on l.ProduitId equals p.Id
                                where l.QuantiteRecue < l.QuantiteCommandee
                                select new { l.Id, p.Nom, Reste = l.QuantiteCommandee - l.QuantiteRecue })
                               .ToListAsync();

            Lignes = new SelectList(
                lignes.Select(x => new { x.Id, Texte = $"{x.Nom} (reste {x.Reste})" }), "Id", "Texte");
        }
    }
}