using Microsoft.AspNetCore.Identity;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;

namespace Valentina_Clear.Infrastructure.Historial
{
    /// <summary>
    /// F-03: qué se registra en el historial y cómo se llama cada cosa en el negocio.
    ///
    /// Todo tipo de dato que se guarda en la base tiene que tener una decisión acá:
    /// una regla (se registra), un caso especial o una exclusión con su motivo.
    /// Si falta, AppDbContext no deja guardar y HistorialTests falla: así nada nuevo
    /// (costo, stock…) queda afuera del historial por olvido.
    /// </summary>
    public static class ReglasHistorial
    {
        public const string CampoPerfil = "Perfil";
        public const string CampoContrasena = "Contraseña";
        public const string CampoTotal = "Total";
        public const string CampoCobroDistinto = "Cobró distinto";
        public const string CampoStockNegativo = "Quedó en negativo";
        public const string CampoMovimiento = "Movimiento";
        public const string CampoCantidad = "Cantidad";
        public const string CampoHabia = "Había";
        public const string CampoQuedo = "Quedó";
        public const string CampoMotivo = "Motivo";
        public const string MovimientoIngreso = "Ingreso de mercadería";
        public const string MovimientoConteo = "Conteo";
        public const string ContrasenaCambiada = "cambiada";

