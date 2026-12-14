# Fase 2 — Recorrido manual del entregable

Para el paso 2 de la checklist de cierre (`CLAUDE.md`). Se hace en la app levantada con Docker.

**Preparación**

```bash
# desde WSL, en /mnt/c/dev/Valentina-Clear
docker compose up -d --build
```

1. Si no existe, crear desde **Usuarios** (como `admin`) una cuenta con perfil **Local**, por ejemplo `local`.
2. Usar dos ventanas: una normal para la cuenta del local (PC) y una de **incógnito** para la dueña, en el **modo celular** (F12, Ctrl+Shift+M, Responsive **360 × 780**, F5).

Marcar cada punto al comprobarlo.

> **14/12/2026:** el usuario recorrió las secciones A a C y dio **todo bien**. Quedaron aprobadas así dos cosas que marcó el revisor: el filtro "Anulaciones" también trae los "Volvió a confirmar", y anular o desactivar no muestran un antes y un después aparte (lo dice la frase).
> Además, se midió con Chrome sin ventana, a 360 px, que el historial no se desplaza de costado (sin filtros, filtrado por "Sobre qué" y por "Acción").

---

## A. La cuenta del local hace tres cosas (PC, ventana normal)

Entrar como `local`.

- [x] A1. El menú **no** muestra **Historial** (ni Usuarios).
- [x] A2. Escribir a mano `http://localhost:8080/Historial/Index`: aparece **"Acceso denegado"**.
- [x] A3. En **Productos**, editar un producto y cambiarle el precio (anotar el precio anterior y el nuevo).
- [x] A4. En **Ventas**, hacer una venta y después **anularla**.
- [x] A5. En **Clientes**, editar un cliente: cambiarle el celular.

## B. La dueña lo ve en el historial (celular, ventana de incógnito)

Entrar como `admin`.

- [x] B1. El menú muestra **Historial**. Al abrirlo, lo más nuevo está arriba y cada movimiento es una tarjeta: arriba qué pasó, debajo **Cuándo** y **Cuenta**.
- [x] B2. Está **"Cambió el precio de … de $… a $…"**, con la hora y la cuenta `local`.
- [x] B3. Está **"Anuló la venta …"**, con la cuenta `local`, y debajo **"Confirmó la venta … por $…"**, con el medio de pago y los productos.
- [x] B4. Está **"Cambió el celular de …"** (o "Cambió el cliente …", con cada campo de antes → después), con la cuenta `local`.
- [x] B5. Filtrar por **Cuenta: local**: solo aparecen sus movimientos. Filtrar por **Sobre qué: Productos**: solo los de productos. Filtrar por **Acción: Anulaciones**: solo la venta anulada. **Limpiar** vuelve a mostrar todo.
- [x] B6. Filtrar **Desde** y **Hasta** con la fecha de hoy: aparecen los de hoy.
- [x] B7. En ningún momento hace falta hacer zoom ni desplazarse de costado.

## C. Otros registros

- [x] C1. Como `admin`, en **Usuarios**, cambiarle la contraseña a `local`. En el historial aparece **"Cambió la contraseña de la cuenta local"**, sin mostrar la contraseña.
- [x] C2. Desactivar y volver a activar un producto: aparecen **"Desactivó el producto …"** y **"Activó el producto …"**.
- [x] C3. Entrar y salir del sistema **no** agrega movimientos.
- [x] C4. En la PC (sin modo celular), el historial se ve como tabla: Cuándo, Cuenta, Qué pasó.

---

## Problemas encontrados

Ninguno.
