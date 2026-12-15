using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Alertes
{
    public class IndexModel : PageModel
    {
        private readonly PharmaDbContext _context;

        public IndexModel(PharmaDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public int JoursHorizon { get; set; } = 30;

        public List<AlerteStockDto> AlertesStockBas { get; set; } = new();
        public List<Lot> LotsPerimes { get; set; } = new();
        public List<Lot> LotsProchePeremption { get; set; } = new();

        [TempData]
        public string? MessageSucces { get; set; }

        public async Task OnGetAsync()
        {
            if (JoursHorizon <= 0) JoursHorizon = 30;

            var aujourdhui = DateTime.Today;
            var dateLimite = aujourdhui.AddDays(JoursHorizon);

            // 1. Alertes Stock Bas / Rupture (calculé sur les lots vendables non périmés)
            var produits = await _context.Produits
                .Include(p => p.Categorie)
                .Include(p => p.Lots)
                .Where(p => p.Actif)
                .ToListAsync();

            AlertesStockBas = produits
                .Select(p =>
                {
                    int stockVendable = p.Lots
                        .Where(l => l.Statut == "EnStock" && l.Quantite > 0 && l.DateExpiration >= aujourdhui)
                        .Sum(l => l.Quantite);

                    return new AlerteStockDto
                    {
                        Produit = p,
                        StockVendable = stockVendable
                    };
                })
                .Where(dto => dto.StockVendable <= dto.Produit.SeuilAlerte)
                .OrderBy(dto => dto.StockVendable)
                .ToList();

            // 2. Lots déjà périmés (Statut Périmé ou DateExpiration dépassée avec quantité > 0)
            LotsPerimes = await _context.Lots
                .Include(l => l.Produit)
                .Where(l => l.Quantite > 0 && (l.Statut == "Périmé" || (l.Statut == "EnStock" && l.DateExpiration < aujourdhui)))
                .OrderBy(l => l.DateExpiration)
                .ToListAsync();

            // 3. Lots proches de la péremption (dans les JoursHorizon prochains jours)
            LotsProchePeremption = await _context.Lots
                .Include(l => l.Produit)
                .Where(l => l.Statut == "EnStock" && l.Quantite > 0 && l.DateExpiration >= aujourdhui && l.DateExpiration <= dateLimite)
                .OrderBy(l => l.DateExpiration)
                .ToListAsync();
        }

        // Action rapide : retirer un lot périmé de la circulation (Statut -> Retiré, quantité -> 0) + log F10
        public async Task<IActionResult> OnPostRetirerLotPerimeAsync(int lotId)
        {
            var lot = await _context.Lots
                .Include(l => l.Produit)
                .FirstOrDefaultAsync(l => l.Id == lotId);

            if (lot != null && lot.Quantite > 0)
            {
                var utilisateur = await _context.Utilisateurs.FirstAsync(u => u.Actif);
                int qteRetiree = lot.Quantite;

                lot.Statut = "Retiré";
                lot.Quantite = 0;

                _context.MouvementsStock.Add(new MouvementStock
                {
                    ProduitId = lot.ProduitId,
                    LotId = lot.Id,
                    Type = "Ajustement",
                    Quantite = -qteRetiree,
                    Motif = $"Retrait lot périmé {lot.NumeroLot}",
                    Date = DateTime.Now,
                    UtilisateurId = utilisateur.Id
                });

                _context.JournauxActions.Add(new JournalAction
                {
                    UtilisateurId = utilisateur.Id,
                    DateHeure = DateTime.Now,
                    TypeAction = "RetraitPéremption",
                    Detail = $"Retrait du lot périmé {lot.NumeroLot} ({lot.Produit.Nom}, {qteRetiree} unités)."
                });

                await _context.SaveChangesAsync();
                MessageSucces = $"Le lot périmé {lot.NumeroLot} ({qteRetiree} unités) a été retiré du stock.";
            }

            return RedirectToPage(new { JoursHorizon });
        }

        public class AlerteStockDto
        {
            public Produit Produit { get; set; } = null!;
            public int StockVendable { get; set; }
        }
    }
}