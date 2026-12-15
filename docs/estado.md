# Estado del proyecto

> **Leer este archivo al arrancar cada sesión, antes de hacer cualquier otra cosa.**
> **Actualizarlo al cerrar cada fase:** la tabla de avance, la fase actual, las decisiones nuevas con su motivo y una nota de sesión.
> La especificación está en [especificacion.md](especificacion.md). Este archivo registra *dónde estamos* y *por qué se decidió lo que se decidió*.

---

## Fase actual

**Fase 4 cerrada** (15/12/2026). Próxima: **fase 5 — Stock de sueltos** (F-06 sueltos). No se arranca hasta que el usuario lo pida, y necesita antes las respuestas de la dueña sobre sueltos (pendientes 5, 6, 11 y 12).

El pendiente 8 (stock negativo) tiene una respuesta **provisoria** del usuario (D-62): se permite, se avisa y queda en el historial. Falta confirmarla con la dueña. El 10 (categoría o marca desactivadas al vender) quedó como estaba: al vender solo cuenta si el producto está activo.

---

## Avance por fase

| Fase | Features | Estado | Entregable mostrado | Cerrada |
|---|---|---|---|---|
| 0 — Puesta al día | F-01, F-02, F-10 (+ reorganización y tests) | Cerrada | Sí: recorrido manual completo (`docs/fase-0-recorrido.md`, A a E) | 14/12/2026 |
| 1 — Celular | F-09 (+ cultura es-AR, pendiente 16) | Cerrada | Sí: recorrido manual a 360 px (`docs/fase-1-recorrido.md`, A a F) | 14/12/2026 |
| 2 — Historial | F-03 | Cerrada | Sí: recorrido manual (`docs/fase-2-recorrido.md`, A a C) | 14/12/2026 |
| 3 — Costos, precios y ganancia | F-04, F-08, F-05 (+ pendientes 14 y 15) | Cerrada | Sí: recorrido manual (`docs/fase-3-recorrido.md`, A a F) | 14/12/2026 |
| 4 — Stock de envasados y reposición | F-06 (envasados), F-07 (+ pantallas sin recargar) | Cerrada | Sí: recorrido manual (`docs/fase-4-recorrido.md`, A a F) | 15/12/2026 |
| 5 — Stock de sueltos | F-06 (sueltos) | Pendiente (para arrancar necesita los pendientes 5 y 6 de la dueña) | — | — |

Estados posibles: Pendiente · En curso · Entregable listo para mostrar · Cerrada.

Una fase solo pasa a **Cerrada** cuando su entregable visible se mostró en pantalla y se completó la checklist de cierre de `CLAUDE.md`.

---

## Definiciones de done por agente

_Vacío por ahora._

| Agente | Definición de done |
|---|---|
| | |

---

## Decisiones tomadas

