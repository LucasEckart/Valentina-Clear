# Fase 4 — Recorrido manual del entregable

Para el paso 2 de la checklist de cierre (`CLAUDE.md`). Se hace en la app levantada con Docker (http://localhost:8080).

**Preparación**

```bash
# desde WSL, en /mnt/c/dev/Valentina-Clear
docker compose up -d --build
```

1. Usar la cuenta del local (`local`) en una ventana normal (PC) y la dueña (`admin`) en una de **incógnito**, en el **modo celular** (F12, Ctrl+Shift+M, Responsive **360 × 780**, F5).
2. Crear un producto nuevo para el ejemplo, por ejemplo **"Detergente Magistral 750 ml"**, con precio. Recién creado, no tiene ningún movimiento de stock.

Marcar cada punto al comprobarlo.

---

## A. Sin contar (D-63)

- [x] A1. En **Productos**, la lista tiene una columna **Stock**. El producto nuevo dice **"Sin contar"**.
- [x] A2. El botón **Stock** del producto abre su pantalla: arriba dice **Hay: Sin contar** y **Mínimo: Sin mínimo**, con el aviso "Todavía no se contó…". El botón principal es **Contar**.

## B. Ingresar 10 y vender 3 (F-06), cuenta del local en la PC

- [x] B1. Tocar **Ingresó mercadería**, poner **10** y una nota ("compra"). Guardar: dice **"Ingreso cargado."** y **Hay: 10**. En movimientos: **Ingreso de mercadería**, +10, quedó 10, la cuenta `local`.
- [x] B2. En **Ventas**, **+ Nueva venta**, escribir el nombre del producto: el buscador muestra el precio y **"quedan 10"**.
- [x] B3. Agregarlo con cantidad **3** y confirmar. En la pantalla de stock del producto: **Hay: 7**, y el movimiento **Venta …**, -3, quedó 7.

## C. Anular y volver a confirmar

- [x] C1. Anular esa venta. En el stock del producto: **Hay: 10**, con el movimiento **Anuló la venta …**, +3.
- [x] C2. Volver a confirmarla: **Hay: 7**, con **Volvió a confirmar la venta …**, -3.
- [x] C3. La lista de movimientos muestra los pasos, lo más nuevo primero.

## D. Stock negativo: se avisa pero no se frena (D-62)

- [x] D1. Nueva venta del mismo producto con cantidad **8**: antes de confirmar, la línea dice en amarillo **"Hay 7: el stock va a quedar en -1"**, y **Confirmar venta** sigue habilitado.
- [x] D2. Confirmar: sin recargar la pantalla, aparece **"Venta confirmada."** y un aviso amarillo: **"Ojo: este producto quedó con stock negativo: … (queda -1)…"**.
- [x] D3. En el stock del producto, **Hay: -1** en rojo.
- [x] D4. Anular esa venta de 8 (vuelve a 7). Corregir con **Contar**: poner **7** y motivo **"Conteo"**. Queda **Hay: 7** y el movimiento **Conteo**.

## E. Stock mínimo y "Para reponer" (F-07), dueña en el celular

- [x] E1. En el stock del producto, **Poner mínimo**: **8**. Guardar. Arriba aparece **"Para reponer"**.
- [x] E2. El menú muestra **Para reponer** con un número. En **Ventas** (la pantalla de inicio) aparece arriba **"Hay N productos para reponer"** con **Ver**.
- [x] E3. **Ver** lleva a **Para reponer**: aparece el producto con **Hay 7** y **Mínimo 8**. Lo más urgente va primero.
- [x] E4. Tocar **Ingresó** en esa fila, poner **5** y guardar: vuelve a la lista y el producto **ya no aparece**. El número del menú baja (o desaparece).
- [x] E5. Ninguna de estas pantallas obliga a hacer zoom ni a desplazarse de costado.

## F. Historial (dueña)

- [x] F1. En **Historial**, filtro **Sobre qué: Stock (ingresos y conteos)**: aparecen **"Ingresó 10 de …"** (con Había: Sin contar, Quedó: 10, Motivo: compra), **"Ajustó el stock de … de 7 a 7"** e **"Ingresó 5 de …"**.
- [x] F2. Filtro **Ventas**: la venta de 8 tiene la línea **"Quedó en negativo: … (queda -1)"**. Las ventas no dejan un registro aparte por el stock.
- [x] F3. Filtro **Productos**: **"Cambió el stock mínimo de … de (vacío) a 8"**.
- [x] F4. Con la cuenta `local`, el historial sigue sin aparecer en el menú.

---

## Problemas encontrados

Ninguno.
