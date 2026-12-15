# Valentina Clear

Sistema de gestión para un **comercio minorista de artículos de limpieza**: un solo local, la dueña y una empleada.

## Cómo trabajar en este proyecto

- **Al arrancar cada sesión, leer [docs/estado.md](docs/estado.md)** (fase actual, avance y decisiones). Actualizarlo al cerrar cada fase.
- Hablar en español rioplatense.
- Se trabaja por fases (ver `docs/especificacion.md`, sección 8). No arrancar una fase ni escribir código de una fase futura sin que el usuario lo pida.
- Mantener este archivo actualizado a medida que se decidan cosas (decisiones, respuestas, pendientes).
- La dueña no se lleva bien con los sistemas y usa sobre todo el celular: cada decisión de diseño se evalúa pensando en ella (ver "Criterios de diseño").

## Checklist de cierre de fase

Una fase no está cerrada hasta completar todos los pasos, en este orden:

1. [ ] `docker compose up` con todos los servicios sanos: `docker compose ps` muestra `db` y `app` como **(healthy)**. La app expone `/salud` (responde 200 si llega a la base).
2. [ ] Prueba manual del entregable visible de la fase (ver la tabla de la sección 8 de `docs/especificacion.md`).
3. [ ] Correr el revisor (subagente `revisor-spec`, en `.claude/agents/revisor-spec.md`) y resolver los hallazgos.
4. [ ] Volver a correr el revisor: tiene que dar **LISTA PARA CERRAR**.
5. [ ] Actualizar `docs/estado.md`: avance, fase actual, decisiones con su motivo y nota de sesión.
6. [ ] Respaldo: commit en una rama por fase (`fase-N`) y push a GitHub. Desde Windows el push falla (la cuenta de GitHub de Windows no tiene permiso): se hace desde WSL con la cuenta LucasEckart.

## Stack

- ASP.NET Core MVC sobre .NET 10, con vistas Razor renderizadas en el servidor.
- EF Core 10 + Npgsql → PostgreSQL 17.
- ASP.NET Identity con dos roles: `Admin` (la dueña) y `Usuario` (la cuenta del local). Constantes en `Infrastructure/Identity/Roles.cs`.
- Toda escritura pasa por un servicio (`Application/Servicios`); los controllers no usan `AppDbContext`. Los errores de negocio se lanzan como `ReglaNegocioException` y los convierte en mensaje `ManejoErroresFilter`.
- **Historial (F-03):** `AppDbContext.SaveChangesAsync` registra solo cada cambio (`Infrastructure/Historial`), dentro de la misma transacción. Por eso:
  - Se escribe siempre con `SaveChangesAsync` y las transacciones se confirman con `CommitAsync`. Nada de `ExecuteUpdate`, `ExecuteDelete` ni SQL directo (`HistorialTests` lo controla).
  - **Todo dato o campo nuevo** (costo, stock…) necesita su decisión en `ReglasHistorial`: regla con su nombre del negocio, caso especial o exclusión con motivo. Sin eso, la app no deja guardar.
  - El historial no se modifica ni se borra (lo impiden la app y un trigger de la base).
- Tests de integración en `Valentina-Clear.Tests` (xUnit + WebApplicationFactory) contra el Postgres del compose, en una base temporal: `dotnet test Valentina-Clear.Tests`.
- Docker Compose (corre dentro de WSL): servicios `db` (publicado en `127.0.0.1:5433`, porque en Windows el 5432 lo ocupa otro Postgres) y `app` (puerto 8080). Las claves de Data Protection van en el volumen `dpkeys`; las migraciones se aplican al arrancar (`MigrateAsync`). Los dos servicios tienen healthcheck (`app` usa `/salud`).
- Fechas: se guardan en UTC (timestamptz) y se muestran en hora de Argentina con `Infrastructure/Fechas.cs`.

### Pendientes antes de producción (VPS)

