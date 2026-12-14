# Fase 3 — Recorrido manual del entregable

Para el paso 2 de la checklist de cierre (`CLAUDE.md`). Se hace en la app levantada con Docker.

**Preparación**

```bash
# desde WSL, en /mnt/c/dev/Valentina-Clear
docker compose up -d --build
```

1. Usar la cuenta del local (`local`) en una ventana normal (PC) y la dueña (`admin`) en una de **incógnito**, en el **modo celular** (F12, Ctrl+Shift+M, Responsive **360 × 780**, F5).
2. Para el ejemplo hace falta un producto de **$1.200**, por ejemplo "Lavandina Ayudín 1 L". Si no existe, crearlo.

Marcar cada punto al comprobarlo.

> **14/12/2026:** el usuario recorrió todas las secciones (A a F) en pantalla y dio **todo ok**.
> Además, se midió con Chrome sin ventana, a 360 px, que Productos, la ventana de Precio, Ventas, el detalle de la venta y Ganancia no se desplazan de costado.

---

## A. Costo del producto (F-04), cuenta del local en la PC

- [x] A1. En **Productos**, arriba de la lista aparece un aviso amarillo: **"N productos no tienen costo cargado"**, con **Ver cuáles**. Al tocarlo, quedan solo los que no tienen costo. **Ver todos** vuelve a la lista completa.
- [x] A2. La lista tiene columnas **Costo**, **Precio** y **Diferencia**. Los que no tienen costo muestran **"Sin costo"** y la diferencia vacía.
- [x] A3. Editar un producto: el formulario tiene **Costo**, al lado del precio. Si se escriben los dos, abajo dice **"Deja $… por unidad"**. Si el costo es mayor que el precio, dice en rojo **"Se vende a pérdida…"**.
- [x] A4. Poner un costo negativo y guardar: aparece un mensaje y no se guarda.
- [x] A5. Un producto con costo **0** muestra **$0,00**, no "Sin costo".

## B. Cambio rápido de precio (F-08)

- [x] B1. En la lista, el botón **Precio** del producto de $1.200 abre una ventana chica con **Precio de venta** y **Costo**. Cargar costo **800**: abajo dice **"Deja $400,00 por unidad"**. Guardar.
- [x] B2. Vuelve a la misma lista, con los mismos filtros, y dice **"Precio actualizado."**. El producto muestra costo $800,00, precio $1.200,00 y diferencia $400,00.

## C. Vender cobrando distinto (F-08 y F-05)

- [x] C1. En **Ventas**, agregar el producto con cantidad **2**, cambiarle el precio a **$1.000** y confirmar. (Si se agrega el mismo producto dos veces, la pantalla lo junta en una línea; el caso de dos precios distintos para el mismo producto lo rechaza el sistema y lo controla un test.)
- [x] C2. Abrir el **detalle** de esa venta: el precio dice **$1.000,00** y debajo **"Vale $1.200,00"**. La columna **Ganancia** muestra **$400,00** (2 × ($1.000 − $800)), y arriba **Ganancia $400,00**.
- [x] C3. Hacer otra venta de **2** unidades al precio normal ($1.200): su detalle muestra **Ganancia $800,00**.
- [x] C4. En **Productos**, el producto sigue valiendo **$1.200,00**.

## D. Los números de Ventas

- [x] D1. Arriba de Ventas dice **Hoy** y hay cuatro números: **Ventas**, **Total vendido**, **Promedio por venta** y **Ganancia**. Ya no dice "Ticket promedio".
- [x] D2. Filtrar **Desde** ayer **Hasta** hoy y tocar Filtrar: el título cambia a **"Del … al …"** y los números se recalculan sin recargar la página.
- [x] D3. Si se vendió algo sin costo, debajo de la ganancia dice **"N productos vendidos sin costo no se cuentan"**.

## E. Pantalla Ganancia (F-05), dueña en el celular

- [x] E1. El menú muestra **Ganancia** (también con la cuenta del local). Abre en **Este mes**.
- [x] E2. Aparece el producto con su **Total vendido**, **Costo** y **Ganancia** ($1.200,00 = $400 + $800), de mayor a menor. Los productos sin costo van al final con **"Sin costo"**.
- [x] E3. **Hoy**, **Esta semana** y **Desde / Hasta** cambian el período y el título.
- [x] E4. No hace falta hacer zoom ni desplazarse de costado.

## F. Anular y el historial

- [x] F1. Anular la venta cobrada a $1.000: en Ventas, la ganancia de hoy baja **$400** sin recargar, y en **Ganancia** el producto queda con **$800,00**. El detalle de la venta anulada dice **"Venta anulada: no suma en los totales."**
- [x] F2. Como `admin`, en **Historial**: **"Cambió el costo de … de (vacío) a $800,00"** con la cuenta `local`, y en la venta, **Cobró distinto: … a $1.000,00 (vale $1.200,00)**.

---

## Problemas encontrados

Ninguno.