| # | Decisión | Motivo | Fecha |
|---|---|---|---|
| D-01 | Se sigue con el stack actual (ASP.NET Core + PostgreSQL) y se trabaja en este repo. Se descartó reescribir en Node. | Decisión del usuario. El motivo original de reescribir era ahorrar espacio en el VPS. | 14/12/2026 |
| D-02 | Un solo medio de pago por venta. | Es un comercio minorista; según el usuario, nadie paga una lavandina con medios combinados. Si algún día hiciera falta, la migración es sencilla. | 13/12/2026 |
| D-03 | La entidad `Local` se mantiene, pero su pantalla se oculta. | Hoy hay un solo local; en el futuro podría haber sucursales y se reutilizaría el código. | 14/12/2026 |
| D-04 | Dos perfiles: Admin (dueña) y Usuario (empleada). Se elimina el rol Moderador. | Son las únicas dos personas que usan el sistema. | 14/12/2026 |
| D-05 | La única diferencia entre Admin y Usuario es que el Admin administra usuarios y ve el historial. | Según la dueña, la empleada se hace cargo del local y puede hacer casi todo. El control se hace con el historial y no con restricciones. | 14/12/2026 |
| D-06 | La empleada usa la cuenta compartida del local, no una cuenta personal. | Decisión del usuario. Consecuencia: el historial distingue entre "cuenta del local" y "dueña", no entre personas. | 14/12/2026 |
| D-07 | Historial de todo lo que se hace; nadie lo puede borrar ni modificar. | Pedido explícito de la dueña: un registro de todos los movimientos, con quién los hizo, que no se pueda borrar. | 13/12/2026 |
| D-08 | El precio se puede cambiar dentro de una venta, y la diferencia queda en el historial. | La empleada puede cambiar precios y hacer descuentos; el control se hace con el registro. | 14/12/2026 |
| D-09 | El costo de cada producto se carga a mano. | No hay módulo de compras, y todavía no se sabe cómo compra la dueña. | 14/12/2026 |
| D-10 | Stock y ganancia son el centro de la app. | La dueña pidió "la contabilidad": saber cuánto le salen las cosas, cuánto le dejan y qué reponer. | 13/12/2026 |
| D-11 | El stock se calcula como suma de movimientos; nunca es un número que se edita. | Así cada diferencia se puede rastrear, que es lo que pide la dueña. | 14/12/2026 |
| D-12 | Las pantallas de la dueña se diseñan primero para celular; toda la app funciona en el celular. | La dueña usa mucho más el celular que la PC y hace todo desde ahí. | 13/12/2026 |
| D-13 | Web adaptada al celular, no una app nativa ni una PWA. | Una app nativa requiere una API nueva, dos códigos que mantener y publicar en tiendas. La web adaptada cubre la necesidad. | 14/12/2026 |
| D-14 | Se mantienen los diseños actuales. | Según el usuario, los diseños están bien. | 14/12/2026 |
| D-15 | Antes de cualquier feature se aplica toda la reorganización del código (fase 0). | Decisión del usuario: hay controllers gigantes y cosas para optimizar. Además, el historial exige que todas las escrituras pasen por un servicio. | 14/12/2026 |
| D-16 | Una sola forma de manejar errores: una excepción de regla de negocio. Se elimina `ServiceResult`. | `ServiceResult` no se usa en ningún lado; los servicios ya trabajan con excepciones. | 14/12/2026 |
| D-17 | Los clientes se mantienen como datos. Las promociones por WhatsApp quedan fuera de alcance. | Decisión del usuario: los clientes sirven para tener los datos y, más adelante, para enviar promociones. | 14/12/2026 |
| D-18 | Los envíos quedan como están (un tipo de venta). | Todavía no se sabe cómo hacen los envíos. | 14/12/2026 |
| D-19 | El código de barras es opcional. | No tienen códigos ni lector; probablemente lo quieran en el futuro. | 13/12/2026 |
| D-20 | El deploy al VPS va al final y queda fuera de alcance por ahora. Las fases se muestran en la PC del usuario. | Decisión del usuario. | 14/12/2026 |
| D-21 | Las migraciones pueden cambiar el modelo sin preocuparse por datos existentes. | La app no está en producción ni tiene datos reales. | 14/12/2026 |
| D-22 | Todo lo que sea "sería lindo tener" va a fuera de alcance. Nada de datos del negocio inventados: lo que no se sabe queda [A CONFIRMAR]. | Regla de trabajo del usuario. | 14/12/2026 |
| D-23 | Una fase termina cuando hay algo que se puede mostrar en pantalla, no cuando el código está escrito. Una fase sin entregable visible se parte o se fusiona. | Criterio duro del usuario. | 14/12/2026 |
| D-24 | La reorganización del código va fusionada con F-01 y F-02 en la fase 0. | Sola no tendría entregable visible nuevo ("anda igual que antes"). | 14/12/2026 |
| D-25 | La fase de stock se dividió en dos: 4 (envasados y reposición) y 5 (sueltos). | Lo de sueltos depende de respuestas de la dueña (bidones, litros, envasado). Separado, no bloquea el stock de envasados. | 14/12/2026 |
| D-26 | Cada fase se cierra con la checklist de `CLAUDE.md`: compose sano, prueba manual, revisor, segunda pasada del revisor, actualizar este archivo y respaldo. | Definición del usuario. | 14/12/2026 |
| D-27 | Catálogo simple (F-10): se elimina el producto base y cada producto es lo que se vende ("Lavandina Ayudín 1 L"). Categoría obligatoria; marca y tamaño opcionales; un solo formulario de carga, con alta de categoría o marca sin salir de él. Un nombre repetido genera un aviso, no un bloqueo; el código de barras no se puede repetir. Va en la fase 0. | El modelo de cuatro entidades es de catálogos grandes. Acá obligaba a hasta 4 pasos en 4 pantallas para cargar un producto, "producto" no significaba lo mismo para la dueña que para el sistema, y los sueltos exigían inventar una marca. Se hace ahora porque no hay datos reales (D-21) y las fases 3 a 5 cuelgan costo, stock e historial de esta entidad. | 14/12/2026 |
| D-28 | Nunca se borra nada: se quitaron todos los borrados (categorías, marcas, productos, clientes, locales). Solo se activa y desactiva; las ventas se anulan. Un test lo controla (`NuncaBorrarTests`). | Regla de `CLAUDE.md` ("Nunca se borra nada de verdad") y decisión del usuario ante el hallazgo G-1 del revisor. Además el historial (fase 2) necesita que lo referenciado siga existiendo. | 14/12/2026 |
| D-29 | La base del compose se publica en `127.0.0.1:5433`. | En Windows, el 5432 lo ocupa otro Postgres (instalado con scoop) que se cuelga; los tests no podían conectarse. | 14/12/2026 |
| D-30 | La app expone `/salud` (responde 200 si llega a la base) y el compose le hace healthcheck. El paso 1 de la checklist pasa a "todos los servicios sanos" (hoy son dos: `db` y `app`). | Decisión del usuario: la checklist hablaba de cuatro servicios, pero el compose tiene dos. | 14/12/2026 |
| D-31 | Los usuarios tienen pantalla propia, solo para el Admin. La pantalla de Locales ya no crea ni edita cuentas. | F-01. Antes la cuenta se creaba junto con el local. | 14/12/2026 |
| D-32 | Todos los usuarios, incluida la dueña, trabajan en el local principal (el primer local activo). | F-01: el Admin puede vender. Antes no tenía local y la venta fallaba. | 14/12/2026 |
| D-33 | "Siempre una dueña activa" se controla con un bloqueo de Postgres (`pg_advisory_xact_lock`) dentro de la transacción. | Hallazgo menor del revisor: dos desactivaciones simultáneas podían dejar el sistema sin dueña. | 14/12/2026 |
| D-34 | La migración de F-10 convierte los datos: cada presentación pasa a ser un producto con el mismo Id y el nombre "producto base + marca + tamaño". | Así las ventas existentes siguen apuntando a su producto. D-21 permitía perderlos, pero conservarlos era barato. | 14/12/2026 |
| D-35 | En el formulario de producto, la categoría y la marca se eligen de una lista o se escriben. Si el nombre ya existe (aunque esté desactivada), se usa esa; si no, se crea al guardar. El formulario avisa cuál de los dos casos es. | F-10: crear categoría o marca sin salir del formulario, sin generar duplicados. | 14/12/2026 |
| D-36 | Nombre de producto repetido: aviso en vivo y también al tocar Guardar; el botón pasa a "Guardar igual". | D-27: un nombre repetido se avisa, no se bloquea. | 14/12/2026 |
| D-37 | Una venta con un producto inactivo (o inexistente) se rechaza en el servidor, no solo en el buscador. | F-10: un producto inactivo no aparece al vender. Sin el control, la venta podía fallar con un error técnico. | 14/12/2026 |
| D-38 | En el celular, las tablas se ven como tarjetas con CSS sobre la misma tabla (`tabla-tarjetas`, `data-label`, `celda-titulo`, `celda-acciones`), no con un HTML aparte. Toda pantalla nueva sigue esa convención y `CelularTests` la controla. | Decisión del usuario: un solo lugar que mantener; una columna nueva aparece en los dos formatos. | 14/12/2026 |
| D-39 | Cultura `es-AR` fija para toda la app (pendiente 16), sin importar el navegador ni el servidor. Los montos se muestran con `Formato.Pesos`. Los formularios se leen con punto decimal (`FormularioConPuntoDecimal`). | Decisión del usuario: sumarlo a la fase 1. Los campos numéricos del navegador mandan "1499.5"; con es-AR el punto se leería como de miles (14995). | 14/12/2026 |
| D-40 | La fase 1 se prueba en el modo celular del navegador (360 px), no en un celular real. Además se mide con Chrome sin ventana que ninguna pantalla se desplace de costado. | Decisión del usuario: probar en un celular real requiere abrir la app a la red de la casa (WSL y firewall). | 14/12/2026 |
| D-41 | Los estilos del celular van en `wwwroot/css/celular.css`, aparte de `site.css`. | `site.css` está en una codificación vieja (Windows-1252); así no se toca y lo del celular queda junto. | 14/12/2026 |
| D-42 | En la nueva venta, en el celular, primero van el buscador y los productos; tipo, medio de pago y cliente van debajo. El total y "Confirmar venta" quedan fijos abajo. En la PC no cambia. | "Vender en pocos pasos: buscar → confirmar → cobrar". Arriba, esos tres campos ocupaban media pantalla antes del buscador. | 14/12/2026 |
| D-43 | El precio que se cambia dentro de una venta acepta "1.499,50" y también "1499.50" (un solo punto con 1 o 2 cifras es decimal; si no, los puntos son de miles). | Riesgo que marcó el revisor: algunos teclados del celular escriben el punto decimal, y antes "1499.50" se leía como 149950. | 14/12/2026 |
| D-44 | El historial se captura solo, en `AppDbContext.SaveChangesAsync`: compara cómo estaba cada cosa y cómo queda. Los servicios no anotan nada a mano. | Límite duro de F-03: nunca un cambio sin registro. Si cada servicio anotara a mano, alcanzaría con olvidarse en un método. | 14/12/2026 |
| D-45 | Los registros se escriben dentro de la transacción, justo antes de confirmarla (`HistorialInterceptor`); si no hay transacción, se abre una. Dentro de una transacción, los cambios a la misma cosa quedan en un solo registro. | El cambio y su registro se guardan juntos o no se guarda ninguno. Crear una cuenta y darle el perfil es una sola acción para la dueña. | 14/12/2026 |
| D-46 | El historial no se modifica ni se borra: lo impide la app y, en la base, un trigger rechaza `UPDATE`, `DELETE` y `TRUNCATE`. | Límite duro de F-03 y pedido de la dueña (D-07). El trigger lo protege aunque un error de código lo intentara. | 14/12/2026 |
| D-47 | Todo tipo de dato tiene una decisión de historial en `ReglasHistorial` (regla, caso especial o exclusión con motivo); sin decisión, no se puede guardar. Nada escribe con `ExecuteUpdate`, `ExecuteDelete` ni SQL directo, salvo el contador de ventas y tres bloqueos que no escriben datos (`pg_advisory_xact_lock`): el de dueñas, el de stock por producto y el de cada venta al anularla o volver a confirmarla (fase 4). Dos tests lo controlan. | Que costo y stock (fases 3 a 5) no queden afuera del historial por olvido. Hallazgo G-1 del revisor: el seeder actualizaba cuentas sin registro. | 14/12/2026 |
| D-48 | Entrar y salir del sistema no se registra. | Decisión del usuario: no cambia datos y llenaría el historial. | 14/12/2026 |
| D-49 | Cada cuenta aparece con su nombre de usuario tal cual; lo que se hace sin sesión (la carga inicial al arrancar) aparece como "Sistema". | Decisión del usuario. | 14/12/2026 |
| D-50 | Cada registro copia los nombres ("Lavandina Ayudín 1 L", la categoría, la cuenta) y guarda los valores ya en texto del negocio ("$1.350,00"). La contraseña nunca se guarda: solo que cambió. | F-03: el registro conserva sus datos aunque después cambie o se desactive lo que nombra. | 14/12/2026 |
| D-51 | Filtros del historial: fecha, cuenta, "Sobre qué" (ventas, productos…) y "Acción" (altas, cambios, anulaciones, activó o desactivó). "Anulaciones" incluye "Volvió a confirmar". Anular o desactivar no muestra un antes y un después aparte. | F-03 pide filtro por tipo de acción (hallazgo G-2 del revisor). El usuario aprobó los dos detalles en el recorrido. | 14/12/2026 |
| D-52 | Lo que pasó antes de la fase 2 no se carga en el historial. | No hay datos reales (D-21) y no hay de dónde sacar quién hizo cada cosa. | 14/12/2026 |
| D-53 | El costo puede quedar vacío ("sin costo") y $0 es un costo válido, distinto de vacío. Nunca negativo. El precio, si se carga, tiene que ser mayor a cero. | F-04: no es lo mismo no saber el costo que que no cueste nada (por ejemplo, una muestra gratis). | 14/12/2026 |
| D-54 | La lista de productos muestra la diferencia entre precio y costo solo en pesos, sin porcentaje. El aviso y el filtro "sin costo" cuentan solo los productos activos. | Lo que la dueña quiere saber es cuánto le deja cada uno; el porcentaje suma jerga. Los inactivos no se venden: no "falta" su costo (hallazgo M-1 del revisor). | 14/12/2026 |
| D-55 | Cambio rápido de precio y costo desde la lista (botón **Precio**), sin abrir el formulario completo. Vuelve a la misma lista, con sus filtros. | F-08: los precios se cambian sobre la marcha; tiene que ser un paso, también desde el celular. | 14/12/2026 |
| D-56 | Cada ítem de venta congela el precio del producto (`PrecioProducto`) y su costo (`CostoUnitario`) al vender. Si lo cobrado difiere, el registro de la venta en el historial suma "Cobró distinto: … a $1.000,00 (vale $1.200,00)". | F-08 y F-05: el servidor conoce el precio y el costo; ni un cambio posterior del producto ni el formulario alteran la venta. | 14/12/2026 |
| D-57 | Si llegan dos líneas del mismo producto con precios distintos, la venta se rechaza. Con el mismo precio, se suman. | Antes se quedaba en silencio con el último precio. La pantalla de venta ya junta el mismo producto en una línea, así que solo pasa armando el pedido a mano. | 14/12/2026 |
| D-58 | La ganancia no se guarda: se calcula al consultar, con (precio cobrado − costo congelado) × cantidad, en un solo lugar (`Application/Servicios/Ganancia/Ganancias.cs`). Lo vendido sin costo no suma y se avisa cuántos productos quedaron afuera. Las anuladas no suman. | F-05. Calcularla de lo congelado da siempre el mismo resultado y no hay un número que se pueda desincronizar. | 14/12/2026 |
| D-59 | Los números de arriba de Ventas siguen al período filtrado; sin fechas, muestran **Hoy**, y el título dice el período. Son cuatro: Ventas, Total vendido, **Promedio por venta** (antes "Ticket promedio") y Ganancia. Se recalculan al filtrar, anular o volver a confirmar, sin recargar la página. | Responde los pendientes 14 y 15 (decisión del usuario, con la recomendación). F-05 ubica la ganancia "en el período filtrado". | 14/12/2026 |
| D-60 | Pantalla **Ganancia** en el menú, para las dos cuentas: por producto, de mayor a menor, con Hoy, Esta semana (desde el lunes), **Este mes** (la de entrada) o fechas elegidas. Una fecha que falta se completa y un rango al revés se da vuelta, sin error. | F-05. Los dos perfiles hacen las mismas tareas (D-05). Es una consulta: no tiene sentido frenar a la dueña con un error. | 14/12/2026 |
| D-61 | Los montos negativos se escriben "-$150,00". | Así se escribe en Argentina; antes salía "$-150,00". | 14/12/2026 |
| D-62 | **Provisoria.** Si una venta (o volver a confirmarla) deja el stock en negativo, se permite: antes de confirmar la línea avisa "Hay 7: el stock va a quedar en -1", después aparece un aviso amarillo y la venta lleva "Quedó en negativo" en el historial. | Pendiente 8: decisión provisoria del usuario hasta que conteste la dueña. Frenar la venta en el mostrador por un stock que puede estar mal contado es peor que corregirlo después con un conteo. | 15/12/2026 |
| D-63 | Un producto sin ningún ingreso ni conteo está **"Sin contar"**: no muestra 0, no avisa stock negativo al venderlo y no aparece en "Para reponer" aunque tenga mínimo. Pasa a tener número con el primer ingreso o conteo. | Igual que "sin costo" (F-04): no saber cuánto hay no es lo mismo que no tener nada. Al arrancar, ningún producto está contado, y la lista de reposición se llenaría de falsos avisos. | 15/12/2026 |
| D-64 | La tabla "Por producto" de **Ganancia** se puede ordenar de tres formas: **mayor ganancia** (la de entrada, como pide F-05), **más vendidos** (cantidad) y **total vendido** (plata cobrada). | Pedido del usuario (15/12/2026). Amplía F-05 sin cambiar su orden por defecto. | 15/12/2026 |
| D-65 | Los movimientos de stock de una venta (venta, anulación, nueva confirmación) no tienen registro propio en el historial: van dentro del registro de la venta. Los ingresos y los conteos sí tienen el suyo ("Ingresó 10 de …", "Ajustó el stock de … de 7 a 5"), en "Sobre qué: Stock". | F-06 pide que todos los movimientos queden en el historial: quedan, pero un registro aparte por cada producto vendido repetiría la venta y taparía lo importante. Es una exclusión con motivo en `ReglasHistorial`. | 15/12/2026 |
| D-66 | Las pantallas no se recargan enteras: cambiar de página, de pestaña, filtrar o guardar actualiza solo la tabla, los números y los mensajes (`parcial.js` o el script de la pantalla), volviendo a la misma página y filtros. Un error al guardar deja la ventana abierta con lo escrito. Todas las tablas paginan con `_Paginador`. | Pedido del usuario (15/12/2026). En el celular, recargar la pantalla entera es lento y hace perder el lugar. | 15/12/2026 |

