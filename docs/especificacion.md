# Valentina Clear — Especificación

Versión: borrador 2 · 14/12/2026 (se suma F-10, catálogo simple)

Convenciones:

- **[EXISTE]**: ya está en el código.
- **[NUEVO]**: hay que construirlo.
- **[CAMBIA]**: existe y se modifica.
- **[A CONFIRMAR]**: decisión pendiente. No se implementa hasta tener respuesta.

---

## 1. Contexto del negocio y objetivos

Valentina Clear es un comercio minorista de artículos de limpieza con un solo local. Vende productos envasados y también productos sueltos por litro o mililitro. Atiende una empleada, que se encarga del local y vende desde la PC del mostrador. La dueña encargó el sistema. No se lleva bien con la tecnología y usa mucho más el celular que la computadora.

Hoy el negocio no tiene control sobre su mercadería ni sobre sus márgenes: los precios se fijan sobre la marcha y no se sabe con certeza cuánto cuesta cada cosa ni cuánto deja. Lo que la dueña pidió, con sus palabras, es "la contabilidad": **saber cuánto le salen las cosas, cuánto le dejan y qué tiene que reponer**. Además quiere poder confiar en lo que pasa en el local sin estar presente. Para eso, todo lo que se hace en el sistema tiene que quedar registrado y no se puede borrar.

Objetivos:

1. Saber cuánto se gana en cada venta y con cada producto.
2. Saber cuánta mercadería hay y qué hay que reponer.
3. Tener un registro completo y confiable de todo lo que se hace en el sistema.
4. Que la dueña pueda hacer todo desde el celular.

---

## 2. Arquitectura y stack

| Pieza                                                | Estado   | Detalle                                                                                                                                                    |
| ---------------------------------------------------- | -------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------- |
| ASP.NET Core MVC, .NET 10, vistas Razor              | [EXISTE] | Se mantiene. Los diseños actuales se mantienen.                                                                                                           |
| PostgreSQL 17 + EF Core 10 (Npgsql)                  | [EXISTE] | Migraciones aplicadas al arrancar. Fechas en UTC, mostradas en hora de Argentina (`Infrastructure/Fechas.cs`).                                           |
| ASP.NET Identity                                     | [CAMBIA] | Roles actuales: Admin, Moderador, Usuario. Quedan solo **Admin** y **Usuario**.                                                                |
| Docker Compose (`db` + `app`)                    | [EXISTE] | Para desarrollo en la PC. El deploy al VPS está fuera de alcance.                                                                                         |
| Servicios de aplicación (`Application/Servicios`) | [CAMBIA] | Hoy los tienen Clientes, Locales y Ventas. Se suman Productos, Usuarios, Historial y Stock. Toda escritura pasa por un servicio.                           |
| Manejo de errores                                    | [CAMBIA] | Hoy conviven `ServiceResult` (sin uso) y `InvalidOperationException`. Se usa una única excepción de regla de negocio y se elimina `ServiceResult`. |
| JavaScript (`wwwroot/js/site.js`, 1455 líneas)    | [CAMBIA] | Se separa en un archivo por módulo.                                                                                                                       |
| Catálogo de productos                                | [CAMBIA] | Hoy: Categoría → Producto base → Presentación (`ProductoSku`), con la marca como lista aparte. Pasa a un solo nivel de producto, con categoría y marca como listas (F-10). |
| Proyecto de tests                                    | [NUEVO]  | Tests de integración contra PostgreSQL real para venta, anulación, stock e historial.                                                                    |
| Historial (auditoría)                               | [NUEVO]  | Tabla de solo inserción. Se escribe en la misma transacción que el cambio.                                                                               |
| Stock por movimientos                                | [NUEVO]  | El saldo es la suma de los movimientos; nunca un número que se edita a mano.                                                                              |

Estructura del código tras la fase 0:

- **Controllers** finos: reciben el pedido, llaman a un servicio y devuelven la vista. No usan `AppDbContext` directamente.
- **Servicios** con la lógica y las reglas de negocio. El namespace coincide con la carpeta (`Application.Servicios`).
- **Usuarios**: su lógica sale de `LocalesService` y pasa a un servicio propio.

---

## 3. Qué hace la aplicación hoy