        public static readonly IReadOnlyDictionary<Type, Regla> Reglas = new Dictionary<Type, Regla>
        {
            [typeof(Venta)] = new()
            {
                Tipo = TipoRegistro.Venta,
                Nombre = v => Txt(v, nameof(Venta.Numero)),
                PropiedadEstado = nameof(Venta.EstadoVenta),
                AccionPorEstado = (_, despues) => despues switch
                {
                    EstadoVenta.Anulada => AccionHistorial.Anulacion,
                    EstadoVenta.Confirmada => AccionHistorial.Reconfirmacion,
                    _ => null
                },
                Campos =
                [
                    Pesos(CampoTotal, "el total", nameof(Venta.Total)),
                    new("Medio de pago", "el medio de pago", [nameof(Venta.MedioPagoId)], v => v.Nombres.MedioPagoAsync(v[nameof(Venta.MedioPagoId)] as int?)),
                    new("Tipo de venta", "el tipo de venta", [nameof(Venta.TipoVentaId)], v => v.Nombres.TipoVentaAsync(v[nameof(Venta.TipoVentaId)] as int?)),
                    new("Cliente", "el cliente", [nameof(Venta.ClienteId)], v => v.Nombres.ClienteAsync(v[nameof(Venta.ClienteId)] as int?)),
                    Texto("Nota", "la nota", nameof(Venta.Observacion)),
                    // Los ítems van dentro de la venta (no tienen propiedades propias acá: solo se muestran en el alta).
                    new("Productos", "los productos", [], ProductosDeVentaAsync),
                    // F-08: lo que se cobró distinto del precio del producto.
                    new(CampoCobroDistinto, "lo cobrado distinto", [], CobroDistintoAsync),
                    // F-06: lo que la venta dejó con stock negativo (se permite, pero queda registrado).
                    // También al volver a confirmarla, que descuenta otra vez.
                    new(CampoStockNegativo, "lo que quedó en negativo", [],
                        v => ValueTask.FromResult((v.Entidad as Venta)?.StockNegativo), AlCambiarEstado: true)
                ]
            },

            [typeof(Producto)] = new()
            {
                Tipo = TipoRegistro.Producto,
                Nombre = v => Txt(v, nameof(Producto.Nombre)),
                PropiedadEstado = nameof(Producto.Activo),
                AccionPorEstado = PorActivo,
                Campos =
                [
                    Texto("Nombre", "el nombre", nameof(Producto.Nombre)),
                    new("Categoría", "la categoría", [nameof(Producto.CategoriaId)], v => v.Nombres.CategoriaAsync(v[nameof(Producto.CategoriaId)] as int?)),
                    new("Marca", "la marca", [nameof(Producto.MarcaId)], v => v.Nombres.MarcaAsync(v[nameof(Producto.MarcaId)] as int?)),
                    new("Tamaño", "el tamaño", [nameof(Producto.TamanoCantidad), nameof(Producto.TamanoUnidad)],
                        v => ValueTask.FromResult(Tamano(v[nameof(Producto.TamanoCantidad)] as decimal?, v[nameof(Producto.TamanoUnidad)] as string))),
                    Texto("Código de barras", "el código de barras", nameof(Producto.CodigoBarra)),
                    Pesos("Precio", "el precio", nameof(Producto.PrecioVenta)),
                    Pesos("Costo", "el costo", nameof(Producto.Costo)),
                    new("Stock mínimo", "el stock mínimo", [nameof(Producto.StockMinimo)],
                        v => ValueTask.FromResult(v[nameof(Producto.StockMinimo)] is decimal m ? Formato.Cantidad(m) : null))
                ]
            },

            // F-06: los ingresos y los conteos tienen registro propio ("Ingresó 10 de …", "Ajustó el stock de … de 7 a 5").
            // Los de una venta (venta, anulación, nueva confirmación) no: los registra la venta, que ya lista
            // productos y cantidades, y suma "Quedó en negativo" si pasa. Así una venta deja un solo registro.
            [typeof(MovimientoStock)] = new()
            {
                Tipo = TipoRegistro.Stock,
                Registrar = e => MovimientoStock.Cuenta(((MovimientoStock)e).Tipo),
                Nombre = async v => await v.Nombres.ProductoAsync(v[nameof(MovimientoStock.ProductoId)] as int?) ?? "",
                Campos =
                [
                    new(CampoMovimiento, "el movimiento", [nameof(MovimientoStock.Tipo)],
                        v => ValueTask.FromResult<string?>(v[nameof(MovimientoStock.Tipo)] switch
                        {
                            TipoMovimientoStock.Ingreso => MovimientoIngreso,
                            TipoMovimientoStock.Ajuste => MovimientoConteo,
                            var t => t?.ToString()
                        })),
                    new(CampoCantidad, "la cantidad", [nameof(MovimientoStock.Cantidad)],
                        v => ValueTask.FromResult(v[nameof(MovimientoStock.Cantidad)] is decimal c ? Formato.Cantidad(c) : null)),
                    new(CampoHabia, "lo que había", [],
                        v => ValueTask.FromResult<string?>(v.Entidad is MovimientoStock m ? Formato.Stock(m.StockAntes) : null)),
                    new(CampoQuedo, "lo que quedó", [],
                        v => ValueTask.FromResult(v.Entidad is MovimientoStock { StockDespues: decimal d } ? Formato.Cantidad(d) : null)),
                    Texto(CampoMotivo, "el motivo", nameof(MovimientoStock.Motivo))
                ]
            },

            [typeof(Categoria)] = new()
            {
                Tipo = TipoRegistro.Categoria,
                Nombre = v => Txt(v, nameof(Categoria.Nombre)),
                PropiedadEstado = nameof(Categoria.Activa),
                AccionPorEstado = PorActivo,
                Campos =
                [
                    Texto("Nombre", "el nombre", nameof(Categoria.Nombre)),
                    Texto("Descripción", "la descripción", nameof(Categoria.Descripcion)),
                    Texto("Color", "el color", nameof(Categoria.ColorHex))
                ]
            },

            [typeof(Marca)] = new()
            {
                Tipo = TipoRegistro.Marca,
                Nombre = v => Txt(v, nameof(Marca.Nombre)),
                PropiedadEstado = nameof(Marca.Activo),
                AccionPorEstado = PorActivo,
                Campos =
                [
                    Texto("Nombre", "el nombre", nameof(Marca.Nombre)),
                    Texto("Color", "el color", nameof(Marca.ColorHex))
                ]
            },

            [typeof(Cliente)] = new()
            {
                Tipo = TipoRegistro.Cliente,
                Nombre = v => ValueTask.FromResult(NombreCliente(v[nameof(Cliente.Apellido)] as string, v[nameof(Cliente.Nombre)] as string)),
                PropiedadEstado = nameof(Cliente.Activo),
                AccionPorEstado = PorActivo,
                Campos =
                [
                    Texto("Número", "el número", nameof(Cliente.NumeroCliente)),
                    Texto("Nombre", "el nombre", nameof(Cliente.Nombre)),
                    Texto("Apellido", "el apellido", nameof(Cliente.Apellido)),
                    Texto("Celular", "el celular", nameof(Cliente.Celular)),
                    Texto("Email", "el email", nameof(Cliente.Email)),
                    Texto("Notas", "las notas", nameof(Cliente.Notas))
                ]
            },

            [typeof(ApplicationUser)] = new()
            {
                Tipo = TipoRegistro.Usuario,
                Nombre = v => Txt(v, nameof(ApplicationUser.UserName)),
                PropiedadEstado = nameof(ApplicationUser.Activo),
                AccionPorEstado = PorActivo,
                Campos =
                [
                    Texto("Usuario", "el nombre de usuario", nameof(ApplicationUser.UserName)),
                    Texto("Email", "el email", nameof(ApplicationUser.Email)),
                    new("Local", "el local", [nameof(ApplicationUser.LocalId)], v => v.Nombres.LocalAsync(v[nameof(ApplicationUser.LocalId)] as int?)),
                    // La contraseña nunca se muestra: solo queda que se cambió. El perfil se registra
                    // aparte (es otra tabla): ver Bitacora, IdentityUserRole.
                    new(CampoContrasena, "la contraseña", [nameof(ApplicationUser.PasswordHash)], _ => ValueTask.FromResult<string?>(null), Oculto: true)
                ]
            },

            [typeof(Local)] = new()
            {
                Tipo = TipoRegistro.Local,
                Nombre = v => Txt(v, nameof(Local.Nombre)),
                PropiedadEstado = nameof(Local.Activo),
                AccionPorEstado = PorActivo,
                Campos =
                [
                    Texto("Nombre", "el nombre", nameof(Local.Nombre)),
                    Texto("Dirección", "la dirección", nameof(Local.Direccion))
                ]
            },

            [typeof(TipoVenta)] = new()
            {
                Tipo = TipoRegistro.TipoVenta,
                Nombre = v => Txt(v, nameof(TipoVenta.Descripcion)),
                Campos = [Texto("Nombre", "el nombre", nameof(TipoVenta.Descripcion))]
            },

            [typeof(MedioPago)] = new()
            {
                Tipo = TipoRegistro.MedioPago,
                Nombre = v => Txt(v, nameof(MedioPago.Descripcion)),
                Campos = [Texto("Nombre", "el nombre", nameof(MedioPago.Descripcion))]
            }
        };

