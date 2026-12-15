namespace PharmaGestion.web.Models.Entities
{
    public class MouvementStock
    {
        public int Id { get; set; }

        public int ProduitId { get; set; }
        public Produit Produit { get; set; } = null!;

        public int LotId { get; set; }
        public Lot Lot { get; set; } = null!;

        // Types: Entrée, SortieVente, AnnulationVente, Ajustement
        public string Type { get; set; } = string.Empty;
        public int Quantite { get; set; }
        public string Motif { get; set; } = string.Empty;
        public DateTime Date { get; set; } = DateTime.Now;

        public int UtilisateurId { get; set; }
        public Utilisateur Utilisateur { get; set; } = null!;
    }
}