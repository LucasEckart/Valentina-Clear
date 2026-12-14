using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Infrastructure.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // ===== Dominio =====
        public DbSet<Local> Locales => Set<Local>();
        public DbSet<Cliente> Clientes => Set<Cliente>();

        public DbSet<Categoria> Categorias => Set<Categoria>();
        public DbSet<Marca> Marcas => Set<Marca>();
        public DbSet<Producto> Productos => Set<Producto>();

        public DbSet<TipoVenta> TiposVenta => Set<TipoVenta>();
        public DbSet<MedioPago> MediosPago => Set<MedioPago>();

        public DbSet<Venta> Ventas => Set<Venta>();
        public DbSet<VentaItem> VentaItems => Set<VentaItem>();
        public DbSet<LocalVentaCounter> LocalVentaCounters => Set<LocalVentaCounter>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Postgres: extensión para búsquedas sin tildes (EF.Functions.Unaccent)
            modelBuilder.HasPostgresExtension("unaccent");

            // ============================
            // ApplicationUser -> Local
            // ============================
            modelBuilder.Entity<ApplicationUser>(e =>
            {
                e.HasOne(u => u.Local)
                 .WithMany()
                 .HasForeignKey(u => u.LocalId)
                 .OnDelete(DeleteBehavior.Restrict);

                // Permitir múltiples usuarios por local
                e.HasIndex(u => u.LocalId);
            });

            // ============================
            // Local
            // ============================
            modelBuilder.Entity<Local>(e =>
            {
                e.HasIndex(l => l.Nombre).IsUnique();
            });

            // ============================
            // Cliente (global) + LocalAltaId
            // ============================
            modelBuilder.Entity<Cliente>(e =>
            {
                // Unicidad del código POR local
                e.HasIndex(c => new { c.LocalAltaId, c.NumeroCliente })
                 .IsUnique();

                // FK LocalAltaId -> Local (sin navegación en Local)
                e.HasOne<Local>()
                 .WithMany()
                 .HasForeignKey(c => c.LocalAltaId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.Property(c => c.NumeroCliente)
                 .IsRequired()
                 .HasMaxLength(20);

                e.Property(c => c.Celular)
                 .HasMaxLength(30);

                // (Opcional) índice para buscar por apellido/nombre (si se usa mucho)
                e.HasIndex(c => new { c.Apellido, c.Nombre });
            });

            // ============================
            // Categoría / Marca
            // ============================
            modelBuilder.Entity<Categoria>(e =>
            {
                e.HasIndex(c => c.Nombre).IsUnique();
            });

            modelBuilder.Entity<Marca>(e =>
            {
                e.HasIndex(m => m.Nombre).IsUnique();
            });

            // ============================
            // Producto (F-10) -> Categoria / Marca
            // ============================
            modelBuilder.Entity<Producto>(e =>
            {
                e.HasOne(p => p.Categoria)
                 .WithMany(c => c.Productos)
                 .HasForeignKey(p => p.CategoriaId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(p => p.Marca)
                 .WithMany(m => m.Productos)
                 .HasForeignKey(p => p.MarcaId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(p => p.Nombre);

                // Dos productos no pueden tener el mismo código de barras (los NULL no chocan).
                e.HasIndex(p => p.CodigoBarra).IsUnique();
            });

            // ============================
            // TipoVenta
            // ============================
            modelBuilder.Entity<TipoVenta>(e =>
            {
                e.HasIndex(t => t.Descripcion).IsUnique();

                e.Property(t => t.Descripcion)
                 .IsRequired()
                 .HasMaxLength(60);
            });

            // ============================
            // MedioPago
            // ============================
            modelBuilder.Entity<MedioPago>(e =>
            {
                e.HasIndex(m => m.Descripcion).IsUnique();

                e.Property(m => m.Descripcion)
                 .IsRequired()
                 .HasMaxLength(60);
            });

            // ============================
            // Venta -> Local / Cliente / TipoVenta / MedioPago
            // ============================
            modelBuilder.Entity<Venta>(e =>
            {
                e.HasIndex(v => v.Numero).IsUnique();

                e.Property(v => v.Numero)
                 .IsRequired()
                 .HasMaxLength(20);

                e.Property(v => v.Observacion)
                 .HasMaxLength(250);

                e.Property(v => v.Total)
                 .HasColumnType("decimal(18,2)");

                e.HasOne(v => v.Local)
                 .WithMany(l => l.Ventas)
                 .HasForeignKey(v => v.LocalId)
                 .OnDelete(DeleteBehavior.Restrict);

                // F-02: usuario que hizo la venta. Restrict: los usuarios no se borran (se desactivan).
                e.HasOne(v => v.Usuario)
                 .WithMany()
                 .HasForeignKey(v => v.UsuarioId)
                 .IsRequired()
                 .OnDelete(DeleteBehavior.Restrict);

                // El usuario de una venta no se cambia después de crearla.
                e.Property(v => v.UsuarioId).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Throw);

                e.HasOne(v => v.Cliente)
                 .WithMany(c => c.Ventas)
                 .HasForeignKey(v => v.ClienteId)
                 .OnDelete(DeleteBehavior.SetNull);

                e.HasOne(v => v.TipoVenta)
                 .WithMany(tv => tv.Ventas)
                 .HasForeignKey(v => v.TipoVentaId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(v => v.MedioPago)
                 .WithMany(mp => mp.Ventas)
                 .HasForeignKey(v => v.MedioPagoId)
                 .OnDelete(DeleteBehavior.Restrict);

                // Si vas a listar mucho por fecha
                e.HasIndex(v => v.FechaHora);
            });

            // ============================
            // VentaItem -> Venta / Producto
            // ============================
            modelBuilder.Entity<VentaItem>(e =>
            {
                e.HasOne(i => i.Venta)
                 .WithMany(v => v.Items)
                 .HasForeignKey(i => i.VentaId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(i => i.Producto)
                 .WithMany(p => p.VentaItems)
                 .HasForeignKey(i => i.ProductoId)
                 .OnDelete(DeleteBehavior.Restrict);

                // Un producto aparece una sola vez por venta (la venta suma cantidades).
                e.HasIndex(i => new { i.VentaId, i.ProductoId }).IsUnique();

                // Centralizamos decimales (aunque ya tenés attributes)
                e.Property(i => i.PrecioUnitario).HasColumnType("decimal(18,2)");
                e.Property(i => i.Subtotal).HasColumnType("decimal(18,2)");
                e.Property(i => i.Cantidad).HasColumnType("decimal(18,2)");
            });

            modelBuilder.Entity<LocalVentaCounter>(e =>
            {
                e.HasKey(x => x.LocalId);

                e.HasOne(x => x.Local)
                 .WithMany()
                 .HasForeignKey(x => x.LocalId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

        }
    }
}