---

## Notas de sesión

### 15/12/2026 — Fase 4 (cerrada)

- F-06 (envasados): stock por movimientos (`MovimientoStock`, migración `StockMovimientos`, con trigger que impide cambiarlos o borrarlos). Ingreso de mercadería, conteo con motivo obligatorio, venta, anulación y nueva confirmación, estas tres en la misma transacción que la venta. Pantalla de stock de cada producto con sus movimientos, y columna **Stock** en Productos. "Sin contar" (D-63) y stock negativo provisorio (D-62).
- F-07: stock mínimo opcional (en el historial), pantalla **Para reponer** (lo más urgente primero, paginada) con su número en el menú y el aviso en Ventas, que se actualizan sin recargar.
- Pantallas sin recargar (D-66), `_Paginador` único y órdenes de Ganancia (D-64), pedidos del usuario en la sesión.
- Tests: 77 (se sumó `StockTests` y las pantallas de stock a `CelularTests`).
- Revisor:
  - Primera pasada: NO SE PUEDE CERRAR, con 1 grave y 5 menores. G-1: dos toques seguidos en "Anular" devolvían el stock dos veces. Se corrigió con un bloqueo por venta y mandando lo que muestra el botón (si la venta ya está así, no hace nada); el test lo prueba con dos anulaciones juntas y falla sin el bloqueo. Menores: "Para reponer" sin `_Paginador`, número del menú y aviso de Ventas que no se actualizaban sin recargar, un producto inactivo que decía "Para reponer" en su pantalla, órdenes de Ganancia sin registrar (D-64) y documentación. Todo corregido.
  - Segunda: LISTA PARA CERRAR, con 1 menor (anular una venta volvía a la página 1 del listado; ya pasaba en la fase 3). Corregido.
