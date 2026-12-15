namespace PharmaGestion.web.Models.Entities
{
    public class LigneCommande
    {
        public int Id { get; set; }
        public int CommandeAchatId { get; set; }
        public CommandeAchat CommandeAchat { get; set; } = null!;

        public int ProduitId { get; set; }
        public Produit Produit { get; set; } = null!;

        public int QuantiteCommandee { get; set; }
        public int QuantiteRecue { get; set; }
        public decimal PrixAchat { get; set; }
    }
}