namespace PharmaGestion.web.Models.Entities
{
    public class CommandeAchat
    {
        public int Id { get; set; }
        public int FournisseurId { get; set; }
        public Fournisseur Fournisseur { get; set; } = null!;

        public DateTime DateCommande { get; set; } = DateTime.Now;
        // Statuts: Brouillon, Envoyée, PartiellementReçue, Reçue, Annulée
        public string Statut { get; set; } = "Brouillon";

        public ICollection<LigneCommande> LignesCommande { get; set; } = new List<LigneCommande>();
    }
}