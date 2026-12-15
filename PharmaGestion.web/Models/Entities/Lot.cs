namespace PharmaGestion.web.Models.Entities
{
    public class Lot
    {
        public int Id { get; set; }
        public int ProduitId { get; set; }
        public Produit Produit { get; set; } = null!;

        public string NumeroLot { get; set; } = string.Empty;
        public DateTime DateExpiration { get; set; }
        public int Quantite { get; set; }
        // Statuts du cahier des charges: EnStock, Réservé, Quarantaine, Périmé, Vendu, Retiré, Épuisé
        public string Statut { get; set; } = "EnStock";
    }
}