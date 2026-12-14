# Fase 0 — Recorrido manual del entregable

Para el paso 2 de la checklist de cierre (`CLAUDE.md`). Se hace en la app levantada con Docker.

**Preparación**

```bash
# desde WSL, en /mnt/c/dev/Valentina-Clear
docker compose up -d --build
```

Abrir http://localhost:8080 en el navegador. La dueña entra con `admin` / `Admin123!`.

Marcar cada punto al comprobarlo. Si algo falla, anotarlo al final.

> **14/12/2026:** las secciones A a D se recorrieron con el catálogo viejo y dieron todo bien. Después se implementó F-10 (catálogo simple), así que falta la **sección E** y volver a mirar los puntos marcados con **(F-10)**.

---

## A. Perfiles y usuarios (F-01)

- [ ] A1. Entrar como `admin`. El menú lateral muestra **Ventas, Clientes, Productos y Usuarios**. **No** aparece "Locales".
- [ ] A2. Arriba a la derecha está el botón **Salir**.
- [ ] A3. Ir a **Usuarios**. El listado muestra `admin (vos)`, perfil "Dueña", estado Activo y la fecha del último ingreso.
- [ ] A4. Crear un usuario `local`, perfil **Local**, contraseña `local123`. Aparece en el listado como Activo.
- [ ] A5. Intentar crear otro usuario `local`: aparece el aviso "Ya existe un usuario 'local'".
- [ ] A6. Intentar desactivar a `admin` (ícono de persona tachada): aparece el aviso "tiene que quedar al menos una cuenta de dueña activa". El admin sigue activo.
- [ ] A7. Editar `admin` y cambiarle el perfil a "Local": aparece el mismo aviso y no se cambia.
- [ ] A8. **Salir.** Entrar como `local` / `local123`. El menú muestra **Ventas, Clientes y Productos**. **No** aparecen "Usuarios" ni "Locales".
- [ ] A9. Con la cuenta `local`, escribir a mano en la barra de direcciones `http://localhost:8080/Usuarios/Index`: aparece la pantalla de **acceso denegado**.
- [ ] A10. Con la cuenta `local`, escribir `http://localhost:8080/Locales/Index`: también **acceso denegado**.
- [ ] A11. Salir. Entrar como `admin`, ir a Usuarios y **desactivar** `local`. Queda Inactivo.
- [ ] A12. Salir. Intentar entrar como `local`: "Usuario o contraseña incorrectos". No entra.
- [ ] A13. Como `admin`, **activar** de nuevo `local`. Salir y entrar como `local`: ahora sí entra.

## B. Usuario en la venta y la dueña vende (F-01, F-02)

Para vender hace falta al menos un producto con precio. Si no hay ninguno, cargarlo primero (ver E1).

- [ ] B1. Como `admin`, ir a **Ventas**. Está el botón **+ Nueva venta**.
- [ ] B2. Hacer una venta: buscar un producto, agregarlo, elegir medio de pago y confirmar. La venta aparece en el listado.
- [ ] B3. El listado tiene la columna **Vendió**, y esa venta dice `admin`.
- [ ] B4. Abrir el detalle de la venta (ojito): muestra **Vendió: admin**.
- [ ] B5. Salir, entrar como `local` y hacer otra venta. En el listado, esa venta dice `local` y la anterior sigue diciendo `admin`.
- [ ] B6. Anular una venta (⛔): queda Anulada. Volver a confirmarla (↺): queda Confirmada. En ningún caso desaparece del listado.
- [ ] B7. Después de anular, los botones de página y el ojito de detalle **siguen funcionando**. (Antes dejaban de andar después de recargar la tabla.)

## C. Pantallas actuales funcionan igual que antes de la reorganización

Productos:

