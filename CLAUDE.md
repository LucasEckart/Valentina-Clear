# Valentina Clear

Sistema de gestión para un **comercio minorista de artículos de limpieza**: un solo local, la dueña y una empleada.

## Cómo trabajar en este proyecto

- **Al arrancar cada sesión, leer [docs/estado.md](docs/estado.md)** (fase actual, avance y decisiones). Actualizarlo al cerrar cada fase.
- Hablar en español rioplatense.
- **Estamos en la etapa de especificación: no escribir código hasta que el usuario lo pida.**
- Mantener este archivo actualizado a medida que se decidan cosas (decisiones, respuestas, pendientes).
- La dueña no se lleva bien con los sistemas y usa sobre todo el celular: cada decisión de diseño se evalúa pensando en ella (ver "Criterios de diseño").

## Checklist de cierre de fase

Una fase no está cerrada hasta completar todos los pasos, en este orden:

1. [ ] `docker compose up` con los cuatro servicios sanos. **[A CONFIRMAR]** Hoy el compose tiene dos servicios (`db` y `app`), y `app` no tiene healthcheck.
2. [ ] Prueba manual del entregable visible de la fase (ver la tabla de la sección 8 de `docs/especificacion.md`).
3. [ ] Correr el revisor (subagente `revisor-spec`, en `.claude/agents/revisor-spec.md`) y resolver los hallazgos.
4. [ ] Volver a correr el revisor: tiene que dar **LISTA PARA CERRAR**.
5. [ ] Actualizar `docs/estado.md`: avance, fase actual, decisiones con su motivo y nota de sesión.
6. [ ] Respaldo de la carpeta.

## Stack

- ASP.NET Core MVC sobre .NET 10, con vistas Razor renderizadas en el servidor.
- EF Core 10 + Npgsql → PostgreSQL 17.
- ASP.NET Identity (roles hoy: Admin, Moderador, Usuario).
- Docker Compose: servicios `db` y `app`. Las claves de Data Protection van en el volumen `dpkeys`; las migraciones se aplican al arrancar (`MigrateAsync`).
- Fechas: se guardan en UTC (timestamptz) y se muestran en hora de Argentina con `Infrastructure/Fechas.cs`.

### Pendientes antes de producción (VPS)

- `UseForwardedHeaders` con `KnownNetworks`/`KnownProxies` vaciados (la app corre detrás de un proxy HTTPS).
- En `docker-compose.yml`: sacar el puerto 5432 público y atar la app a `127.0.0.1:8080` (Docker se saltea UFW).
- Contraseña del admin fija en `IdentitySeeder.cs` (`Admin123!`): pasarla a variable de entorno.
- Fijar la cultura `es-AR` (en Linux, los montos salen con formato invariante).
- Build pesado en un VPS chico: agregar swap o compilar la imagen afuera.

## Qué hace la app hoy

- Login y roles; cada usuario pertenece a un local (el admin no).
- Locales: alta, edición, activar/desactivar (solo el admin).
- Catálogo: Categoría → Producto base → SKU (marca + tamaño, por ejemplo "Lavandina Ayudín 1 L"), con código de barras opcional y precio de venta.
- Clientes: número, nombre, apellido, celular, email y notas.
- Ventas: número correlativo por local (atómico con `ON CONFLICT ... RETURNING`), cliente opcional, tipo (En local / Envío), un medio de pago (Efectivo, Transferencia, Débito, Crédito, QR), anulación (sin borrar), listado con filtros y KPIs. El precio se congela en cada `VentaItem`.
- **No tiene:** stock, costos, caja, usuario que hizo la venta, historial de cambios, reportes ni compras.
- Ojo: en la venta, el `PrecioUnitario` llega del formulario y se usa tal cual.

## Contexto de uso

- Un solo local, con una **PC** en el mostrador, donde se vende.
- Atiende **una empleada**, que se hace cargo del local.
- La **dueña** usa mucho más el **celular** que la PC.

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

La especificación completa, con las features F-01 a F-09, lo que queda fuera de alcance y las fases, está en @docs/especificacion.md.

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

## Próximos pasos

1. Cerrar las preguntas pendientes.
2. Definir el alcance de la primera versión: qué módulos nuevos entran (costos, stock por movimientos, historial/auditoría, usuario en la venta, adaptación a celular) y cuáles quedan para después.
3. Reglas de negocio: precios, costos, stock, anulaciones, historial.
4. Pantallas y flujos.
5. Cambios al modelo de datos y migraciones.
6. Ajustes para producción (ver "Pendientes antes de producción").
