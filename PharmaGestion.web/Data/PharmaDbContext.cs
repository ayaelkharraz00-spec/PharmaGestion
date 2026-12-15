using Microsoft.EntityFrameworkCore;
using PharmaGestion.web.Models.Entities;

namespace PharmaGestion.web.Data
{
    public class PharmaDbContext : DbContext
    {
        public PharmaDbContext(DbContextOptions<PharmaDbContext> options) : base(options)
        {
        }

        public DbSet<Categorie> Categories { get; set; }
        public DbSet<Produit> Produits { get; set; }
        public DbSet<Lot> Lots { get; set; }
        public DbSet<Utilisateur> Utilisateurs { get; set; }
        public DbSet<Vente> Ventes { get; set; }
        public DbSet<LigneVente> LignesVente { get; set; }
        public DbSet<MouvementStock> MouvementsStock { get; set; }
        public DbSet<JournalAction> JournauxActions { get; set; }
        public DbSet<Fournisseur> Fournisseurs { get; set; }
        public DbSet<CommandeAchat> CommandesAchat { get; set; }
        public DbSet<LigneCommande> LignesCommande { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Index uniques exigés par le cahier des charges
            modelBuilder.Entity<Produit>()
                .HasIndex(p => p.CodeBarres)
                .IsUnique();

            modelBuilder.Entity<Produit>()
                .HasIndex(p => p.Reference)
                .IsUnique();

            modelBuilder.Entity<Utilisateur>()
                .HasIndex(u => u.Login)
                .IsUnique();

            modelBuilder.Entity<Lot>()
                .HasIndex(l => new { l.ProduitId, l.NumeroLot })
                .IsUnique();

            // Précision des montants monétaires en SQL Server
            modelBuilder.Entity<Produit>()
                .Property(p => p.PrixVente)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Vente>()
                .Property(v => v.Total)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<LigneVente>()
                .Property(lv => lv.PrixUnitaire)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<LigneCommande>()
                .Property(lc => lc.PrixAchat)
                .HasColumnType("decimal(18,2)");

            // Éviter les cycles de suppression en cascade sur SQL Server
            modelBuilder.Entity<LigneVente>()
                .HasOne(lv => lv.Lot)
                .WithMany()
                .HasForeignKey(lv => lv.LotId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LigneVente>()
                .HasOne(lv => lv.Produit)
                .WithMany()
                .HasForeignKey(lv => lv.ProduitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MouvementStock>()
                .HasOne(m => m.Lot)
                .WithMany()
                .HasForeignKey(m => m.LotId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MouvementStock>()
                .HasOne(m => m.Produit)
                .WithMany()
                .HasForeignKey(m => m.ProduitId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}