- **Ingreso al sistema** con usuario y contraseña. Cada usuario pertenece a un local, salvo el Admin, que no tiene local.
- **Locales:** alta, edición y activar/desactivar, solo para Admin. Al crear un local se crea su cuenta de usuario.
- **Productos**, organizados en tres niveles: Categoría → Producto base → Presentación (en el código, `ProductoSku`). La marca es una lista aparte, que se combina en la presentación: producto base + marca + tamaño, por ejemplo "Lavandina Ayudín 1 L". Lo que se vende es la presentación, que tiene un código de barras opcional y un precio de venta. Todo se puede activar y desactivar. **[CAMBIA]** Desde la fase 0, el catálogo pasa a un solo nivel de producto (F-10). **[CAMBIA]** Antes se podía borrar lo que no estaba en uso; desde la fase 0 no se borra nada, solo se desactiva.
- **Clientes:** número automático, nombre, apellido, celular, email y notas.
- **Ventas:**
  - Número correlativo por local y cliente opcional.
  - Tipo de venta: En local o Envío.
  - Un medio de pago: Efectivo, Transferencia, Débito, Crédito o QR.
  - Cantidades con decimales. El precio queda fijado en cada ítem.
  - Anular y volver a confirmar una venta, sin borrarla.
  - Listado con filtros, KPIs y detalle.
- **Limitaciones actuales:**
  - El Admin no puede vender, porque no tiene local.
  - No se registra quién hizo cada venta.
  - No hay costos, stock ni historial.
  - El precio de cada ítem se toma tal cual llega del formulario.

---

## 4. Especificación funcional

### F-01 — Perfiles Admin y Usuario, y administración de usuarios

**Para qué sirve.** La dueña controla quién entra al sistema, y la empleada trabaja sin trabas.

**Qué hace.**

- Hay dos perfiles:
  - **Admin**, para la dueña.
  - **Usuario**, para la cuenta del local que usa la empleada.
  - Se elimina el rol Moderador.
- Los dos perfiles pueden hacer las mismas tareas del negocio: vender, anular, gestionar productos, precios, costos, stock y clientes. El Admin tiene además dos cosas: la **administración de usuarios** y el **historial** (F-03).
- Administración de usuarios: el Admin puede crear usuarios, editarlos, desactivarlos y cambiarles la contraseña.
- **El Admin puede vender.** Sus ventas quedan asociadas al único local.
- La pantalla de Locales se oculta. La entidad `Local` se mantiene en el código por si en el futuro hay sucursales.

**Límites duros.**

- Un Usuario nunca ve ni accede a la administración de usuarios ni al historial, tampoco escribiendo la dirección a mano.
- Nunca se puede quedar el sistema sin ningún Admin activo.
- Los usuarios no se borran: se desactivan, para que el historial siga mostrando quién hizo cada cosa.
- Un usuario desactivado no puede ingresar.

**Cómo se ve que funciona.**

- Al entrar con la cuenta del local, el menú no muestra "Usuarios" ni "Historial".
- Al entrar como Admin, los dos aparecen.
- Escribiendo a mano la dirección de Usuarios con la cuenta del local, aparece "Acceso denegado".
- El Admin hace una venta y queda registrada.
- El Admin desactiva un usuario de prueba, y ese usuario no puede ingresar.

---

### F-02 — Cada venta registra quién la hizo

**Para qué sirve.** Saber desde qué cuenta se hizo cada venta.

**Qué hace.**

- Toda venta guarda el usuario que la confirmó.
- El usuario se ve en el listado de ventas y en el detalle de cada venta.

**Límites duros.**

- No puede existir una venta sin usuario.
- El usuario de una venta no se puede cambiar después.
- Como la empleada usa la cuenta compartida del local, el sistema distingue entre **la cuenta del local y la dueña**, no entre personas.

**Cómo se ve que funciona.**

- Se hace una venta con la cuenta del local y otra como Admin.
- En el listado, cada una muestra la cuenta correcta.

---

### F-03 — Historial de todo lo que se hace

**Para qué sirve.** La dueña puede confiar en lo que pasa en el local sin estar ahí, y reconstruir cualquier diferencia.

**Qué hace.**

- Registra toda acción que cambia datos, entre otras:
  - Ventas confirmadas, anuladas y vueltas a confirmar.
  - Altas, cambios, activaciones y bajas de productos, categorías, marcas, clientes y usuarios.
  - Cambios de precio y de costo.
  - Movimientos de stock.