- Recorrido manual (`docs/fase-4-recorrido.md`): A a F, todo ok.
- Para tener en cuenta:
  - D-62 es provisoria: confirmar con la dueña (pendiente 8).
  - El código no distingue sueltos de envasados: si se carga stock de sueltos antes de la fase 5, quizás haya que rehacerlo.

### 14/12/2026 — Fase 3 (cerrada)

- F-04: costo por producto (`Producto.Costo`, vacío = "sin costo"), en el formulario (con lo que deja cada unidad, en vivo) y en la lista (Costo, Precio, Diferencia), con aviso y filtro "sin costo". El costo está en la regla de `Producto` en `ReglasHistorial`.
- F-08: botón **Precio** en la lista (`ProductosService.CambiarPrecioAsync`); al vender se congelan `PrecioProducto` y `CostoUnitario` en cada ítem; "Cobró distinto" en el historial y "Vale $…" en el detalle de la venta; dos precios distintos para el mismo producto se rechazan.
- F-05: ganancia en el detalle de la venta, en los números de Ventas (período filtrado) y en la pantalla **Ganancia** (`GananciaService`).
- Pendientes 14 y 15 respondidos (D-59). Migración `CostosPreciosGanancia` (tres columnas).
- Tests: 59 (se sumó `CostosPreciosGananciaTests`, con 13, y `/Ganancia/Index` a `CelularTests`).
- Revisor:
  - Primera pasada: LISTA PARA CERRAR, con 2 menores (el aviso y el filtro "sin costo" contaban distinto los inactivos; la documentación seguía en la fase 2). Se corrigieron los dos, y el atributo repetido en el paginado de Productos.
  - Segunda: LISTA PARA CERRAR, sin hallazgos.
