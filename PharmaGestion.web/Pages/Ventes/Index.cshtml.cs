using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Ventes
{
    public class IndexModel : PageModel
    {
        private readonly PharmaDbContext _context;

        public IndexModel(PharmaDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public int ProduitId { get; set; }

        [BindProperty]
        public int Quantite { get; set; } = 1;

        [BindProperty]
        public string ModePaiement { get; set; } = "Espèces";

        [BindProperty]
        public int UtilisateurId { get; set; }

        public List<ProduitVenteOption> ProduitsDisponibles { get; set; } = new();
        public List<Utilisateur> Utilisateurs { get; set; } = new();
        public List<Vente> VentesRecentes { get; set; } = new();

        [TempData]
        public string? MessageSucces { get; set; }

        [TempData]
        public string? MessageErreur { get; set; }

        public async Task OnGetAsync()
        {
            await ChargerDonneesAsync();
        }

        public async Task<IActionResult> OnPostCreerVenteAsync()
        {
            if (Quantite <= 0)
            {
                MessageErreur = "La quantité doit être supérieure à 0.";
                return RedirectToPage();
            }

            var produit = await _context.Produits
                .Include(p => p.Lots)
                .FirstOrDefaultAsync(p => p.Id == ProduitId && p.Actif);

            if (produit == null)
            {
                MessageErreur = "Produit introuvable ou inactif.";
                return RedirectToPage();
            }

            var aujourdhui = DateTime.Today;

            // Sélection FEFO : lots EnStock, quantité > 0, non périmés, triés par date d'expiration croissante
            var lotsFefo = produit.Lots
                .Where(l => l.Statut == "EnStock" && l.Quantite > 0 && l.DateExpiration >= aujourdhui)
                .OrderBy(l => l.DateExpiration)
                .ToList();

            int stockTotalDisponible = lotsFefo.Sum(l => l.Quantite);
            if (stockTotalDisponible < Quantite)
            {
                MessageErreur = $"Stock FEFO insuffisant pour {produit.Nom} (disponible : {stockTotalDisponible}, demandé : {Quantite}).";
                return RedirectToPage();
            }

            var vendeur = await _context.Utilisateurs.FindAsync(UtilisateurId)
                          ?? await _context.Utilisateurs.FirstAsync(u => u.Actif);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var vente = new Vente
                {
                    DateHeure = DateTime.Now,
                    UtilisateurId = vendeur.Id,
                    Total = produit.PrixVente * Quantite,
                    ModePaiement = ModePaiement,
                    Statut = "Validée"
                };

                _context.Ventes.Add(vente);
                await _context.SaveChangesAsync();

                int resteADeduire = Quantite;
                var detailsLotsUtilises = new List<string>();

                foreach (var lot in lotsFefo)
                {
                    if (resteADeduire <= 0) break;

                    int quantitePrelevee = Math.Min(lot.Quantite, resteADeduire);
                    lot.Quantite -= quantitePrelevee;
                    if (lot.Quantite == 0)
                    {
                        lot.Statut = "Épuisé";
                    }

                    resteADeduire -= quantitePrelevee;

                    _context.LignesVente.Add(new LigneVente
                    {
                        VenteId = vente.Id,
                        ProduitId = produit.Id,
                        LotId = lot.Id,
                        Quantite = quantitePrelevee,
                        PrixUnitaire = produit.PrixVente
                    });

                    _context.MouvementsStock.Add(new MouvementStock
                    {
                        ProduitId = produit.Id,
                        LotId = lot.Id,
                        Type = "SortieVente",
                        Quantite = -quantitePrelevee,
                        Motif = $"Vente comptoir #{vente.Id}",
                        Date = DateTime.Now,
                        UtilisateurId = vendeur.Id
                    });

                    detailsLotsUtilises.Add($"{lot.NumeroLot} (-{quantitePrelevee})");
                }

                // Traçabilité F10
                _context.JournauxActions.Add(new JournalAction
                {
                    UtilisateurId = vendeur.Id,
                    DateHeure = DateTime.Now,
                    TypeAction = "Vente",
                    Detail = $"Vente #{vente.Id} validée : {Quantite}x {produit.Nom} ({vente.Total:0.00} DH) via FEFO [{string.Join(", ", detailsLotsUtilises)}]."
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                MessageSucces = $"Vente #{vente.Id} validée ({vente.Total:0.00} DH). Lots prélevés (FEFO) : {string.Join(", ", detailsLotsUtilises)}.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                MessageErreur = $"Erreur lors de l'enregistrement de la vente : {ex.Message}";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostAnnulerVenteAsync(int venteId)
        {
            var vente = await _context.Ventes
                .Include(v => v.LignesVente)
                    .ThenInclude(lv => lv.Lot)
                .Include(v => v.LignesVente)
                    .ThenInclude(lv => lv.Produit)
                .FirstOrDefaultAsync(v => v.Id == venteId);

            if (vente == null)
            {
                MessageErreur = "Vente introuvable.";
                return RedirectToPage();
            }

            if (vente.Statut == "Annulée")
            {
                MessageErreur = $"La vente #{vente.Id} est déjà annulée.";
                return RedirectToPage();
            }

            var utilisateur = await _context.Utilisateurs.FirstAsync(u => u.Actif);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                vente.Statut = "Annulée";

                foreach (var ligne in vente.LignesVente)
                {
                    ligne.Lot.Quantite += ligne.Quantite;
                    if (ligne.Lot.Statut == "Épuisé" && ligne.Lot.DateExpiration >= DateTime.Today)
                    {
                        ligne.Lot.Statut = "EnStock";
                    }

                    _context.MouvementsStock.Add(new MouvementStock
                    {
                        ProduitId = ligne.ProduitId,
                        LotId = ligne.LotId,
                        Type = "AnnulationVente",
                        Quantite = ligne.Quantite,
                        Motif = $"Annulation vente #{vente.Id}",
                        Date = DateTime.Now,
                        UtilisateurId = utilisateur.Id
                    });
                }

                // Traçabilité F10
                _context.JournauxActions.Add(new JournalAction
                {
                    UtilisateurId = utilisateur.Id,
                    DateHeure = DateTime.Now,
                    TypeAction = "AnnulationVente",
                    Detail = $"Annulation de la vente #{vente.Id} ({vente.Total:0.00} DH) et réintégration du stock par lot."
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                MessageSucces = $"Vente #{vente.Id} annulée et quantités remises en stock dans leurs lots d'origine.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                MessageErreur = $"Erreur lors de l'annulation : {ex.Message}";
            }

            return RedirectToPage();
        }

        private async Task ChargerDonneesAsync()
        {
            var aujourdhui = DateTime.Today;

            Utilisateurs = await _context.Utilisateurs
                .Where(u => u.Actif)
                .OrderBy(u => u.Nom)
                .ToListAsync();

            var produits = await _context.Produits
                .Include(p => p.Lots)
                .Where(p => p.Actif)
                .OrderBy(p => p.Nom)
                .ToListAsync();

            ProduitsDisponibles = produits.Select(p =>
            {
                int stockFefo = p.Lots
                    .Where(l => l.Statut == "EnStock" && l.Quantite > 0 && l.DateExpiration >= aujourdhui)
                    .Sum(l => l.Quantite);

                return new ProduitVenteOption
                {
                    Id = p.Id,
                    Libelle = $"{p.Nom} ({p.PrixVente:0.00} DH) — Stock vendable : {stockFefo}"
                };
            }).ToList();

            VentesRecentes = await _context.Ventes
                .Include(v => v.Utilisateur)
                .Include(v => v.LignesVente)
                    .ThenInclude(lv => lv.Produit)
                .Include(v => v.LignesVente)
                    .ThenInclude(lv => lv.Lot)
                .OrderByDescending(v => v.DateHeure)
                .Take(20)
                .ToListAsync();
        }

        public class ProduitVenteOption
        {
            public int Id { get; set; }
            public string Libelle { get; set; } = string.Empty;
        }
    }
}