- `UseForwardedHeaders` con `KnownNetworks`/`KnownProxies` vaciados (la app corre detrás de un proxy HTTPS).
- En `docker-compose.yml`: atar la app a `127.0.0.1:8080` (Docker se saltea UFW). La base ya está atada a `127.0.0.1`.
- Contraseña del admin fija en `IdentitySeeder.cs` (`Admin123!`): pasarla a variable de entorno.
- Build pesado en un VPS chico: agregar swap o compilar la imagen afuera.

## Qué hace la app hoy

- Login con dos perfiles; todos los usuarios, la dueña incluida, trabajan en el local único. La dueña administra usuarios (alta, edición, activar/desactivar; nunca se borran ni puede quedar sin dueña activa).
- Locales: la pantalla existe pero está oculta (sin entrada en el menú) mientras haya un solo local.
- Catálogo (F-10): un solo nivel de **producto**, que es lo que se vende ("Suavizante Vivere 900 ml"; entidad `Producto`). Categoría obligatoria; marca y tamaño opcionales; código de barras opcional y único; precio de venta y **costo** (F-04; vacío = "sin costo", distinto de $0). Se carga en un solo formulario: la categoría y la marca se eligen de una lista o se escriben nuevas y se crean al guardar. Un nombre repetido se avisa, no se bloquea. En pantalla nunca se dice "producto base", "presentación" ni "SKU".
- Clientes: número, nombre, apellido, celular, email y notas.
- Ventas: número correlativo por local (atómico con `ON CONFLICT ... RETURNING`), cliente opcional, tipo (En local / Envío), un medio de pago (Efectivo, Transferencia, Débito, Crédito, QR), anulación (sin borrar), listado con filtros y KPIs. El precio se congela en cada `VentaItem`. Cada venta registra qué usuario la hizo (F-02).
- Celular (F-09): todas las pantallas funcionan a 360 px sin zoom ni desplazamiento de costado. Los estilos del celular están en `wwwroot/css/celular.css`. **Toda pantalla nueva sigue su convención:** las tablas llevan `class="tabla-tarjetas"` y cada celda `data-label` (o `celda-titulo` / `celda-acciones`); las ventanas, `modal-fullscreen-sm-down`. `CelularTests` lo controla.
- Sin recargar la pantalla (15/12/2026, pedido del usuario): cambiar de página, de pestaña, filtrar o guardar actualiza solo la tabla, los números y los mensajes. Clientes, Usuarios, Locales y Ventas lo hacen con su propio script; el resto, con `wwwroot/js/parcial.js`, que pide la pantalla por detrás y reemplaza las zonas marcadas con `data-parcial` (con `id`). **Toda pantalla nueva** marca así sus zonas; sus scripts escuchan desde `document` si su contenido se reemplaza, y los formularios vuelven con `returnUrl` (lo manda `parcial.js`) a la misma página y filtros. Un error al guardar desde una ventana la deja abierta, con el error y lo escrito. Las tablas paginan con la misma pieza, `Views/Shared/_Paginador` (`PaginadorVM`) (Usuarios y Ganancia, que son cortas, muestran todo sin páginas): primera, anterior, números, siguiente y última, con enlaces o con botones `data-page` para las pantallas con script propio; **toda tabla nueva la usa**.
- Formato argentino (es-AR fijo): los montos se muestran con `Infrastructure/Formato.cs` ("$1.499,50"). Los formularios se leen con punto decimal (`FormularioConPuntoDecimal`), porque los campos numéricos del navegador lo mandan así.
- Historial (F-03, solo la dueña): todo cambio queda con fecha, cuenta, antes y después; las frases van en lenguaje del negocio ("Cambió el precio de … de $1.200,00 a $1.350,00"). Filtros por fecha, cuenta, "Sobre qué" y "Acción". Entrar y salir no se registra; lo que hace el sistema al arrancar figura como "Sistema".
- Costos y precios (F-04, F-08): la lista de productos muestra costo, precio y diferencia, con aviso y filtro "sin costo"; el botón **Precio** cambia precio y costo sin abrir el formulario. Al vender, cada `VentaItem` congela lo cobrado (`PrecioUnitario`), lo que valía el producto (`PrecioProducto`) y su costo (`CostoUnitario`); si se cobra distinto, el historial lo registra ("Cobró distinto").
- Ganancia (F-05): se calcula al consultar, nunca se guarda, en un solo lugar (`Application/Servicios/Ganancia/Ganancias.cs`): (precio cobrado − costo congelado) × cantidad. Lo vendido sin costo no suma y se avisa; las anuladas no suman. Se ve en el detalle de la venta, en los números de Ventas (siguen al período filtrado; sin fechas, "Hoy") y en la pantalla **Ganancia** (por producto, para las dos cuentas).
- Stock (F-06, F-07, fase 4): el stock es la suma de `MovimientoStock` (ingreso, conteo con motivo, venta, anulación, nueva confirmación); nunca se edita y los movimientos no se cambian ni se borran (app y trigger). Venta, anulación y nueva confirmación lo mueven en la misma transacción (`StockService.MoverPorVentaAsync`). Sin ingresos ni conteos, el producto está **"Sin contar"** (no 0). El stock negativo se permite y se avisa (D-62, **provisorio** hasta que conteste la dueña). Stock mínimo opcional y pantalla **Para reponer**, con su número en el menú y aviso en Ventas. Todavía no distingue sueltos de envasados (fase 5).
- **No tiene:** caja ni compras.

