namespace PharmaGestion.web.Models.Entities
{
    public class Produit
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string CodeBarres { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public decimal PrixVente { get; set; }
        public int SeuilAlerte { get; set; }
        public bool Actif { get; set; } = true;

        public int? CategorieId { get; set; }
        public Categorie? Categorie { get; set; }

        public ICollection<Lot> Lots { get; set; } = new List<Lot>();
    }
}