- [ ] C1. Pestaña **Categorías**: crear una categoría, editarla, desactivarla y activarla. Cada acción muestra un mensaje verde arriba.
- [ ] C2. Crear una categoría con un nombre que ya existe (aunque cambien mayúsculas o tildes): aparece un **mensaje rojo** "Ya existe una categoría…". (Antes no se avisaba nada.)
- [ ] C3. Pestaña **Marcas**: crear, editar, desactivar y activar.
- [ ] C4. **(F-10)** Las pestañas son tres: **Productos, Categorías y Marcas**. Ya no existen "Productos base" ni "Presentaciones".
- [ ] C5. **(F-10)** El producto que había antes aparece en la pestaña Productos con su nombre completo (por ejemplo "Desinfectante para piso Cif 2 L"), y las ventas viejas lo siguen mostrando en su detalle.
- [ ] C6. En ninguna pestaña (Productos, Categorías, Marcas), ni en Clientes, aparece un botón para **eliminar**: solo Editar y Activar/Desactivar. (Regla "nunca se borra nada".)
- [ ] C7. Los filtros y la búsqueda de cada pestaña funcionan, y el paginado también si hay más de 10 elementos.

Clientes:

- [ ] C8. Crear un cliente (nombre, apellido, celular). Aparece en la tabla.
- [ ] C9. Editarlo, desactivarlo y activarlo. Buscarlo por nombre.
- [ ] C10. Como `admin` también se pueden crear clientes. (Antes daba error porque la dueña no tenía local.)

Ventas:

- [ ] C11. Los filtros por fecha y por texto funcionan.
- [ ] C12. Los KPIs del día (ventas, total y ticket promedio) reflejan las ventas confirmadas de hoy.

## D. Tests

- [ ] D1. Con el compose levantado, desde la raíz del repo en Windows: `dotnet test Valentina-Clear.Tests`. La salida termina en **"Correctas! - Con error: 0"** (27 tests).

## E. Catálogo simple (F-10)

- [ ] E1. En **Productos**, tocar **+ Nuevo producto**. Se abre un solo formulario: nombre, categoría, marca, tamaño, código de barras y precio.
- [ ] E2. Escribir el nombre "Suavizante". Elegir una **categoría que ya existe** de la lista que aparece al tocar el campo.
- [ ] E3. En marca, escribir **"Vivere"** (que no existe). Abajo aparece "Se va a crear la marca nueva "Vivere" al guardar".
- [ ] E4. Tamaño **900**, unidad **ml**. Debajo del nombre aparece "Sugerido: **Suavizante Vivere 900 ml**". Tocar "Usar este nombre": el nombre cambia y se puede seguir editando.
- [ ] E5. Poner un precio y **Guardar**. Mensaje verde "Producto creado.", el producto aparece en la lista, y en la pestaña **Marcas** está "Vivere".
- [ ] E6. En **Ventas → Nueva venta**, escribir **"suav"**: aparece "Suavizante Vivere 900 ml" con su precio. Venderlo.
- [ ] E7. Cargar otro producto llamado **"suavizante vivere 900 ml"** (en minúsculas). Al escribirlo, o al tocar Guardar, aparece el aviso amarillo **"Ya hay un producto que se llama…"** y el botón pasa a decir **"Guardar igual"**. Cerrar sin guardar.
- [ ] E8. Cargar un producto **sin marca** (por ejemplo "Lavandina suelta", con una categoría y un precio). Se guarda, y en la lista la columna Marca muestra "-".
- [ ] E9. Ponerle a un producto un código de barras, y a otro producto el **mismo código**: mensaje rojo "El código de barras … ya lo tiene otro producto".
- [ ] E10. **Editar** un producto (lápiz): el formulario se abre con sus datos cargados. Cambiar el precio y guardar.
- [ ] E11. **Desactivar** "Suavizante Vivere 900 ml". En Nueva venta, escribir "suav": ya no aparece. Activarlo de nuevo.
- [ ] E12. Filtrar la lista por **categoría** y por **marca**, y buscar por nombre: funcionan.
- [ ] E13. En ninguna pantalla aparecen las palabras "producto base", "presentación" ni "SKU".
- [ ] E14. Desactivar una marca en la pestaña Marcas. En Nuevo producto, escribir ese nombre de marca: el aviso dice que **ya existe pero está desactivada** (no que se va a crear una nueva). Después activarla de nuevo.

---

## Problemas encontrados

| Punto | Qué pasó |
|---|---|
| | |