- Recorrido manual (`docs/fase-3-recorrido.md`): A a F, todo ok. Medición con Chrome sin ventana a 360 px: Productos, ventana de Precio, Ventas, detalle y Ganancia no se desplazan de costado.

### 14/12/2026 — Fase 2 (cerrada)

- F-03: historial de todo lo que cambia datos.
  - Captura automática en `AppDbContext` (`Infrastructure/Historial`: `Bitacora`, `ReglasHistorial`, `NombresHistorial`, `HistorialInterceptor`, `UsuarioActual`). Tabla `Historial` con trigger de solo inserción (migración `Historial`).
  - Se registran ventas (confirmada, anulada, vuelta a confirmar), productos, categorías, marcas, clientes, cuentas (alta, cambios, perfil, contraseña, local, activar y desactivar), locales, tipos de venta y medios de pago.
  - Pantalla **Historial**, solo para la dueña, pensada para el celular, con frases del negocio y filtros por fecha, cuenta, "Sobre qué" y "Acción".
- El seeder ya no actualiza cuentas por fuera de `SaveChangesAsync` (D-47).
- Tests: 46 (se sumó `HistorialTests`, con 16, y `/Historial/Index` a `CelularTests`).
- Revisor:
  - Primera pasada: NO SE PUEDE CERRAR, con 2 graves (escritura del seeder sin registro y falta del filtro por acción). Se corrigieron.
  - Segunda: LISTA PARA CERRAR, sin hallazgos.
