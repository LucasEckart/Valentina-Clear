# Fase 0 — Recorrido manual del entregable

Para el paso 2 de la checklist de cierre (`CLAUDE.md`). Se hace en la app levantada con Docker.

**Preparación**

```bash
# desde WSL, en /mnt/c/dev/Valentina-Clear
docker compose up -d --build
```

Abrir http://localhost:8080 en el navegador. La dueña entra con `admin` / `Admin123!`.

Marcar cada punto al comprobarlo. Si algo falla, anotarlo al final.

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

Para vender hace falta al menos una presentación con precio. Si no hay ninguna, cargarla primero (ver C1 a C4).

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
- [ ] C4. Pestaña **Productos base**: crear uno en la categoría de C1, editarlo y desactivarlo y activarlo.
- [ ] C5. Pestaña **Presentaciones**: crear una (producto, marca, tamaño 1 L, precio), editar el precio, desactivar y activar. En la pantalla no aparece la palabra "SKU".
- [ ] C6. En ninguna pestaña (Categorías, Marcas, Productos base, Presentaciones), ni en Clientes, aparece un botón para **eliminar**: solo Editar y Activar/Desactivar. (Regla "nunca se borra nada".)
- [ ] C7. Los filtros y la búsqueda de cada pestaña funcionan, y el paginado también si hay más de 10 elementos.

Clientes:

- [ ] C8. Crear un cliente (nombre, apellido, celular). Aparece en la tabla.
- [ ] C9. Editarlo, desactivarlo y activarlo. Buscarlo por nombre.
- [ ] C10. Como `admin` también se pueden crear clientes. (Antes daba error porque la dueña no tenía local.)

Ventas:

- [ ] C11. Los filtros por fecha y por texto funcionan.
- [ ] C12. Los KPIs del día (ventas, total y ticket promedio) reflejan las ventas confirmadas de hoy.

## D. Tests

- [ ] D1. Con el compose levantado, desde la raíz del repo en Windows: `dotnet test Valentina-Clear.Tests`. La salida termina en **"Correctas! - Con error: 0"** (20 tests).

---

## Problemas encontrados

| Punto | Qué pasó |
|---|---|
| | |
