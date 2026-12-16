using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Appro
{
    public class CommandesModel : PageModel
    {
        private readonly PharmaDbContext _context;
        public CommandesModel(PharmaDbContext context) => _context = context;

        [BindProperty]
        public CommandeForm Input { get; set; } = new();
        public SelectList Fournisseurs { get; set; } = default!;
        public SelectList Produits { get; set; } = default!;
        public List<Ligne> Liste { get; set; } = new();

        public record Ligne(int Id, DateTime Date, string Fournisseur, string Produit, int Commandee, int Recue, string Statut);

        public class CommandeForm
        {
            [Range(1, int.MaxValue, ErrorMessage = "Choisissez un fournisseur")]
            public int FournisseurId { get; set; }

            [Range(1, int.MaxValue, ErrorMessage = "Choisissez un produit")]
            public int ProduitId { get; set; }

            [Range(1, 100000, ErrorMessage = "La quantité doit être positive")]
            public int Quantite { get; set; }

            [Range(0.01, 100000, ErrorMessage = "Le prix doit être positif")]
            public decimal PrixAchat { get; set; }
        }

        public async Task OnGetAsync() => await ChargerAsync();

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await ChargerAsync();
                return Page();
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            var commande = new CommandeAchat
            {
                FournisseurId = Input.FournisseurId,
                DateCommande = DateTime.Now,
                Statut = "En attente"
            };
            _context.CommandesAchat.Add(commande);
            await _context.SaveChangesAsync();

            _context.LignesCommande.Add(new LigneCommande
            {
                CommandeAchatId = commande.Id,
                ProduitId = Input.ProduitId,
                QuantiteCommandee = Input.Quantite,
                QuantiteRecue = 0,
                PrixAchat = Input.PrixAchat
            });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return RedirectToPage();
        }

        private async Task ChargerAsync()
        {
            Fournisseurs = new SelectList(await _context.Fournisseurs.ToListAsync(), "Id", "Nom");
            Produits = new SelectList(await _context.Produits.Where(p => p.Actif).ToListAsync(), "Id", "Nom");

            Liste = await (from l in _context.LignesCommande
                           join c in _context.CommandesAchat on l.CommandeAchatId equals c.Id
                           join f in _context.Fournisseurs on c.FournisseurId equals f.Id
                           join p in _context.Produits on l.ProduitId equals p.Id
                           orderby c.DateCommande descending
                           select new Ligne(l.Id, c.DateCommande, f.Nom, p.Nom,
                               l.QuantiteCommandee, l.QuantiteRecue, c.Statut)).ToListAsync();
        }
    }
}