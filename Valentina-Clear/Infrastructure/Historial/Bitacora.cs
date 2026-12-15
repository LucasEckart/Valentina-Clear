using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;

namespace Valentina_Clear.Infrastructure.Historial
{
    /// <summary>
    /// F-03: arma los registros del historial a partir de lo que AppDbContext está por guardar.
    ///
    /// Cómo se usa (desde AppDbContext.SaveChangesAsync):
    /// 1. <see cref="CapturarAsync"/> antes de guardar: mira qué cambió, cómo estaba y cómo queda.
    /// 2. Se guarda el cambio.
    /// 3. <see cref="Acumular"/>: los registros quedan pendientes hasta que se confirme la transacción.
    ///    Dentro de una misma transacción, los cambios a la misma cosa se juntan en un solo registro
    ///    (crear una cuenta y darle un perfil = "Creó la cuenta juana", con su perfil).
    /// 4. Justo antes de confirmar la transacción, HistorialInterceptor los escribe.
    ///    Así el cambio y su registro se confirman juntos, o no se guarda ninguno.
    /// </summary>
    public sealed class Bitacora
    {
        private readonly List<RegistroHistorial> _pendientes = new();

        public bool HayPendientes => _pendientes.Count > 0;

        public void Descartar() => _pendientes.Clear();

        public List<RegistroHistorial> Tomar()
        {
            var lista = _pendientes.ToList();
            _pendientes.Clear();
            return lista;
        }

