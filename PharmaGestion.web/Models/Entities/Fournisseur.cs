namespace PharmaGestion.web.Models.Entities
{
    public class Fournisseur
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string Telephone { get; set; } = string.Empty;
        public string Courriel { get; set; } = string.Empty;
        public string? Adresse { get; set; }

        public ICollection<CommandeAchat> Commandes { get; set; } = new List<CommandeAchat>();
    }
}