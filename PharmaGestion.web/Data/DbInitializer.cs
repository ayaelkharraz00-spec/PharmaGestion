using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Data
{
    public static class DbInitializer
    {
        public static void Seed(PharmaDbContext context)
        {
            if (context.Utilisateurs.Any())
            {
                return; // La base est déjà initialisée
            }

            // 1. Utilisateurs (Rôles: Vendeur, Pharmacien, Administrateur)
            var admin = new Utilisateur
            {
                Nom = "Aya Elkharraz",
                Login = "aya.admin",
                HashMotDePasse = "Admin123!",
                Role = "Administrateur",
                Actif = true
            };
            var pharmacien = new Utilisateur
            {
                Nom = "Assia Lagnadi",
                Login = "assia.pharma",
                HashMotDePasse = "Pharma123!",
                Role = "Pharmacien",
                Actif = true
            };
            var vendeur = new Utilisateur
            {
                Nom = "Fatima Azzahra Sasioui",
                Login = "fatima.vente",
                HashMotDePasse = "Vente123!",
                Role = "Vendeur",
                Actif = true
            };
            context.Utilisateurs.AddRange(admin, pharmacien, vendeur);
            context.SaveChanges();

            // 2. Catégories
            var catAntalgique = new Categorie { Nom = "Antalgiques & Antipyrétiques", Description = "Traitement de la douleur et de la fièvre" };
            var catAntibio = new Categorie { Nom = "Antibiotiques", Description = "Médicaments sur ordonnance" };
            var catVitamines = new Categorie { Nom = "Vitamines & Compléments", Description = "Parapharmacie et immunité" };
            context.Categories.AddRange(catAntalgique, catAntibio, catVitamines);
            context.SaveChanges();

            // 3. Produits
            var doliprane = new Produit
            {
                Nom = "Doliprane 1000mg Boîte de 8",
                CodeBarres = "3400935955838",
                Reference = "DOL-1000",
                PrixVente = 16.50m,
                SeuilAlerte = 15,
                Actif = true,
                CategorieId = catAntalgique.Id
            };
            var augmentin = new Produit
            {
                Nom = "Augmentin 1g/125mg Sachets",
                CodeBarres = "3400936211544",
                Reference = "AUG-1000",
                PrixVente = 89.00m,
                SeuilAlerte = 10,
                Actif = true,
                CategorieId = catAntibio.Id
            };
            var vitamineC = new Produit
            {
                Nom = "Vitamine C 1000mg Effervescente",
                CodeBarres = "3401548291034",
                Reference = "VIT-C1000",
                PrixVente = 45.00m,
                SeuilAlerte = 20, // Stock volontairement bas (8 unités) pour tester l'alerte F07
                Actif = true,
                CategorieId = catVitamines.Id
            };
            context.Produits.AddRange(doliprane, augmentin, vitamineC);
            context.SaveChanges();

            // 4. Lots (avec dates d'expiration variées pour tester FEFO et les alertes péremption)
            var lots = new List<Lot>
            {
                // Doliprane : 2 lots actifs -> FEFO doit vendre LOT-DOL-A (expire dans 20 jours) avant LOT-DOL-B
                new Lot
                {
                    ProduitId = doliprane.Id,
                    NumeroLot = "LOT-DOL-A",
                    DateExpiration = DateTime.Today.AddDays(20), // Proche péremption (< 30 jours -> Alerte F07)
                    Quantite = 10,
                    Statut = "EnStock"
                },
                new Lot
                {
                    ProduitId = doliprane.Id,
                    NumeroLot = "LOT-DOL-B",
                    DateExpiration = DateTime.Today.AddMonths(14),
                    Quantite = 40,
                    Statut = "EnStock"
                },
                // Augmentin : 1 lot sain + 1 lot déjà périmé (doit être ignoré par la vente FEFO)
                new Lot
                {
                    ProduitId = augmentin.Id,
                    NumeroLot = "LOT-AUG-OLD",
                    DateExpiration = DateTime.Today.AddDays(-5),
                    Quantite = 5,
                    Statut = "Périmé"
                },
                new Lot
                {
                    ProduitId = augmentin.Id,
                    NumeroLot = "LOT-AUG-2027",
                    DateExpiration = DateTime.Today.AddMonths(10),
                    Quantite = 25,
                    Statut = "EnStock"
                },
                // Vitamine C : stock total = 8 (< SeuilAlerte 20 -> Alerte stock bas F07)
                new Lot
                {
                    ProduitId = vitamineC.Id,
                    NumeroLot = "LOT-VIT-01",
                    DateExpiration = DateTime.Today.AddMonths(8),
                    Quantite = 8,
                    Statut = "EnStock"
                }
            };
            context.Lots.AddRange(lots);
            context.SaveChanges();

            // 5. Fournisseur par défaut
            context.Fournisseurs.Add(new Fournisseur
            {
                Nom = "Cooper Pharma Maroc",
                Telephone = "0522-45-89-10",
                Courriel = "commandes@cooperpharma.ma",
                Adresse = "Zone Industrielle, Casablanca"
            });

            // 6. Action initiale dans le journal (F10)
            context.JournauxActions.Add(new JournalAction
            {
                UtilisateurId = admin.Id,
                DateHeure = DateTime.Now,
                TypeAction = "Initialisation",
                Detail = "Initialisation de la base de données PharmaGestion avec données de démonstration."
            });

            context.SaveChanges();
        }
    }
}