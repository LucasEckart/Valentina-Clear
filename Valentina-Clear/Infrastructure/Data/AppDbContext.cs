using System.Text.Json;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Valentina_Clear.Infrastructure.Historial;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Infrastructure.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        // Los acentos se guardan tal cual en el jsonb ("Categoría", no "Categor\u00EDa").
        private static readonly JsonSerializerOptions JsonHistorial = new(JsonSerializerDefaults.Web)
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly IUsuarioActual _usuarioActual;
        private readonly Bitacora _bitacora = new();

        public AppDbContext(DbContextOptions<AppDbContext> options, IUsuarioActual usuarioActual) : base(options)
        {
            _usuarioActual = usuarioActual;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // F-03: escribe el historial dentro de la transacción, justo antes de confirmarla.
            optionsBuilder.AddInterceptors(HistorialInterceptor.Instancia);
        }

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

        // F-06: el stock es la suma de los movimientos. Solo se leen y se insertan (un trigger de la base lo asegura).
        public DbSet<MovimientoStock> MovimientosStock => Set<MovimientoStock>();

        // F-03: solo se lee y se inserta (lo escribe este contexto al guardar; ver Infrastructure/Historial).
        public DbSet<RegistroHistorial> Historial => Set<RegistroHistorial>();

        // ============================
        // Historial (F-03): todo lo que se guarda queda registrado en la misma transacción
        // ============================

        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            ChangeTracker.DetectChanges();
            Bitacora.ExigirHistorialIntacto(this);
            ExigirMovimientosIntactos();

            var capturas = await Bitacora.CapturarAsync(this);
            if (capturas.Count == 0)
                return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

            var (usuarioId, usuarioNombre) = await QuienAsync(cancellationToken);

            // Dentro de una transacción del servicio: el registro se escribe cuando se confirme.
            if (Database.CurrentTransaction != null)
            {
                var n = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
                _bitacora.Acumular(capturas, usuarioId, usuarioNombre);
                return n;
            }

            // Sin transacción: se abre una, para que el cambio y su registro se guarden juntos.
            await using var tx = await Database.BeginTransactionAsync(cancellationToken);
            var filas = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            _bitacora.Acumular(capturas, usuarioId, usuarioNombre);
            await tx.CommitAsync(cancellationToken); // HistorialInterceptor escribe el registro antes de confirmar
            return filas;
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
            => throw new InvalidOperationException("Usá SaveChangesAsync: el historial se arma con consultas asincrónicas.");

        /// <summary>F-06: los movimientos de stock no se modifican ni se borran; un error se corrige con otro movimiento.</summary>
        private void ExigirMovimientosIntactos()
        {
            if (ChangeTracker.Entries<MovimientoStock>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
                throw new InvalidOperationException("Los movimientos de stock no se pueden modificar ni borrar.");
        }

        public bool HayHistorialPendiente => _bitacora.HayPendientes;

        public void DescartarHistorialPendiente() => _bitacora.Descartar();

        /// <summary>Lo llama HistorialInterceptor antes de confirmar la transacción.</summary>
        public async Task EscribirHistorialAsync(CancellationToken cancellationToken)
        {
            // Si quedó algún cambio sin guardar, se guarda (y se registra) antes de cerrar.
            if (ChangeTracker.HasChanges())
                await SaveChangesAsync(cancellationToken);

            if (!_bitacora.HayPendientes) return;

            Historial.AddRange(_bitacora.Tomar());
            await base.SaveChangesAsync(true, cancellationToken);
        }

        private async Task<(string? Id, string Nombre)> QuienAsync(CancellationToken ct)
        {
            var id = _usuarioActual.Id;
            if (id == null) return (null, "Sistema");

            var nombre = await Users.AsNoTracking().Where(u => u.Id == id).Select(u => u.UserName).FirstOrDefaultAsync(ct);
            return (id, nombre ?? _usuarioActual.Nombre ?? "Sin nombre");
        }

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

            // ============================
            // MovimientoStock (F-06) -> Producto / Venta / cuenta.
            // La migración le agrega un trigger que rechaza UPDATE, DELETE y TRUNCATE.
            // ============================
            modelBuilder.Entity<MovimientoStock>(e =>
            {
                e.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(30);
                e.Property(m => m.Cantidad).HasColumnType("decimal(18,2)");
                e.Property(m => m.Motivo).HasMaxLength(250);

                e.HasOne(m => m.Producto)
                 .WithMany(p => p.MovimientosStock)
                 .HasForeignKey(m => m.ProductoId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(m => m.Venta)
                 .WithMany()
                 .HasForeignKey(m => m.VentaId)
                 .OnDelete(DeleteBehavior.Restrict);

                // Restrict: las cuentas no se borran (se desactivan).
                e.HasOne<ApplicationUser>()
                 .WithMany()
                 .HasForeignKey(m => m.UsuarioId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(m => new { m.ProductoId, m.Id });
                e.HasIndex(m => m.VentaId);
            });

            modelBuilder.Entity<LocalVentaCounter>(e =>
            {
                e.HasKey(x => x.LocalId);

                e.HasOne(x => x.Local)
                 .WithMany()
                 .HasForeignKey(x => x.LocalId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // ============================
            // Historial (F-03). La migración le agrega un trigger que rechaza UPDATE, DELETE y TRUNCATE.
            // ============================
            modelBuilder.Entity<RegistroHistorial>(e =>
            {
                e.ToTable("Historial");

                e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(30);
                e.Property(x => x.Accion).HasConversion<string>().HasMaxLength(30);
                e.Property(x => x.UsuarioNombre).IsRequired().HasMaxLength(256);
                e.Property(x => x.EntidadId).IsRequired().HasMaxLength(450);
                e.Property(x => x.EntidadNombre).IsRequired().HasMaxLength(300);

                e.Property(x => x.Cambios)
                 .HasColumnType("jsonb")
                 .HasConversion(
                     v => JsonSerializer.Serialize(v, JsonHistorial),
                     v => JsonSerializer.Deserialize<List<CambioCampo>>(v, JsonHistorial) ?? new List<CambioCampo>(),
                     new ValueComparer<List<CambioCampo>>(
                         (a, b) => JsonSerializer.Serialize(a, JsonHistorial) == JsonSerializer.Serialize(b, JsonHistorial),
                         v => JsonSerializer.Serialize(v, JsonHistorial).GetHashCode(),
                         v => JsonSerializer.Deserialize<List<CambioCampo>>(JsonSerializer.Serialize(v, JsonHistorial), JsonHistorial)!));

                // Restrict: las cuentas no se borran (se desactivan).
                e.HasOne<ApplicationUser>()
                 .WithMany()
                 .HasForeignKey(x => x.UsuarioId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(x => x.FechaHora);
                e.HasIndex(x => x.UsuarioId);
                e.HasIndex(x => new { x.Tipo, x.FechaHora });
            });

        }
    }
}
