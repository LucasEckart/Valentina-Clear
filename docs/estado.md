# Estado del proyecto

> **Leer este archivo al arrancar cada sesión, antes de hacer cualquier otra cosa.**
> **Actualizarlo al cerrar cada fase:** la tabla de avance, la fase actual, las decisiones nuevas con su motivo y una nota de sesión.
> La especificación está en [especificacion.md](especificacion.md). Este archivo registra *dónde estamos* y *por qué se decidió lo que se decidió*.

---

## Fase actual

**Ninguna fase iniciada.** La especificación tiene el plan por fases definitivo (sección 8).

Próximo paso: arrancar la **fase 0, por la reorganización del código**. Antes conviene resolver los dos [A CONFIRMAR] de la checklist de cierre en `CLAUDE.md` (cuántos servicios y qué revisor).

---

## Avance por fase

| Fase | Features | Estado | Entregable mostrado | Cerrada |
|---|---|---|---|---|
| 0 — Puesta al día | F-01, F-02, F-10 (+ reorganización y tests) | Pendiente | — | — |
| 1 — Celular | F-09 | Pendiente | — | — |
| 2 — Historial | F-03 | Pendiente | — | — |
| 3 — Costos, precios y ganancia | F-04, F-08, F-05 | Pendiente | — | — |
| 4 — Stock de envasados y reposición | F-06 (envasados), F-07 | Pendiente (para arrancar necesita el pendiente 8 de la dueña) | — | — |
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

---

## Notas de sesión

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