        /// <summary>Tipos que se registran, pero no con una regla propia.</summary>
        public static readonly IReadOnlyDictionary<Type, string> Especiales = new Dictionary<Type, string>
        {
            [typeof(VentaItem)] = "Se registra dentro de la venta (campo Productos).",
            [typeof(IdentityUserRole<string>)] = "Se registra como el perfil de la cuenta (campo Perfil)."
        };

        /// <summary>Tipos que no van al historial, con el motivo.</summary>
        public static readonly IReadOnlyDictionary<Type, string> Excluidos = new Dictionary<Type, string>
        {
            [typeof(RegistroHistorial)] = "Es el historial mismo.",
            [typeof(LocalVentaCounter)] = "Contador interno para numerar las ventas; la venta ya queda registrada.",
            [typeof(IdentityRole)] = "Los perfiles (Dueña y Local) son fijos: solo los toca el sistema al arrancar " +
                                     "(los crea y quita el viejo Moderador). Ninguna pantalla los cambia. " +
                                     "Pasar una cuenta de Moderador a Local sí queda registrado (campo Perfil).",
            [typeof(IdentityRoleClaim<string>)] = "La app no los usa.",
            [typeof(IdentityUserClaim<string>)] = "La app no los usa.",
            [typeof(IdentityUserLogin<string>)] = "La app no los usa (no hay ingreso con cuentas externas).",
            [typeof(IdentityUserToken<string>)] = "La app no los usa."
        };

        /// <summary>"Precio" → "el precio", para armar las frases.</summary>
        public static string ConArticulo(string campo)
            => Articulos.TryGetValue(campo, out var a) ? a : campo.ToLowerInvariant();

        private static readonly Dictionary<string, string> Articulos = Reglas.Values
            .SelectMany(r => r.Campos)
            .Select(c => (c.Nombre, c.ConArticulo))
            .Append((Nombre: CampoPerfil, ConArticulo: "el perfil"))
            .DistinctBy(x => x.Nombre)
            .ToDictionary(x => x.Nombre, x => x.ConArticulo);

        // ---------- ayudas ----------

        private static Campo Texto(string nombre, string conArticulo, string propiedad)
            => new(nombre, conArticulo, [propiedad], v => ValueTask.FromResult(Limpio(v[propiedad] as string)));