- Cada registro guarda la fecha y hora, quién lo hizo, qué hizo, sobre qué cosa, y **cómo estaba antes y cómo quedó**.
- El Admin tiene una pantalla de historial, con lo más nuevo primero, filtros por fecha, por usuario y por tipo de acción, y texto en lenguaje del negocio. Por ejemplo: "Cuenta del local cambió el precio de Lavandina Ayudín 1 L de $1.200 a $1.350".

**Límites duros.**

- **Nadie puede modificar ni borrar el historial desde el sistema, ni siquiera el Admin.**
- Un cambio y su registro se guardan juntos: nunca puede quedar un cambio guardado sin registro, ni un registro de algo que no se guardó.
- Si algo se borra, el registro conserva todos los datos que tenía.
- Solo el Admin ve el historial.

**Cómo se ve que funciona.**

- Con la cuenta del local se cambia un precio, se anula una venta y se edita un cliente.
- El Admin abre el historial y ve las tres acciones, con hora, cuenta y el valor anterior y el nuevo.

---

### F-04 — Costo de cada producto

**Para qué sirve.** Saber cuánto le sale cada producto. Es la base para calcular la ganancia.

**Qué hace.**

- Cada producto tiene un **costo**, cargado a mano.
- El costo se edita igual que el precio, y cada cambio queda en el historial (F-03).
- En la lista de productos se ven el costo, el precio y la diferencia entre los dos.
- Los productos sin costo cargado se distinguen a simple vista, y se pueden filtrar para ver cuáles faltan.

**Límites duros.**

- El costo no puede ser negativo.
- Un producto sin costo cargado queda **"sin costo"**, nunca con costo cero. No es lo mismo no saberlo que que no cueste nada.
- Cambiar el costo hoy no modifica el costo de las ventas pasadas.

**Cómo se ve que funciona.**

- Se carga el costo de un producto y aparece en la lista con su diferencia.
- Se filtra por "sin costo" y aparecen las que faltan.

---

### F-05 — Ganancia

**Para qué sirve.** Responder la pregunta central de la dueña: cuánto le deja lo que vende.

**Qué hace.**

- Al confirmar una venta, cada ítem guarda el **costo vigente en ese momento**, igual que hoy guarda el precio.
- Ganancia de un ítem = (precio − costo) × cantidad.
- La ganancia se ve en el detalle de cada venta, y como total en el período filtrado del listado de ventas, junto a los KPIs actuales.
- Hay una vista de **ganancia por producto** en un período, ordenada de mayor a menor.

**Límites duros.**

- Las ventas anuladas no suman ganancia.
- Un ítem cuyo producto no tenía costo no se cuenta como 100 % ganancia. Se muestra como "sin costo", y el total aclara cuántos ítems quedaron sin calcular.
- La ganancia de una venta ya hecha no cambia si después cambia el costo del producto.

**Cómo se ve que funciona.**

- Un producto tiene costo $800 y precio $1.200. Se venden 2.
- El detalle de la venta muestra una ganancia de $800.
- La vista por producto lo muestra con esa ganancia.
- Al anular la venta, la ganancia desaparece de los totales.

---

### F-06 — Control de stock

**Para qué sirve.** Saber cuánta mercadería hay sin tener que contarla.

**Qué hace.**

- Cada producto tiene un stock. El stock es la **suma de sus movimientos**:
  - **Venta:** descuenta.
  - **Anulación:** devuelve.
  - **Volver a confirmar una venta:** descuenta otra vez.
  - **Ingreso de mercadería:** suma, cargado a mano.
  - **Ajuste:** corrige el stock contra un conteo real, con un motivo obligatorio.
- Cada producto muestra su stock actual y la lista de sus movimientos.
- Todos los movimientos quedan en el historial (F-03).

**Límites duros.**

- El stock nunca se edita como un número suelto: todo cambio es un movimiento con fecha, cuenta y motivo.
- Los movimientos no se borran ni se editan. Un error se corrige con otro movimiento.
- Si una venta deja el stock en negativo, ¿se permite o se bloquea? **[A CONFIRMAR]**
- Productos sueltos: si el stock se lleva en litros o en bidones, y si envasar descuenta litros del suelto. **[A CONFIRMAR]** (pendientes 5 y 6 de la dueña).

**Cómo se ve que funciona.**

- Se ingresan 10 unidades de un producto y se venden 3: el producto muestra stock 7.
- Se anula la venta: vuelve a 10.
- La lista de movimientos del producto muestra los tres pasos.

---

### F-07 — Stock mínimo y lista de reposición

**Para qué sirve.** Que la dueña sepa qué tiene que comprar sin revisar producto por producto.

