using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Produits
{
    public class IndexModel : PageModel
    {
        private readonly PharmaDbContext _context;

        public IndexModel(PharmaDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public string? Recherche { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? CategorieId { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool UniquementDisponibles { get; set; }

        public List<Categorie> Categories { get; set; } = new();
        public List<ProduitStockDto> Resultats { get; set; } = new();

        public async Task OnGetAsync()
        {
            Categories = await _context.Categories
                .OrderBy(c => c.Nom)
                .ToListAsync();

            var query = _context.Produits
                .Include(p => p.Categorie)
                .Include(p => p.Lots)
                .Where(p => p.Actif)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(Recherche))
            {
                var terme = Recherche.Trim().ToLower();
                query = query.Where(p =>
                    p.Nom.ToLower().Contains(terme) ||
                    p.CodeBarres.ToLower().Contains(terme) ||
                    p.Reference.ToLower().Contains(terme));
            }

            if (CategorieId.HasValue)
            {
                query = query.Where(p => p.CategorieId == CategorieId.Value);
            }

            var produits = await query
                .OrderBy(p => p.Nom)
                .ToListAsync();

            var aujourdhui = DateTime.Today;

            Resultats = produits.Select(p =>
            {
                // Lots vendables triés selon la règle FEFO (First Expired, First Out)
                var lotsVendables = p.Lots
                    .Where(l => l.Statut == "EnStock" && l.Quantite > 0 && l.DateExpiration >= aujourdhui)
                    .OrderBy(l => l.DateExpiration)
                    .ToList();

                int stockDisponible = lotsVendables.Sum(l => l.Quantite);
                DateTime? prochaineExpiration = lotsVendables.FirstOrDefault()?.DateExpiration;

                return new ProduitStockDto
                {
                    Produit = p,
                    StockDisponible = stockDisponible,
                    ProchaineExpiration = prochaineExpiration,
                    LotsTriesFefo = p.Lots.OrderBy(l => l.DateExpiration).ToList()
                };
            })
            .Where(dto => !UniquementDisponibles || dto.StockDisponible > 0)
            .ToList();
        }

        public class ProduitStockDto
        {
            public Produit Produit { get; set; } = null!;
            public int StockDisponible { get; set; }
            public DateTime? ProchaineExpiration { get; set; }
            public List<Lot> LotsTriesFefo { get; set; } = new();
        }
    }
}