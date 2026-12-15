namespace PharmaGestion.web.Models.Entities
{
    public class Vente
    {
        public int Id { get; set; }
        public DateTime DateHeure { get; set; } = DateTime.Now;

        public int UtilisateurId { get; set; }
        public Utilisateur Utilisateur { get; set; } = null!;

        public decimal Total { get; set; }
        public string ModePaiement { get; set; } = "Espèces";
        // Statuts: Validée, Annulée
        public string Statut { get; set; } = "Validée";

        public ICollection<LigneVente> LignesVente { get; set; } = new List<LigneVente>();
    }
}