## Contexto de uso

- Un solo local, con una **PC** en el mostrador, donde se vende.
- Atiende **una empleada**, que se hace cargo del local.
- La **dueña** usa mucho más el **celular** que la PC.
- **Catálogo del negocio** (imágenes en [docs/catalogo/](docs/catalogo/), revisado el 14/12/2026): es viejo, con precios desactualizados, pero los productos son los vigentes. Menciona dos sucursales, pero **hoy hay un solo local** (confirmado por el usuario). Tiene unos 300 a 350 productos en dos grupos:
  - **Líquidos sueltos:** líneas genéricas por calidad (ECO, PREMIUM, ULTRA), en tamaños fijos (1/4, 1/2, 1 y 5 L), con precio propio por tamaño y no proporcional. "Ariel", "Skip" o "Cif" son tipos o aromas que no cambian el precio, no marcas. El cliente trae su envase o compra un bidón aparte.
  - **Artículos:** lista plana de nombre y precio. La marca aparece solo a veces, y el tamaño va dentro del nombre.
  - Los rubros del catálogo (Lavado de ropa, Cocina y vajilla, Papeles, Bolsas, Bazar, etc.) sirven como categorías.

## Criterios de diseño

- **Lenguaje del negocio**, nada técnico: "Vender", "Mis ventas", "Productos", "Cerrar el día". Nada de "SKU", "ABM" ni estados técnicos.
- **Las pantallas de la dueña se diseñan primero para celular.** La pantalla de venta se diseña para la PC del mostrador. Todo tiene que funcionar en los dos.
- **Vender en pocos pasos:** buscar → confirmar → cobrar.
- Botones y letra grandes; una sola acción principal por pantalla.
- **Errores perdonables:** en lugar de pedir confirmación, mostrar "Hecho — Deshacer". Nunca se borra nada de verdad.
- Ninguna configuración técnica a cargo de ella.

## Decisiones tomadas

- **Un medio de pago por venta.** En este negocio no se paga con medios combinados. Si algún día hiciera falta, la migración es sencilla.
- **Dos perfiles:** Admin (dueña) y Usuario (empleada). Se elimina el rol Moderador. La única diferencia es que el Admin administra usuarios y ve el historial.
- **La empleada usa la cuenta compartida del local**, no una cuenta personal.
- **Un solo local:** la entidad `Local` se mantiene (posibles sucursales en el futuro) y la pantalla de Locales se oculta.
- **Clientes:** se mantienen como datos. Las promociones por WhatsApp quedan fuera de alcance por ahora.
- **Envíos:** quedan como están hasta saber cómo los hacen.
- **Precio en la venta:** se puede cambiar, y la diferencia queda en el historial.
- **Costo:** se carga a mano.
- **Deploy al VPS:** es lo último; está fuera de alcance por ahora.
- **Antes de las features se aplica toda la reorganización del código** (fase 0 de la especificación).
- **Catálogo simple:** no hay producto base; cada producto es lo que se vende ("Lavandina Ayudín 1 L"), con categoría obligatoria y marca y tamaño opcionales. Se carga en un solo formulario. Va en la fase 0 (F-10).