        private static Campo Pesos(string nombre, string conArticulo, string propiedad)
            => new(nombre, conArticulo, [propiedad], v => ValueTask.FromResult(v[propiedad] is decimal d ? Formato.Pesos(d) : null));

        private static ValueTask<string> Txt(Valores v, string propiedad)
            => ValueTask.FromResult(Limpio(v[propiedad] as string) ?? "");

        private static string? Limpio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private static AccionHistorial? PorActivo(object? antes, object? despues) => despues switch
        {
            true => AccionHistorial.Activacion,
            false => AccionHistorial.Desactivacion,
            _ => null
        };

        private static string? Tamano(decimal? cantidad, string? unidad)
            => cantidad.HasValue ? $"{Formato.Cantidad(cantidad.Value)} {unidad}".Trim() : null;

        public static string NombreCliente(string? apellido, string? nombre)
            => string.Join(", ", new[] { apellido, nombre }.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()));

        /// <summary>"Lavandina Ayudín 1 L a $1.000,00 (vale $1.200,00)", por cada producto cobrado distinto.</summary>
        private static async ValueTask<string?> CobroDistintoAsync(Valores v)
        {
            if (v.Entidad is not Venta venta) return null;

            var lineas = new List<string>();
            foreach (var item in venta.Items.Where(i => i.PrecioCambiado))
            {
                var nombre = await v.Nombres.ProductoAsync(item.ProductoId) ?? $"producto {item.ProductoId}";
                var vale = item.PrecioProducto.HasValue ? $"vale {Formato.Pesos(item.PrecioProducto.Value)}" : "no tenía precio";
                lineas.Add($"{nombre} a {Formato.Pesos(item.PrecioUnitario)} ({vale})");
            }
            return lineas.Count == 0 ? null : string.Join("; ", lineas);
        }

        private static async ValueTask<string?> ProductosDeVentaAsync(Valores v)
        {
            if (v.Entidad is not Venta venta || venta.Items.Count == 0) return null;

            var lineas = new List<string>();
            foreach (var item in venta.Items)
            {
                var nombre = await v.Nombres.ProductoAsync(item.ProductoId) ?? $"producto {item.ProductoId}";
                lineas.Add($"{Formato.Cantidad(item.Cantidad)} × {nombre} a {Formato.Pesos(item.PrecioUnitario)}");
            }
            return string.Join("; ", lineas);
        }
    }

    /// <summary>Cómo se registra un tipo de dato.</summary>
    public sealed class Regla
    {
        public required TipoRegistro Tipo { get; init; }

        /// <summary>El nombre que se copia al registro ("Lavandina Ayudín 1 L").</summary>
        public required Func<Valores, ValueTask<string>> Nombre { get; init; }

        public Campo[] Campos { get; init; } = [];

        /// <summary>
        /// Si devuelve false, ese dato no tiene registro propio porque lo registra otro
        /// (los movimientos de stock de una venta van en el registro de la venta). Null = siempre se registra.
        /// </summary>
        public Func<object, bool>? Registrar { get; init; }

        /// <summary>Propiedad cuyo cambio es una acción propia (Activo → Activó/Desactivó; EstadoVenta → Anuló/Volvió a confirmar).</summary>
        public string? PropiedadEstado { get; init; }
        public Func<object?, object?, AccionHistorial?>? AccionPorEstado { get; init; }
    }

    /// <summary>
    /// Un campo del historial: su nombre en el negocio, de qué propiedades sale y cómo se muestra.
    /// Oculto: se registra que cambió, pero no los valores (la contraseña).
    /// AlCambiarEstado: un dato calculado que también se anota al anular o volver a confirmar, si tiene valor
    /// (lo que quedó en negativo al volver a confirmar una venta).
    /// </summary>
    public sealed record Campo(
        string Nombre,
        string ConArticulo,
        string[] Propiedades,
        Func<Valores, ValueTask<string?>> Mostrar,
        bool Oculto = false,
        bool AlCambiarEstado = false);

    /// <summary>Los valores de una entidad en un momento (antes o después) para mostrar sus campos.</summary>
    public sealed class Valores
    {
        private readonly Func<string, object?> _leer;

        public Valores(Func<string, object?> leer, object entidad, NombresHistorial nombres)
        {
            _leer = leer;
            Entidad = entidad;
            Nombres = nombres;
        }

        public object? this[string propiedad] => _leer(propiedad);
        public object Entidad { get; }
        public NombresHistorial Nombres { get; }
    }
}