- Recorrido manual (`docs/fase-2-recorrido.md`): A a C, todo bien. Medición con Chrome sin ventana: el historial no se desplaza de costado a 360 px.
- Para tener en cuenta en la fase 3: el costo es un campo nuevo de `Producto`; hay que sumarlo a su regla en `ReglasHistorial` (si no, no figura en el historial). La diferencia entre el precio cobrado y el del producto (F-08) va como un dato más del registro de la venta.

### 13-14/12/2026 — Relevamiento y especificación

- Se revisó la preparación para el VPS (Docker). Quedan pendientes para cuando se haga el deploy:
  - `UseForwardedHeaders` detrás del proxy.
  - Puertos 5432 y 8080 expuestos (Docker se saltea UFW).
  - Contraseña del admin fija en `IdentitySeeder.cs`.
  - Cultura `es-AR`.
  - Build pesado en un VPS chico.
- Hay cambios **sin commitear** en el repo: `Dockerfile`, `docker-compose.yml`, `.dockerignore`, `.env.example`, `.gitignore` y `Program.cs` (Data Protection, `MigrateAsync`, ruta `/Error`).
- La dueña respondió las preguntas por audio (resumen en [CLAUDE.md](../CLAUDE.md)). Siguen 9 pendientes, listados en la sección 7 de la especificación.
- Hallazgos en el código que afectan la especificación:
  - El Admin tiene `LocalId = null`, y `VentasController` tira una excepción, así que hoy la dueña no puede vender.
  - Una venta anulada se puede volver a confirmar (`ToggleEstadoAsync`).
  - El precio de la venta se toma tal cual llega del formulario.
