namespace PharmaGestion.web.Models.Entities
{
    public class JournalAction
    {
        public int Id { get; set; }

        public int UtilisateurId { get; set; }
        public Utilisateur Utilisateur { get; set; } = null!;

        public DateTime DateHeure { get; set; } = DateTime.Now;
        public string TypeAction { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
    }
}