namespace PharmaGestion.web.Models.Entities
{
    public class Utilisateur
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;
        public string HashMotDePasse { get; set; } = string.Empty;
        // Rôles: Vendeur, Pharmacien, Administrateur
        public string Role { get; set; } = "Vendeur";
        public bool Actif { get; set; } = true;
    }
}