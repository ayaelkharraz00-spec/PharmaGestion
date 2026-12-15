namespace PharmaGestion.web.Models.Entities
{
    public class LigneVente
    {
        public int Id { get; set; }

        public int VenteId { get; set; }
        public Vente Vente { get; set; } = null!;

        public int ProduitId { get; set; }
        public Produit Produit { get; set; } = null!;

        public int LotId { get; set; }
        public Lot Lot { get; set; } = null!;

        public int Quantite { get; set; }
        public decimal PrixUnitaire { get; set; }
    }
}