**Qué hace.**

- Cada producto puede tener un **stock mínimo**, que es opcional.
- Hay una pantalla **"Para reponer"** con los productos cuyo stock está en el mínimo o por debajo. Muestra cuánto hay y cuál es el mínimo, y se ordena por urgencia.
- La pantalla de inicio indica cuántos productos hay para reponer y lleva a esa lista.

**Límites duros.**

- Un producto sin stock mínimo cargado nunca aparece en la lista de reposición.
- Los productos inactivos no aparecen.

**Cómo se ve que funciona.**

- A un producto con stock 7 se le pone mínimo 8, y aparece en "Para reponer".
- Se ingresan 5 unidades, y desaparece de la lista.

---

### F-08 — Cambio de precio, registrado

**Para qué sirve.** Hoy los precios se ponen sobre la marcha. Cambiarlos tiene que ser fácil, y tiene que quedar claro cuándo y quién los cambió.

**Qué hace.**

- **En el producto:** el precio de un producto se cambia desde la lista de productos, sin entrar a un formulario largo. Cada cambio queda en el historial.
- **En la venta:** el precio aparece cargado desde el producto y se puede modificar para esa venta. Cuando el precio cobrado difiere del precio del producto, el historial lo registra: precio del producto, precio cobrado y cuenta.
- El servidor siempre conoce el precio del producto. El precio de la venta no se toma a ciegas desde el formulario.

**Límites duros.**

- El precio no puede ser cero ni negativo (regla que ya existe).
- Cambiar el precio dentro de una venta **no** cambia el precio del producto.
- Cambiar el precio del producto no modifica las ventas pasadas.

**Cómo se ve que funciona.**

- En una venta se cobra $1.000 un producto que vale $1.200.
- En el historial aparece la diferencia, con la cuenta que la hizo.
- El producto sigue valiendo $1.200.

---

### F-09 — Toda la app usable desde el celular

**Para qué sirve.** La dueña usa mucho más el celular que la computadora y tiene que poder hacer todo desde ahí.

**Qué hace.**

- Todas las pantallas funcionan en un celular: ventas, productos, clientes, stock, reposición, ganancia, usuarios e historial.
- Las tablas se convierten en tarjetas en pantallas chicas, y los botones tienen tamaño para tocar con el dedo.
- La pantalla de venta mantiene su diseño pensado para la PC del mostrador, y también funciona en el celular.
- Se mantiene la línea visual actual.

**Límites duros.**

- Ninguna función queda disponible solo en la PC.
- Ninguna pantalla obliga a desplazarse de costado en un celular.

**Cómo se ve que funciona.**

- Desde un celular real (o el modo celular del navegador, a 360 px de ancho), se recorre cada pantalla.
- Se hace una venta, se cambia un precio y se carga un ingreso de stock sin hacer zoom ni desplazarse de costado.

---

### F-10 — Catálogo simple: un producto es lo que se vende

**Para qué sirve.** Que cargar un producto nuevo sea un solo paso, también desde el celular, y que "producto" signifique lo mismo para la dueña que para el sistema: "Lavandina Ayudín 1 L".

**Qué hace.**

- El catálogo tiene un solo nivel de producto, y cada producto es algo que se vende.
- Desaparece el producto base. Las categorías y las marcas se mantienen como listas.
- Cada producto tiene:
  - Nombre, obligatorio.
  - Categoría, obligatoria.
  - Marca, opcional (por ejemplo, un producto suelto puede no tenerla).
  - Tamaño (cantidad y unidad), opcional.
  - Código de barras, opcional.
  - Precio de venta, como hoy.
  - Las fases 3, 4 y 5 le suman costo, stock mínimo y los datos para la venta suelta.
- Se carga en **un solo formulario**. La categoría y la marca se eligen con un buscador que permite crear una nueva sin salir del formulario.
- El nombre lo escribe quien carga el producto. Si se completan marca y tamaño, el formulario propone un nombre, que se puede editar.
- La lista de productos se busca por nombre y se filtra por categoría y por marca.

**Límites duros.**

- Dos productos no pueden tener el mismo código de barras.
- Si ya existe un producto con el mismo nombre, sin distinguir mayúsculas ni acentos, el sistema lo avisa antes de guardar.
- Productos, categorías y marcas no se borran: se desactivan.
- Un producto inactivo no aparece al vender.
- Al desactivar una categoría o una marca, ¿sus productos se siguen ofreciendo al vender? **[A CONFIRMAR]** (pendiente 10).
- En pantalla nunca aparecen "producto base", "presentación" ni "SKU".