        /// <summary>Límite duro de F-03: el historial no se modifica ni se borra desde el sistema.</summary>
        public static void ExigirHistorialIntacto(DbContext db)
        {
            if (db.ChangeTracker.Entries<RegistroHistorial>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
                throw new InvalidOperationException("El historial no se puede modificar ni borrar.");
        }

        public static async Task<List<Captura>> CapturarAsync(AppDbContext db)
        {
            var nombres = new NombresHistorial(db);
            var capturas = new List<Captura>();

            foreach (var entry in db.ChangeTracker.Entries().ToList())
            {
                if (entry.State is EntityState.Unchanged or EntityState.Detached) continue;

                var tipo = entry.Metadata.ClrType;

                if (ReglasHistorial.Reglas.TryGetValue(tipo, out var regla))
                {
                    if (regla.Registrar != null && !regla.Registrar(entry.Entity)) continue;

                    var c = await CapturarAsync(entry, regla, nombres);
                    if (c != null) capturas.Add(c);
                }
                else if (tipo == typeof(IdentityUserRole<string>))
                {
                    capturas.Add(await CapturarPerfilAsync(entry, nombres));
                }
                else if (!ReglasHistorial.Especiales.ContainsKey(tipo) && !ReglasHistorial.Excluidos.ContainsKey(tipo))
                {
                    throw new InvalidOperationException(
                        $"{tipo.Name} no tiene decisión de historial: agregalo a ReglasHistorial (Reglas, Especiales o Excluidos).");
                }
            }

            return capturas;
        }

        private static async Task<Captura?> CapturarAsync(EntityEntry entry, Regla regla, NombresHistorial nombres)
        {
            var antes = new Valores(p => entry.OriginalValues[p], entry.Entity, nombres);
            var despues = new Valores(p => entry.CurrentValues[p], entry.Entity, nombres);
            var cambios = new List<CambioCampo>();

            switch (entry.State)
            {
                case EntityState.Added:
                    foreach (var campo in regla.Campos.Where(c => !c.Oculto))
                    {
                        var valor = await campo.Mostrar(despues);
                        if (valor != null) cambios.Add(new CambioCampo { Campo = campo.Nombre, Despues = valor });
                    }
                    return new Captura(regla.Tipo, AccionHistorial.Alta, entry, await regla.Nombre(despues), cambios);

                case EntityState.Deleted:
                    foreach (var campo in regla.Campos.Where(c => !c.Oculto))
                    {
                        var valor = await campo.Mostrar(antes);
                        if (valor != null) cambios.Add(new CambioCampo { Campo = campo.Nombre, Antes = valor });
                    }
                    return new Captura(regla.Tipo, AccionHistorial.Baja, entry, await regla.Nombre(antes), cambios);

                case EntityState.Modified:
                    // Se comparan los valores y no la marca de "modificado": Identity marca toda la fila
                    // aunque no cambie nada.
                    foreach (var campo in regla.Campos)
                    {
                        if (campo.AlCambiarEstado)
                        {
                            var valor = await campo.Mostrar(despues);
                            if (valor != null) cambios.Add(new CambioCampo { Campo = campo.Nombre, Despues = valor });
                            continue;
                        }

                        if (!campo.Propiedades.Any(p => Cambio(entry, p))) continue;

                        if (campo.Oculto)
                        {
                            cambios.Add(new CambioCampo { Campo = campo.Nombre, Despues = ReglasHistorial.ContrasenaCambiada });
                            continue;
                        }

                        var a = await campo.Mostrar(antes);
                        var d = await campo.Mostrar(despues);
                        if (a != d) cambios.Add(new CambioCampo { Campo = campo.Nombre, Antes = a, Despues = d });
                    }

                    var accion = AccionHistorial.Cambio;
                    if (regla.PropiedadEstado != null && Cambio(entry, regla.PropiedadEstado))
                        accion = regla.AccionPorEstado?.Invoke(entry.OriginalValues[regla.PropiedadEstado], entry.CurrentValues[regla.PropiedadEstado])
                                 ?? AccionHistorial.Cambio;

                    // Sin nada del negocio que haya cambiado (por ejemplo, la fecha del último ingreso), no hay registro.
                    if (accion == AccionHistorial.Cambio && cambios.Count == 0) return null;

                    return new Captura(regla.Tipo, accion, entry, await regla.Nombre(despues), cambios);

                default:
                    return null;
            }
        }

        private static bool Cambio(EntityEntry entry, string propiedad)
            => !Equals(entry.OriginalValues[propiedad], entry.CurrentValues[propiedad]);

        /// <summary>Dar o quitar un perfil es un cambio en la cuenta: campo "Perfil".</summary>
        private static async Task<Captura> CapturarPerfilAsync(EntityEntry entry, NombresHistorial nombres)
        {
            var usuarioId = (string)entry.Property(nameof(IdentityUserRole<string>.UserId)).CurrentValue!;
            var perfil = await nombres.PerfilAsync((string?)entry.Property(nameof(IdentityUserRole<string>.RoleId)).CurrentValue);

            var cambio = entry.State == EntityState.Deleted
                ? new CambioCampo { Campo = ReglasHistorial.CampoPerfil, Antes = perfil }
                : new CambioCampo { Campo = ReglasHistorial.CampoPerfil, Despues = perfil };

            return new Captura(TipoRegistro.Usuario, AccionHistorial.Cambio, null,
                await nombres.UsuarioAsync(usuarioId) ?? "", new List<CambioCampo> { cambio }, usuarioId);
        }

        /// <summary>
        /// Pasa las capturas a registros pendientes (después de guardar, cuando ya se conocen los Id nuevos).
        /// </summary>
        public void Acumular(IEnumerable<Captura> capturas, string? usuarioId, string usuarioNombre)
        {
            var ahora = DateTime.UtcNow;

            foreach (var c in capturas)
            {
                Combinar(new RegistroHistorial
                {
                    FechaHora = ahora,
                    UsuarioId = usuarioId,
                    UsuarioNombre = usuarioNombre,
                    Tipo = c.Tipo,
                    Accion = c.Accion,
                    EntidadId = c.EntidadId(),
                    EntidadNombre = Recortar(c.EntidadNombre, 300),
                    Cambios = c.Cambios
                });
            }
        }

        /// <summary>
        /// Un cambio sobre algo que ya tiene un registro pendiente (alta o cambio) se suma a ese registro:
        /// de cada campo queda el primer "antes" y el último "después".
        /// </summary>
        private void Combinar(RegistroHistorial nuevo)
        {
            var previo = nuevo.Accion == AccionHistorial.Cambio
                ? _pendientes.LastOrDefault(p => p.Tipo == nuevo.Tipo && p.EntidadId == nuevo.EntidadId &&
                                                 p.Accion is AccionHistorial.Alta or AccionHistorial.Cambio)
                : null;

            if (previo == null)
            {
                _pendientes.Add(nuevo);
                return;
            }

            foreach (var c in nuevo.Cambios)
            {
                var existente = previo.Cambios.FirstOrDefault(x => x.Campo == c.Campo);
                if (existente == null)
                {
                    previo.Cambios.Add(c);
                    continue;
                }

                existente.Despues = c.Despues;
                var sinEfecto = previo.Accion == AccionHistorial.Alta
                    ? existente.Despues == null
                    : existente.Antes == existente.Despues && existente.Campo != ReglasHistorial.CampoContrasena;
                if (sinEfecto) previo.Cambios.Remove(existente);
            }

            if (!string.IsNullOrEmpty(nuevo.EntidadNombre)) previo.EntidadNombre = nuevo.EntidadNombre;
            if (previo.Accion == AccionHistorial.Cambio && previo.Cambios.Count == 0) _pendientes.Remove(previo);
        }

        private static string Recortar(string s, int max) => s.Length <= max ? s : s[..max];
    }

    /// <summary>Lo que se vio de un cambio antes de guardarlo.</summary>
    public sealed class Captura
    {
        private readonly EntityEntry? _entry;
        private readonly string? _entidadId;

        public Captura(TipoRegistro tipo, AccionHistorial accion, EntityEntry? entry, string entidadNombre,
                       List<CambioCampo> cambios, string? entidadId = null)
        {
            Tipo = tipo;
            Accion = accion;
            _entry = entry;
            EntidadNombre = entidadNombre;
            Cambios = cambios;
            _entidadId = entidadId;
        }

        public TipoRegistro Tipo { get; }
        public AccionHistorial Accion { get; }
        public string EntidadNombre { get; }
        public List<CambioCampo> Cambios { get; }

        /// <summary>El Id se lee después de guardar: en un alta, la base lo asigna al guardar.</summary>
        public string EntidadId()
        {
            if (_entidadId != null) return _entidadId;
            var clave = _entry!.Metadata.FindPrimaryKey()!.Properties.Select(p => _entry.Property(p.Name).CurrentValue);
            return string.Join("|", clave.Select(v => Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)));
        }
    }
}
