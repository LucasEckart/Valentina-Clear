# Fase 1 — Recorrido manual del entregable

Para el paso 2 de la checklist de cierre (`CLAUDE.md`). Se hace en la app levantada con Docker, en el **modo celular del navegador**.

**Preparación**

```bash
# desde WSL, en /mnt/c/dev/Valentina-Clear
docker compose up -d --build
```

1. Abrir http://localhost:8080 en Chrome o Edge.
2. Abrir las herramientas de desarrollo (**F12**) y activar el modo dispositivo (**Ctrl+Shift+M**).
3. Arriba, en "Dimensiones", elegir **Responsive** y escribir **360 × 780**.
4. Recargar la página (**F5**) con el modo celular ya activado.

En todo el recorrido vale la misma regla: **nunca hace falta hacer zoom ni desplazarse de costado**. Si en algún momento aparece una barra de desplazamiento horizontal o algo queda cortado a la derecha, anotarlo al final.

Marcar cada punto al comprobarlo.

> **14/12/2026:** el usuario recorrió las secciones A a F a 360 px y dio **todo bien**. Además, se midió con Chrome sin ventana, a 360 px, que ninguna pantalla (16 vistas, ventanas incluidas) se desplaza de costado.
> Después del recorrido, por los hallazgos del revisor, se agrandaron a 44 px el botón ☰ y los números de página, y el precio de la venta acepta también punto decimal ("1499.50"), además de "1.499,50".

---

## A. Entrar y moverse

- [x] A1. El login entra completo en la pantalla, sin cortarse. Los rótulos dicen **"Usuario o Email"** y **"Contraseña"**.
- [x] A2. Entrar como `admin`. Arriba se ven el botón ☰, el título de la pantalla, el ícono de la cuenta y **Salir**.
- [x] A3. Tocar ☰: se abre el menú. Tocar afuera del menú: se cierra.
- [x] A4. Desde el menú, ir a cada pantalla (Ventas, Clientes, Productos, Usuarios).

## B. Hacer una venta (entregable)

- [x] B1. En **Ventas**, el botón **+ Nueva venta** ocupa todo el ancho. Las ventas se ven como **tarjetas**: arriba "Venta #…", después fecha, total, tipo, pago, cliente, quién vendió y estado, y abajo los botones **Ver** y **Anular** (o **Reactivar**).
- [x] B2. Los montos se ven en formato argentino: **$2.500,00** (punto para los miles, coma para los decimales). También en los cuadros de arriba (total del día, ticket promedio).
- [x] B3. Tocar **+ Nueva venta**: la ventana ocupa toda la pantalla. Arriba está **Buscar producto**; abajo, fijos, el **Total** y los botones **Cancelar** y **Confirmar venta**.
- [x] B4. Buscar un producto, elegirlo y tocar **+**. El producto aparece como tarjeta, con la cantidad, el precio, el subtotal y el botón **Quitar**.
- [x] B5. Cambiar la cantidad a 2: el subtotal y el total de abajo se actualizan.
- [x] B6. Tocar el lápiz del precio, escribir otro precio y tocar ✓: el precio cambia y el total se actualiza.
- [x] B7. Bajar: están **Tipo de venta**, **Medio de pago**, **Cliente** y la **Nota**. Elegir un medio de pago.
- [x] B8. Tocar **Confirmar venta**. La venta aparece primera en el listado.
- [x] B9. Tocar **Ver** en esa venta: el detalle ocupa toda la pantalla. Se leen tipo, pago, estado, cliente, quién vendió y el total, y cada producto como tarjeta. **Cerrar** está abajo.
- [x] B10. Tocar **Anular** y después **Reactivar**: los dos funcionan desde la tarjeta.

## C. Editar un producto (entregable)

- [x] C1. En **Productos**, arriba está **+ Nuevo producto** a todo el ancho y, debajo, **Nueva categoría** y **Nueva marca**.
- [x] C2. Los tres números (productos activos, categorías y marcas) entran en una sola fila.
- [x] C3. Las pestañas **Productos, Categorías y Marcas** entran en una sola línea.
- [x] C4. Cada producto es una tarjeta: nombre y categoría arriba; marca, tamaño, código, precio (con formato **$1.300,00**) y estado; abajo, **Editar** y **Desactivar** (o **Activar**), del mismo ancho.
- [x] C5. Tocar **Editar** en un producto: la ventana ocupa toda la pantalla y **Guardar** queda fijo abajo.
- [x] C6. Cambiar el precio a **1499,50** (o 1499.50, según cómo lo deje escribir el teclado) y guardar. En la tarjeta se ve **$1.499,50**, no $149.950,00 ni $1.499,5.
- [x] C7. Crear un producto con tamaño **0,5 L**: en la tarjeta se ve "0,5 L".
- [x] C8. Pestañas **Categorías** y **Marcas**: también son tarjetas con **Editar** y **Desactivar**.
- [x] C9. Filtrar por categoría y por marca: los filtros quedan uno debajo del otro y funcionan.

## D. Buscar un cliente (entregable)

- [x] D1. En **Clientes**, **+ Nuevo cliente** ocupa todo el ancho; **Filtrar** y **Limpiar filtros** quedan lado a lado.
- [x] D2. Escribir parte del nombre y tocar **Filtrar**: aparecen como tarjetas (nombre arriba, código, celular, email y estado; abajo **Editar** y **Desactivar**).
- [x] D3. Tocar **Editar**: la ventana ocupa toda la pantalla. Cambiar el celular y guardar.

## E. Administrar un usuario (entregable)

- [x] E1. En **Usuarios**, **+ Nuevo usuario** ocupa todo el ancho. Cada usuario es una tarjeta con perfil, último ingreso y estado, y abajo **Editar** y **Desactivar**.
- [x] E2. Crear un usuario de prueba: la ventana ocupa toda la pantalla.
- [x] E3. **Desactivar** el usuario de prueba y volver a **activarlo** desde la tarjeta.

## F. Que la PC siga igual

Salir del modo celular (**Ctrl+Shift+M**) y recargar.

- [x] F1. Ventas, Productos, Clientes y Usuarios se ven como tablas, igual que antes.
- [x] F2. La ventana de **Nueva venta** tiene el diseño de siempre: tipo, pago y cliente arriba; la grilla de ítems; el total y **Confirmar venta** abajo.
- [x] F3. Los montos se ven con formato argentino también en la PC (**$1.300,00**).

---

## Problemas encontrados

Ninguno.