**Cómo se ve que funciona.**

- Desde el formulario de producto se carga "Suavizante Vivere 900 ml": se elige una categoría existente y se crea la marca "Vivere" sin salir del formulario.
- El producto aparece en la lista, y al vender se encuentra escribiendo "suav".
- Al cargar otro "suavizante vivere 900 ml", aparece el aviso de que ya existe.
- Se carga un producto sin marca.

---

## 5. Fuera de alcance

No se construye en esta etapa. Los ítems marcados [A CONFIRMAR] dependen de una respuesta de la dueña.

| Tema                                              | Motivo                                                                  |
| ------------------------------------------------- | ----------------------------------------------------------------------- |
| Factura electrónica AFIP/ARCA                    | [A CONFIRMAR] con la dueña. Es el módulo más grande.                 |
| Fiado / cuenta corriente de clientes              | [A CONFIRMAR]; se cree que no fía.                                     |
| Cierre de caja / arqueo                           | [A CONFIRMAR]; no se sabe si cuentan la plata ni quién.                |
| Compras y proveedores                             | [A CONFIRMAR] cómo compra. El ingreso de mercadería es manual (F-06). |
| Gastos del local (alquiler, luz, sueldos)         | [A CONFIRMAR] si "contabilidad" los incluye.                            |
| Cambios en envíos (dirección, costo, estado)    | Queda como hoy hasta saber cómo hacen los envíos.                     |
| Promociones por WhatsApp a clientes               | Por ahora los clientes se guardan solo como datos.                      |
| Deploy al VPS                                     | Es lo último; las fases se muestran en la PC de desarrollo.            |
| App nativa o PWA (ícono instalable)              | La web adaptada al celular cubre la necesidad (F-09).                   |
| Aumento masivo de precios                         | Los precios no se manejan de forma organizada; alcanza con F-08.        |
| Varias sucursales                                 | Hay un solo local. La entidad `Local` se conserva para el futuro.     |
| Pagos combinados en una venta                     | En este negocio se paga con un solo medio.                              |
| Lector de código de barras                       | No tienen lector. El código ya es opcional y queda listo para usarlo.  |
| Distinguir personas dentro de la cuenta del local | La empleada usa una cuenta compartida.                                  |

---

## 6. Plan por fases

El plan definitivo está en la sección 8, al final del documento.

---

## 7. Pendientes [A CONFIRMAR]

Con la dueña:

1. ¿Hace factura electrónica de AFIP/ARCA?
2. ¿Fía a clientes?
3. ¿Cuenta la plata al cerrar? ¿Quién la cuenta?
4. ¿Cómo compra la mercadería? ¿A qué proveedores, cada cuánto, con factura o remito?
5. Sueltos: ¿compra en bidones y vende por litro? ¿El stock se cuenta en litros o en bidones? (Respuesta parcial, por el catálogo: venden en tamaños fijos con precio propio por tamaño, en el envase del cliente o en un bidón que se vende aparte. Falta saber cómo compran.)
6. ¿Envasa ella? ¿Pasar producto suelto a botellas tiene que descontar litros?
7. "Contabilidad": ¿incluye gastos del local?
8. Si una venta deja el stock en negativo, ¿se permite o se bloquea?
9. ¿Cómo hacen los envíos? ¿Hace falta registrar algo más que el tipo de venta?

Con el usuario:

10. Al desactivar una categoría o una marca, ¿sus productos se siguen ofreciendo al vender? (F-10)

Con la dueña (surgen del catálogo del negocio, 14/12/2026):

11. Los sueltos, ¿se venden solo en los tamaños del catálogo (1/4, 1/2, 1 y 5 L, y 10 L en promo) o también por cantidad libre (por ejemplo, 2 L servidos)?
12. El stock de líquidos, ¿se cuenta por aroma o tipo (un bidón por aroma) o por línea (por ejemplo, "Jabón para ropa ECO")?
13. ¿Venden también a revendedores, con otra lista de precios?

Con el usuario (pantalla de Ventas, 14/12/2026):