La especificación completa, con las features F-01 a F-10, lo que queda fuera de alcance y las fases, está en @docs/especificacion.md.

## Respuestas de la dueña (audio del 13/12/2026)

| Tema | Respuesta | Qué implica |
|---|---|---|
| Lo que más quiere resolver | "La contabilidad": control de stock y saber cuánto le salen las cosas y cuánto le dejan | Cada producto tiene **costo** además de precio, y la app muestra la **ganancia**. Stock y ganancia son el centro de la app. |
| Permisos de la empleada | Puede hacer casi todo | Pocas restricciones, pero un **historial de todo lo que se hace, que no se pueda borrar, con quién lo hizo**. Cada venta registra su usuario. |
| Sueltos | Sí, vende por litro o mililitro. Por peso, cree que no | Cantidades con decimales (ya se admiten); stock en litros para esos productos. |
| Precios | No hay ningún orden; los ponen sobre la marcha | Sin aumento masivo en la primera versión. Cambiar un precio tiene que ser fácil y quedar registrado. |
| Reposición | Sí, quiere avisos | Stock mínimo por producto y lista de lo que hay que reponer. |
| Celular | La usa mucho más que la PC | Sus pantallas se diseñan primero para celular, y desde ahí puede hacer cosas, no solo mirar. |
| Código de barras | No tienen códigos ni lector; probablemente lo quiera en el futuro | Código opcional (ya existe). La venta funciona buscando por nombre y queda lista para usar lector. |

## Preguntas pendientes para la dueña

1. ¿Necesita hacer **factura electrónica de AFIP/ARCA**? (Se cree que sí; es lo que más cambia el tamaño del proyecto.)
2. ¿**Fía** a clientes? (Se cree que no.)
3. ¿Cuenta la plata al cerrar? ¿Quién la cuenta? (Define si hace falta un **cierre de caja**.)
4. ¿Cómo compra la mercadería? ¿A qué proveedores, cada cuánto? ¿Le dan factura o remito?
5. Sueltos: ¿compra en bidones (de 5 o 20 L) y vende por litro? (Define si el stock se cuenta en bidones o en litros.)
6. ¿Envasa ella? Por ejemplo, ¿pasa producto suelto a botellas de 1 L y las vende como envasado? (Si lo hace, el stock tiene que descontar los litros al armar las botellas.)
7. Cuando dice "contabilidad": ¿solo ventas, costos y ganancia, o también gastos del local (alquiler, luz, sueldos)?
8. Sueltos: ¿solo en los tamaños del catálogo o también por cantidad libre?
9. ¿El stock de líquidos se cuenta por aroma o tipo, o por línea?
10. ¿Venden también a revendedores, con otra lista de precios?

## Próximos pasos

El alcance, las reglas y el plan por fases ya están en `docs/especificacion.md`; el avance, en `docs/estado.md`.

1. **Fases 0 a 4 cerradas** (fase 4: 15/12/2026). Próxima: **fase 5 — Stock de sueltos** (F-06 sueltos), cuando el usuario lo pida.
2. Cerrar las preguntas pendientes de la dueña. La fase 5 no puede arrancar sin las respuestas sobre sueltos (pendientes 5, 6, 11 y 12 de la especificación). Confirmar con ella el stock negativo (pendiente 8, hoy provisorio: D-62).
3. Al final, los ajustes para producción (ver "Pendientes antes de producción") y el deploy al VPS.
