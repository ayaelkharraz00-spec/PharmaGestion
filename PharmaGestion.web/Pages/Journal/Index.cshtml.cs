using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Data;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Pages.Journal
{
    public class IndexModel : PageModel
    {
        private readonly PharmaDbContext _context;

        public IndexModel(PharmaDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public int? UtilisateurId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? TypeAction { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? DateDebut { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? DateFin { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? MotCle { get; set; }

        public List<Utilisateur> Utilisateurs { get; set; } = new();
        public List<string> TypesActions { get; set; } = new();
        public List<JournalAction> Entrees { get; set; } = new();

        public async Task OnGetAsync()
        {
            Utilisateurs = await _context.Utilisateurs
                .OrderBy(u => u.Nom)
                .ToListAsync();

            TypesActions = await _context.JournauxActions
                .Select(j => j.TypeAction)
                .Distinct()
                .OrderBy(t => t)
                .ToListAsync();

            var query = _context.JournauxActions
                .Include(j => j.Utilisateur)
                .AsQueryable();

            if (UtilisateurId.HasValue)
            {
                query = query.Where(j => j.UtilisateurId == UtilisateurId.Value);
            }

            if (!string.IsNullOrWhiteSpace(TypeAction))
            {
                query = query.Where(j => j.TypeAction == TypeAction);
            }

            if (DateDebut.HasValue)
            {
                query = query.Where(j => j.DateHeure >= DateDebut.Value.Date);
            }

            if (DateFin.HasValue)
            {
                var finJournee = DateFin.Value.Date.AddDays(1);
                query = query.Where(j => j.DateHeure < finJournee);
            }

            if (!string.IsNullOrWhiteSpace(MotCle))
            {
                var terme = MotCle.Trim().ToLower();
                query = query.Where(j => j.Detail.ToLower().Contains(terme));
            }

            Entrees = await query
                .OrderByDescending(j => j.DateHeure)
                .Take(200)
                .ToListAsync();
        }
    }
}