- Se escribió la especificación (borrador 1). **Puntos que el usuario tiene que revisar,** porque los propuso Claude y no salieron del usuario ni de la dueña:
  - El Admin puede vender.
  - La fase de celular va antes que las features nuevas.
  - El ingreso de mercadería es manual.
  - Volver a confirmar una venta descuenta stock otra vez.
  - El sistema nunca se queda sin un Admin activo.
  - Los usuarios se desactivan en lugar de borrarse.
- En una copia vieja en WSL (`/home/luki/valentina_clear`) quedaron `CLAUDE.md` y `docs/relevamiento.md`, del momento en que se pensaba reescribir en Node. No se usan.

### 14/12/2026 — Catálogo simple

- Se revisó el modelo del catálogo (Categoría → Producto base → Presentación, con Marca aparte) y se decidió simplificarlo (D-27, F-10). La especificación pasó a borrador 2: se agregó F-10, se incorporó a la fase 0 y se cambió "presentación" por "producto" en F-03, F-04, F-06, F-07, F-08 y en la fase 3.
- La sección 3 de la especificación decía "cuatro niveles en fila"; se corrigió: la marca es una lista aparte que se combina en la presentación.
- Queda un pendiente para el usuario (pendiente 10): si al desactivar una categoría o una marca sus productos se siguen ofreciendo al vender. Hoy el buscador de la venta filtra solo por el `Activo` de la presentación.
- No se tocó código.

### 14/12/2026 — Catálogo del negocio

- Se revisó el catálogo del negocio (29 imágenes). El usuario confirmó que es viejo (precios desactualizados), pero que los productos son los vigentes, y que **hay un solo local**, aunque el catálogo mencione dos sucursales. El resumen quedó en `CLAUDE.md`, en "Contexto de uso".
- El catálogo confirma F-10: los artículos son una lista plana, y la marca es opcional y secundaria.
- Contesta en parte el pendiente 5 (sueltos en tamaños fijos, con precio por tamaño) y suma los pendientes 11 a 13 de la especificación.
- **Propuesta para la fase 5, no decidida:** un "granel" opcional al que apuntan los productos sueltos. Cada tamaño es un producto normal con su precio, y al venderse descuenta sus litros del granel. Depende de los pendientes 5, 11 y 12.
- Idea, fuera de alcance por ahora: hacer la carga inicial (unos 300 a 350 productos) importando una planilla armada desde el catálogo.

### 14/12/2026 — KPIs de Ventas