14. ¿Se cambia "Ticket promedio" por "Promedio por venta" (u otro nombre sin jerga)?
15. Los KPIs de Ventas (ventas, total y ticket promedio) hoy muestran siempre el día de hoy, aunque se filtre otro período. ¿Muestran siempre "hoy" o el período filtrado? Define también cómo se muestra el total de ganancia de F-05, que la especificación ubica "en el período filtrado".
16. ~~¿Se fija la cultura `es-AR` ya, en lugar de esperar al deploy?~~ **Respondido (14/12/2026):** sí, se fijó en la fase 1. Los montos se ven como "$1.499,50" y los formularios se siguen leyendo con punto decimal (D-39).

---

## 8. Plan por fases definitivo

**Criterio duro:** una fase no termina cuando el código está escrito. Termina cuando hay algo que se puede mostrar en pantalla y se recorrió el "Cómo se ve que funciona" de sus features. Una fase sin entregable visible está mal cortada: se parte o se fusiona con otra.

Cada fase se cierra con la checklist de cierre de [CLAUDE.md](../CLAUDE.md).

| Fase | Contenido | ENTREGABLE VISIBLE | Features |
|---|---|---|---|
| **0 — Puesta al día** | Reorganización del código: servicios para Productos y Usuarios; controllers sin acceso directo a la base; una sola forma de manejar errores; namespace alineado con la carpeta; `site.js` separado por módulo; `_ProductosModals` partido; proyecto de tests. Roles Admin y Usuario; administración de usuarios; el Admin puede vender; pantalla de Locales oculta; usuario registrado en cada venta. Catálogo simple: un solo nivel de producto, sin producto base, cargado desde un solo formulario. | Con la cuenta del local, el menú no muestra Usuarios. Como Admin, sí lo muestra, y desde ahí se crea y se desactiva un usuario. El Admin hace una venta. El listado de ventas muestra qué cuenta hizo cada una. Se carga "Suavizante Vivere 900 ml" desde un solo formulario, creando la marca en el momento, y se vende. Todas las pantallas actuales se recorren con una lista de comprobación y funcionan igual que antes, salvo el catálogo, que cambia según F-10. Los tests corren y pasan, y la salida se ve en la consola. | F-01, F-02, F-10 |
| **1 — Celular** | Adaptar al celular todas las pantallas existentes. Desde acá, toda pantalla nueva se construye ya adaptada. | En un celular (o el modo celular del navegador, a 360 px): se hace una venta, se edita un producto, se busca un cliente y se administra un usuario, sin hacer zoom ni desplazarse de costado. | F-09 |
| **2 — Historial** | Registro de todo lo que cambia datos, en la misma transacción que el cambio, sin posibilidad de borrarlo. Pantalla de historial para el Admin, con filtros. | Con la cuenta del local se cambia un producto, se anula una venta y se edita un cliente. El Admin abre el historial en el celular y ve las tres acciones, con hora, cuenta, valor anterior y valor nuevo. Con la cuenta del local, el historial no aparece y su dirección da "Acceso denegado". | F-03 |
| **3 — Costos, precios y ganancia** | Costo por producto y filtro "sin costo"; cambio rápido de precio; precio editable en la venta, comparado en el servidor; costo congelado en cada ítem; ganancia por venta, por período y por producto. | Se carga un costo de $800 a un producto de $1.200. Se venden 2, cobrando uno con precio modificado. El detalle de la venta muestra la ganancia; la vista por producto también. El historial muestra la diferencia de precio. Al anular la venta, su ganancia desaparece de los totales. | F-04, F-08, F-05 |
| **4 — Stock de envasados y reposición** | Stock por movimientos (ingreso, venta, anulación, nueva confirmación, ajuste con motivo) para productos envasados. Stock mínimo, pantalla "Para reponer" y aviso en el inicio. **Para arrancar necesita:** respuesta de la dueña sobre si se permite el stock negativo (pendiente 8). | Se ingresan 10 unidades y se venden 3: el producto muestra 7. Se anula la venta: muestra 10. Se ve la lista de movimientos. Con mínimo 8 y stock 7, el producto aparece en "Para reponer" y el inicio lo avisa. Se ingresan 5 unidades y desaparece de la lista. | F-06 (envasados), F-07 |
| **5 — Stock de sueltos** | Stock de productos sueltos según cómo compran y venden. **Para arrancar necesita:** respuestas de la dueña sobre bidones, litros y envasado (pendientes 5 y 6). El contenido exacto se define con esas respuestas. | Se ingresa mercadería suelta y se vende una cantidad fraccionada (por ejemplo 0,5 L). El stock del producto suelto se actualiza en la unidad acordada y se ve su lista de movimientos. | F-06 (sueltos) |