- Al revisar el "ticket promedio" (total vendido ÷ cantidad de ventas confirmadas de hoy, en `VentasService.BuildKpisHoyAsync`) surgieron los pendientes 14 a 16 de la especificación: el nombre "Ticket promedio" es jerga, los KPIs no siguen el período filtrado (y eso afecta a F-05) y los montos salen sin formato `es-AR`.

### 14/12/2026 — Fase 1 (cerrada)

- F-09: todas las pantallas funcionan a 360 px.
  - Listados como tarjetas con botones grandes y texto ("Editar", "Desactivar", "Ver", "Anular", "Quitar").
  - Ventanas a pantalla completa con los botones fijos abajo.
  - Letra de 16 px también en el celular (con menos, el iPhone hace zoom al tocar un campo).
  - Controles de al menos 44 px, incluidos el botón ☰ y los números de página.
  - Nueva venta reordenada en el celular (D-42).
- Cultura es-AR fija (D-39): montos como "$1.499,50" y cantidades como "0,5".
- Login: rótulo "Contraseña" y mensajes de campo obligatorio en castellano. Se quitó la carga de los validadores de jQuery, que nunca funcionó (faltaba jQuery) y daba un error de JS.
- Tests: 30 (se sumó `CelularTests`: convención de tarjetas y ventanas en todas las pantallas, estilos del celular y formato argentino).
- Revisor:
  - Primera pasada: LISTA PARA CERRAR con 4 menores (pendiente 16 sin registrar en los documentos, ☰ y números de página de menos de 44 px, paginador de Locales fuera de la convención, documentación sin actualizar) y un riesgo sin verificar (precio con punto en la venta). Todo se corrigió.
  - Segunda: LISTA PARA CERRAR, sin hallazgos.
- Recorrido manual (`docs/fase-1-recorrido.md`): A a F, todo bien, en el modo celular del navegador. Medición con Chrome sin ventana: 16 vistas sin desplazamiento lateral.
- Para tener en cuenta:
  - En la PC, los botones "Filtrar" y "Limpiar" de Productos se parten en dos líneas. Ya pasaba antes y no se tocó.
  - Falta probar en un celular real cambiar el precio dentro de una venta (D-43).

### 14/12/2026 — Fase 0 (cerrada)

- Reorganización:
  - Servicios para Productos y Usuarios; ningún controller usa `AppDbContext`.
  - Una sola excepción de negocio (`ReglaNegocioException`) que `ManejoErroresFilter` convierte en mensaje. Se eliminó `ServiceResult`.
  - Namespaces alineados con las carpetas.
  - `site.js` partido en un archivo por pantalla; `_ProductosModals` partido.
  - Proyecto `Valentina-Clear.Tests` con 27 tests de integración contra Postgres real.
- F-01:
  - Roles Admin y Usuario; el rol Moderador se migra a Usuario y se borra.
  - Pantalla de Usuarios: alta, edición, contraseña, activar y desactivar; nunca queda sin dueña activa.
  - El Admin vende. Locales queda oculta. Se agregó el botón Salir.
- F-02: cada venta guarda el usuario que la hizo, que no se puede cambiar; columna "Vendió" en el listado y en el detalle.
- F-10: catálogo de un solo nivel (`Producto`), formulario único, sugerencia de nombre, aviso de nombre repetido y código de barras único.
- Bugs viejos que aparecieron y se corrigieron:
  - Las alertas de Productos estaban comentadas.
  - Faltaban `clientes.js` y `locales.js`.
  - Los botones de la tabla de ventas dejaban de andar después de recargarla.
  - El envío de la edición de presentación estaba roto.
  - Los mensajes técnicos al usuario ("(400)", "Error de red").
- Revisor:
  - Primera pasada: 2 graves (borrado físico y escritura desde el controller de login), corregidos.
  - Segunda: LISTA PARA CERRAR.
  - Después se sumó F-10 a la fase (commit `e0a5cec`, hecho en otra sesión), y su revisión también dio LISTA PARA CERRAR. Los menores se corrigieron.
- Recorrido manual (`docs/fase-0-recorrido.md`): A a E, todo bien.
- Para tener en cuenta:
  - WSL se apaga solo si no queda ninguna terminal de Ubuntu abierta, y apaga los contenedores con él. Para usar la app hay que dejar una terminal de Ubuntu abierta (o un proceso que lo mantenga vivo).
  - Siguen sin resolverse los pendientes de producción de `CLAUDE.md` (contraseña del admin, puertos, forwarded headers). La cultura `es-AR` se resolvió en la fase 1 (D-39).
