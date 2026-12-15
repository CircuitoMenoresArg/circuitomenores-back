# Plan de Hitos y Seguimiento — Circuito de Menores de Pádel

Documento guía paso a paso para llevar la plataforma **Circuito de Menores de Pádel** desde la base actual hasta producción en un torneo real y su evolución V2.

- **Repositorios:**
  - **Backend (.NET 8 + Clean Architecture + PostgreSQL 16):** `c:\Users\Brian\Desktop\circuitomenores-back` (`CircuitoMenoresArg/circuitomenores-back`)
  - **Frontend (React + Vite + TypeScript + Tailwind v4):** `c:\Users\Brian\Desktop\circuitomenores-front` (`CircuitoMenoresArg/circuitomenores-front`)
- **Documentos de control obligatorios:**
  - Backend: `circuitomenores-back/notas/reglas-y-especificacion.md`
  - Frontend: `circuitomenores-front/notas/reglas-y-diseno.md` *(completar antes de arrancar las pantallas del Hito 3)*

---

## 1. Tablero General de Progreso

| Hito | Nombre | Repositorio(s) | Rama sugerida | Estado actual |
| :--- | :--- | :--- | :--- | :--- |
| **Hito 0** | Cimientos, Arquitectura Limpia, Docker y CI | Back + Front | `main` / `develop` | ✅ Completado |
| **Hito 1** | Base de Datos Completa + Auth JWT y Roles | Back | `feat/modelo-datos-y-auth` | ✅ Mergeado en `develop` *(pendiente PR `develop → main` si querés sellarlo en estable)* |
| **Hito 2** | Motor Deportivo (`Domain/Services`) | Back | `feat/motor-deportivo` | ✅ Mergeado en `develop` *(PR #4)* |
| **Hito 3** | Gestión Pre-Torneo y Finanzas | Back + Front | `feat/etapas-inscripciones-finanzas` / `feat/paneles-gestion` | ✅ Completado *(Back + Front)* |
| **Hito 4** | Operación del Sábado (Zonas, Horarios y Planillero) | Back + Front | `feat/zonas-y-planillero` | ✅ Completado *(Back + Front)* |
| **Hito 5** | Llaves del Domingo y Vista Pública en Vivo | Back + Front | `feat/llaves-y-vista-publica` | ✅ Completado *(Back + Front)* |
| **Hito 6** | Pulido Pre-Producción, Seguridad y UX Pública | Back + Front | `feat/pulido-preproduccion` | ⬜ Pendiente |
| **Hito 7** | Utilidades de Torneo, PWA y Refactor de Mantenibilidad | Front | `feat/utilidades-pwa-refactor` | ⬜ Pendiente |
| **Hito 8** | Evolución Deportiva: Ranking Anual, Auditoría y Canchas | Back + Front | `feat/ranking-auditoria-canchas` | ⬜ Pendiente |
| **Hito 9** | Extras V2 (Respaldo, Difusión y Monetización) | Back + Front | Varias `feat/*` | ⬜ Backlog V2 |
| **Hito 10** | Deploy a Producción y Simulacro Real | Infra / Back / Front | `chore/config-produccion` | ⬜ Pendiente |

---

## 2. Flujo de Trabajo Obligatorio (Git Flow)

Para **cada tarea** respetamos siempre este circuito:

1. **Partir de `develop` actualizada:**
   - `git checkout develop`
   - `git pull origin develop`
   - `git checkout -b feat/<nombre-tarea>`
2. **Revisar las reglas antes de codear:**
   - En Backend, validar todo contra `notas/reglas-y-especificacion.md`.
   - En Frontend, validar diseño y componentes contra `notas/reglas-y-diseno.md`.
3. **Tests y compilación local antes de subir:**
   - Todo PR debe incluir tests unitarios y/o de integración (incluyendo casos de borde y de seguridad).
4. **Abrir PR hacia `develop` (NO a `main`):**
   - En GitHub, elegir **`base: develop ← compare: feat/<nombre-tarea>`**.
   - Esperar que pasen los checks (`backend-ci` / `frontend-ci`) y mergear.
5. **Cerrar el Hito hacia `main`:**
   - Cuando se termina y prueba un **Hito completo** en `develop`, abrir un Pull Request **`base: main ← compare: develop`**.

---

## 3. Detalle Completo por Hito

### Hito 0 — Cimientos, Arquitectura Limpia, Docker y CI *(✅ Completado)*
- **Objetivo:** Tener los dos repositorios separados listos para trabajar como un equipo profesional, con entorno reproducible en Docker y CI bloqueando merges rotos.
- **Lo construido:**
  - Backend en `.NET 8` con capas en raíz (`API/`, `Application/`, `Domain/`, `Infrastructure/`, `Tests/`), `global.json` (`8.0.428`), `Dockerfile`, `docker-compose.yml` (PostgreSQL 16 + API), seed de las 11 categorías oficiales y CI (`backend-ci` contra Postgres real).
  - Frontend en `React + Vite + TypeScript + Tailwind v4 + Vitest`, `Dockerfile` + `nginx.conf`, `docker-compose.yml` y CI (`frontend-ci`).
  - Rama `develop` creada en ambos repositorios, plantilla de PR en Backend y archivo maestro `notas/reglas-y-especificacion.md`.

---

### Hito 1 — Base de Datos Completa + Auth JWT y Roles *(✅ Mergeado en `develop` de Back)*
- **Objetivo:** Materializar el modelo relacional completo del torneo en PostgreSQL y blindar la seguridad (autenticación, contraseñas hasheadas y permisos por rol/etapa) antes de crear endpoints de negocio.
- **Lo construido en `develop` (`PR #3` / `feat/modelo-datos-y-auth`):**
  - Entidades completas en `Domain/Entities/`: `Usuario`, `Escuelita`, `Etapa`, `Categoria`, `EtapaCategoria`, `EtapaSede`, `EtapaSedeJornada`, `Jugador`, `Pareja`, `PagoEscuelita`, `Zona`, `Partido`, `SetPartido`, más `InscripcionJugadorEtapa` para garantizar la unicidad de jugador por etapa.
  - Configuraciones EF Core, índices únicos y migración en `Infrastructure/Data/Migrations/`.
  - Seed inicial de `SuperAdmin` en `DatabaseSeeder`.
  - `AuthController` con login JWT, hash seguro de contraseñas y validación de roles/permisos (`SuperAdmin`, `Profesor`, `Organizador` dinámico por `Etapa.OrganizadorId`).
- **Acción recomendada antes de arrancar Hito 2:**
  - Si querés dejar este hito cerrado en la rama estable, abrí un PR **`develop → main`** en `circuitomenores-back`.

---

### Hito 2 — Motor Deportivo en `Domain/Services` *(✅ Mergeado en `develop` — Solo Backend)*
- **Rama sugerida:** `feat/motor-deportivo` (desde `develop` en `circuitomenores-back`)
- **Objetivo:** Implementar y blindar con pruebas unitarias toda la lógica matemática y deportiva que hoy se hace a mano en Excel, **sin depender de base de datos ni de HTTP**. Si el motor está 100% probado acá, los endpoints y pantallas de los hitos siguientes se vuelven simples y seguros.
- **Tareas a realizar:**
  - [x] **1. Validador de marcadores y resolución de partidos:**
    - **Escuelita (`D5` a `D1`):** validar al mejor de 3 sets; Sets 1 y 2 a 4 games (`4-0`, `4-1`, `4-2`; empate `3-3` obliga Tiebreak a 7 con diferencia de 2 cerrando `4-3`); Set 3 (si empatan 1-1) obliga **SuperTiebreak a 10 con diferencia de 2** (computa como 1 set ganado y `1-0` en games para la tabla).
    - **Competencia (`E` a `A`):** validar al mejor de 3 sets normales a 6 games (`6-0`..`6-4`, `7-5`; empate `6-6` obliga Tiebreak a 7 con diferencia de 2 cerrando `7-6`).
    - **Consistencia de sets:** no permitir 3er set si una pareja ya ganó `2-0`.
    - **Estados especiales:** soportar `Walkover` (victoria directa `2-0` en sets con marcador administrativo uniforme) y `Retiro` (pareja ganadora obligatoria conservando los games válidos jugados).
  - [x] **2. Calculador de tabla de posiciones de Zona y Desempates:**
    - Recalcular tabla completa a partir de los partidos finalizados/W.O./Retiro de una zona.
    - Ordenar aplicando **estrictamente** los 6 criterios:
      1. Partidos ganados
      2. Diferencia de Sets (`SF - SC`)
      3. Diferencia de Games (`GF - GC`)
      4. Partido directo entre empatados (o minitabla si son 3+ parejas que se cruzaron)
      5. Mayor cantidad de Games a favor (`GF`)
      6. Desempate manual del Organizador *(marca bandera/orden explícito si persiste empate absoluto)*.
  - [x] **3. Algoritmo de grillado horario automático:**
    - Distribuir partidos dentro de las jornadas (`EtapaSedeJornada`) en bloques de `40 min` (configurable).
    - Respetar cantidad de canchas simultáneas (cero superposición de cancha/horario).
    - Saltar la franja del **break de almuerzo** (`HoraInicioBreak` a `HoraFinBreak`).
    - Asegurar descanso mínimo (al menos 1 turno libre entre partidos consecutivos de una misma pareja cuando la agenda lo permita).
  - [x] **4. Motor de llaves híbridas y Promoción de Categoría:**
    - Plantillas prearmadas según cantidad de zonas/clasificados (Escuelita: clasifican todos hasta `Dieciseisavos`/32 con Byes; Competencia: top 2 sin promociones).
    - Resolución automática de etiquetas (`[1° Zona A]`, `[2° Zona B]`, `[Mejor 1°]`) al completarse la zona.
    - Propagación automática de ganadores hacia `PartidoSiguienteId` (`SlotSiguiente: 1 | 2`) y **recálculo/reubicación automática** si se corrige un resultado previo (validando qué pasa si rondas posteriores ya tienen resultado).
    - **Promoción del sábado al domingo:** lógica para mover una pareja clasificada de Escuelita a la llave de una categoría superior sin alterar los resultados de su zona del sábado, ajustando un cupo menos en la llave origen y uno más en la destino.
- **Tests obligatorios (`Tests/Domain/`):**
  - [x] Casos válidos e inválidos de marcadores Escuelita, Competencia, W.O. y Retiro.
  - [x] Empates dobles, triples circulares (`A>B>C>A`) y aplicación de cada uno de los 6 niveles de desempate.
  - [x] Grillado respetando break, canchas y descanso entre turnos de una misma pareja.
  - [x] Generación de llaves con byes, corrección retroactiva de resultado y promoción de pareja entre categorías.
- **Criterio de terminado:** `dotnet test` pasa al 100% con toda la batería del motor deportivo en verde; PR aprobado y mergeado a `develop` (y opcionalmente `develop → main`).

---

### Hito 3 — Gestión Pre-Torneo y Finanzas *(✅ Completado)*
- **Ramas sugeridas:**
  - Backend: `feat/etapas-inscripciones-finanzas` (desde `develop`)
  - Frontend: `feat/paneles-gestion` (desde `develop`)
- **Objetivo:** Que el `SuperAdmin`, el `Organizador` y los `Profesores` puedan preparar todo un torneo de lunes a viernes y llevar la caja exacta por escuelita sin tocar una sola planilla de Excel.
- **Paso previo obligatorio (Frontend):**
  - [x] Definir en `circuitomenores-front/notas/reglas-y-diseno.md`: paleta de colores, tipografía, espaciados, layout Mobile-First, navegación por roles y manejo de errores/formularios.
- **Tareas Backend (`API/`, `Application/`, `Infrastructure/`, `Tests/`):**
  - [x] **Etapas (`SuperAdmin` y `Organizador`):** crear etapa, asignar `OrganizadorId`, configurar `PrecioEscuelita` y `PrecioCompetencia`, transiciones de estado (`Borrador → InscripcionAbierta → InscripcionCerrada → EnCurso → Finalizada`) y toggle `Publicada` exclusivo de `SuperAdmin`.
  - [x] **Sedes y Jornadas (`Organizador` dueño de la etapa):** alta/edición de `EtapaSede` (generación/rotación de `PinPlanillero` devolviendo el PIN en texto plano una única vez al crear/rotar y guardando solo `PinPlanilleroHash`) + `EtapaSedeJornada` (Sábado Zonas / Domingo Llaves, fecha, canchas, hora inicio, break).
  - [x] **Escuelitas y Padrón de Jugadores:** CRUD de `Escuelita` y `Jugador` (validando que `Dni`/`FechaNacimiento` nunca salgan en endpoints públicos).
  - [x] **Inscripción de Parejas (`Profesor` / `Organizador`):**
    - Permitir inscribir pareja propia o **mixta** (asociando alumno de otra escuelita) con seguimiento visible para ambos profesores.
    - Bloquear `Jugador1Id == Jugador2Id` y garantizar unicidad `Etapa + Jugador` vía `InscripcionJugadorEtapa` (evita duplicados si ambos profes cargan la misma pareja o si quieren anotar un chico en 2 categorías).
    - Guardar snapshot histórico en `Pareja` (`EscuelitaJugador1Id`, `EscuelitaJugador2Id`, `PrecioJugador1`, `PrecioJugador2`).
  - [x] **Liquidación y Pagos (`PagoEscuelita`):**
    - Endpoint de estado de cuenta por escuelita: total calculado automáticamente por alumnos propios inscriptos (sin importar si jugaron en parejas mixtas), total pagado y saldo pendiente.
    - Registro de pagos totales, parciales y **mixtos** (`Efectivo` y/o `Transferencia`) por parte del `Organizador` de esa etapa, más resumen total recaudado de la etapa.
- **Tareas Frontend (`circuitomenores-front`):**
  - [x] Cliente HTTP con manejo de JWT, interceptor de sesión expirada y rutas protegidas por rol.
  - [x] Pantalla de **Login** (`Usuario` / `Password`).
  - [x] **Panel `SuperAdmin`:** alta de etapas, asignación de organizador y control de publicación (`Publicada`).
  - [x] **Panel `Profesor`:** gestión de alumnos de su escuelita, inscripción de parejas (propias y mixtas), vista de estado de cuenta (lo que debe abonar) y seguimiento de sus parejas.
  - [x] **Panel `Organizador`:** configuración de precios, sedes, jornadas Sábado/Domingo, rotación de PIN de planillero y **Módulo de Caja** por escuelita con carga de pagos mixtos.
- **Tests obligatorios:**
  - [x] Integración en Back: ownership por `Etapa.OrganizadorId` (un organizador de Etapa A recibe `403` en Etapa B), unicidad de jugador por etapa (`409 Conflict`), snapshot financiero inmune a cambios futuros de `Jugador.EscuelitaId`, cálculo exacto de pagos mixtos.
  - [x] Frontend: tests con Vitest/Testing Library de login, formularios de inscripción y resumen financiero.
- **Criterio de terminado:** Podés crear una etapa desde la web, inscribir parejas mixtas con 2 profesores distintos, verificar que bloquea duplicados y registrar un pago mixto (`$200.000` transferencia + `$100.000` efectivo) como organizador; ambos PRs mergeados a `develop` y cierre de Hito a `main`.

---

### Hito 4 — Operación del Sábado: Zonas, Horarios y Planillero *(Back + Front)*
- **Ramas sugeridas:** `feat/zonas-y-planillero` (desde `develop` en Back y Front)
- **Objetivo:** Correr el sábado completo de zonas en vivo desde los celulares de los planilleros en cada complejo, eliminando las planillas impresas/fotos por WhatsApp y el cálculo manual de clasificados.
- **Tareas Backend:**
  - [x] **Armado y edición de zonas (`Organizador`):** generar zonas automáticamente por `EtapaCategoria`, permitir mover parejas manualmente entre zonas antes de iniciar y disparar el algoritmo de grillado horario por `EtapaSedeJornada`.
  - [x] **Auth del Planillero:** endpoint `POST /api/auth/planillero` que recibe `(EtapaSedeId, Pin)`, verifica contra `PinPlanilleroHash` con **Rate Limiting** anti fuerza bruta, y emite token acotado únicamente a esa `EtapaSedeId` y `EtapaId`.
  - [x] **Carga de resultados del Planillero:** endpoint para cargar marcadores de sets, `Walkover` o `Retiro` validando en servidor:
    1. El partido pertenece a su `EtapaSedeId`.
    2. La `EtapaSedeJornada` y la `Zona` están abiertas (`Cerrada == false`).
    3. No es un partido de llave con jornada/zona cerrada.
  - [x] **Recálculo atómico y concurrencia:** ejecutar carga de resultado + recálculo de tabla de posiciones dentro de una **transacción** con control de concurrencia optimista (`xmin` / `RowVersion`).
  - [x] **Cierre de zona / jornada (`Organizador`):** cerrar zona del sábado (con desempate manual opcional si hubiera empate absoluto), bloqueando desde ese momento al planillero y habilitando solo correcciones del organizador.
- **Tareas Frontend:**
  - [x] **Vista `Organizador` de Sábado:** generador de zonas, editor de horarios (por categoría/bloque y sin número de cancha fijo), visualización de tablas de posiciones en tiempo real y botón de cierre de zona/jornada (con soporte de desempate manual si aplica).
  - [x] **Vista móvil `Planillero`:** acceso directo por URL/QR/WhatsApp de sede + teclado numérico para PIN, listado limpio filtrado por categoría/estado, modal rápido para cargar los 3 sets (o W.O. / Retiro) con confirmación clara y estado de bloqueo cuando el organizador cierra la jornada.
- **Tests obligatorios:**
  - [x] Rate limiting en login de PIN, rechazo `403` si un planillero intenta tocar un partido de otro complejo o de una zona/jornada cerrada, verificación transaccional del recálculo de posiciones.
  - [x] Tests de UI para carga de partido normal, tiebreak, supertiebreak y W.O.
- **Criterio de terminado:** Simulación completa del sábado desde celular (login por PIN, carga de partidos de zona, recálculo automático de posiciones, bloqueo al cerrar); PRs mergeados a `develop` y cierre de Hito a `main`.

---

### Hito 5 — Llaves del Domingo y Vista Pública en Tiempo Real *(Back + Front)*
- **Ramas sugeridas:** `feat/llaves-y-vista-publica` (desde `develop` en Back y Front)
- **Objetivo:** Publicar llaves al instante el sábado a la tarde/noche (sin trasnochar armando Excels) y soportar cientos de padres consultando en vivo el domingo sin sobrecargar la base de datos.
- **Tareas Backend:**
  - [x] **Llaves híbridas y promoción (`Organizador`):**
    - Sugerir llave por plantilla según zonas, permitir reasignar etiquetas/posiciones manualmente y programar horarios/canchas del domingo.
    - Endpoint para **promover una pareja del sábado a la llave de una categoría superior** (ajustando ambas llaves sin romper las zonas del sábado).
    - Carga/corrección de resultados de llave con propagación y recálculo automático por `PartidoSiguienteId`.
  - [x] **Tiempo real con `SignalR`:** Hub agrupado por `EtapaCategoriaId` que notifica actualización de tabla de zona, horario o cuadro de llave al guardar resultados.
  - [x] **Endpoints públicos con `IMemoryCache`:**
    - Rutas `/api/public/*` disponibles únicamente cuando `Etapa.Publicada == true` (si `false`, no mostrar información del torneo no habilitado).
    - Buscador por jugador, escuelita o categoría; consulta de zonas, tablas, cronograma y llaves.
    - Cacheo en memoria (`IMemoryCache`) con **invalidación explícita** ante cualquier carga/edición de resultado, zona, horario o llave.
    - DTOs públicos estrictos: cero `Dni`, `FechaNacimiento`, `Email`, `Telefono`, montos ni `PinPlanilleroHash`.
- **Tareas Frontend:**
  - [x] **Vista `Organizador` de Domingo:** editor visual de llaves en árbol de cruces + tabla resumen, botón de promoción de pareja a categoría superior y programación de horarios del domingo.
  - [x] **Vista Pública Mobile-First (Padres y Jugadores):**
    - Selector de etapa activa + buscador rápido por apellido/nombre, escuelita o categoría.
    - Pestañas limpias para celular: *Zonas*, *Llaves* (árbol + tabla *Partidos de las llaves*) y *Cronograma*.
    - Suscripción automática a SignalR por categoría para ver marcadores y clasificados en vivo sin refrescar el navegador.
- **Tests obligatorios:**
  - [x] `Tests/Security/`: verificar explícitamente que los JSON de `/api/public/*` nunca contienen `dni`, `fechaNacimiento`, `email`, `telefono`, `monto` ni `pin`, y que una etapa con `Publicada = false` no aparece públicamente.
  - [x] Tests de invalidación de caché y propagación de ganadores/correcciones en llaves.
- **Criterio de terminado:** Al cargar un resultado como planillero/organizador, la vista pública abierta en otra ventana se actualiza en vivo vía SignalR sin hits innecesarios a PostgreSQL; PRs mergeados a `develop` y cierre de Hito a `main`.

---

### Hito 6 — Pulido Pre-Producción, Seguridad, Rendimiento y UX Pública *(Back + Front — Tanda 1)*
- **Ramas sugeridas:** `feat/pulido-preproduccion` (desde `develop` en Back y Front)
- **Objetivo:** Blindar seguridad, bajar tiempos de carga en celular 4G y elevar la experiencia visual y compartibilidad de la vista pública antes de salir a producción con cientos de padres en simultáneo.
- **Tareas Backend (`circuitomenores-back`):**
  - [x] **Rate limiting en login principal:** agregar política anti fuerza bruta sobre `POST /api/auth/login` (en `ServiceCollectionExtensions.cs`) equivalente a la existente para el PIN del planillero.
  - [x] **Compresión HTTP (Brotli / Gzip):** habilitar `AddResponseCompression()` + `UseResponseCompression()` en `Program.cs` para reducir ~70% el peso de los JSON de zonas, llaves y cronograma.
  - [x] **Headers de seguridad HTTP:** incorporar middleware liviano con `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY` y `Referrer-Policy`.
  - [x] **Búsqueda completa en padrón (`JugadorRepository.cs`):** permitir que `GET /api/jugadores?buscar=` matchee `"Nombre Apellido"` concatenado con espacio (y normalización sin tildes) para agilizar búsquedas en parejas mixtas.
  - [x] **Logging estructurado:** configurar logs estructurados (ej. Serilog en consola JSON) para monitorear errores `500`, intentos fallidos de login y reconexiones de SignalR en torneo.
- **Tareas Frontend (`circuitomenores-front`):**
  - [x] **Code-splitting por rutas (`App.tsx`):** cargar paneles de SuperAdmin, Organizador, Profesor y Planillero con `React.lazy` + `Suspense` para reducir el bundle inicial de la vista pública (~631 KB actuales).
  - [x] **Meta tags Open Graph para WhatsApp (`index.html`):** configurar `og:title`, `og:description`, `og:image` (logo del circuito) y `theme-color` (`#132219`) para que los links compartidos muestren tarjeta previa.
  - [x] **Deep-link de categoría + botón Compartir (`InicioPublicoPage.tsx`):** sincronizar `?cat=...&tab=...` en la URL y agregar botón rápido de **Compartir por WhatsApp / Copiar enlace**.
  - [x] **Botón "Cómo llegar" con Google Maps:** en cada sede (Cronograma y tabla *Partidos de las llaves*), abrir `https://maps.google.com/?q=...` (o `EtapaSede.GoogleMapsUrl` si se suma en Back).
  - [x] **Skeletons cálidos (`bg-arena animate-pulse`):** reemplazar textos planos `"Cargando..."` por esqueletos acordes a las tarjetas de zonas, llaves y listados.
  - [x] **Sistema de Toasts flotantes:** mostrar confirmaciones de guardado (`mensajeOk`) en un toast visible sin importar la posición de scroll.
  - [x] **Indicadores deportivos en tablas y estados vacíos:** resaltar con barra lateral verde los puestos que clasifican a llaves (1°/2°) en cada zona y unificar estados vacíos y transiciones de modales/tabs.
- **Tests obligatorios:**
  - [x] Back: test de rate limiting `429` en `POST /api/auth/login`, headers de seguridad en respuestas y búsqueda `"Nombre Apellido"` en `GET /api/jugadores`.
  - [x] Front: test de deep-link por query params en `InicioPublicoPage.test.tsx`, verificación de toasts y carga diferida de rutas.
- **Criterio de terminado:** Bundle inicial reducido, tarjeta previa correcta al compartir por WhatsApp, endpoints protegidos contra fuerza bruta y test suite completo en verde en Back y Front.

---

### Hito 7 — Utilidades de Torneo, PWA y Refactor de Mantenibilidad *(Frontend — Tanda 2)*
- **Ramas sugeridas:** `feat/utilidades-pwa-refactor` (desde `develop` en Front)
- **Objetivo:** Sumar herramientas operativas clave para organizadores/planilleros en complejo y pagar deuda técnica de archivos grandes en el Frontend.
- **Tareas Frontend (`circuitomenores-front`):**
  - [ ] **Exportar Caja a CSV/Excel (`OrganizadorCajaTab`):** descarga directa del resumen por escuelita y detalle de pagos para rendición de cuentas del club.
  - [ ] **Impresión / Guardar PDF limpio (`@media print`):** hoja de estilos de impresión para el cuadro de llaves y cronograma del sábado (cartelera del complejo o envío por WhatsApp).
  - [ ] **PWA instalable (`manifest.webmanifest`):** íconos, nombre corto y colores de marca (`#132219` / `#F6F4EC`) para instalar la web en la pantalla de inicio del celular.
  - [ ] **Indicador de conectividad en Planillero (`PlanilleroPartidosPage.tsx`):** detectar pérdida de señal 4G (`navigator.onLine` / error de red) y avisar antes de cargar un resultado.
  - [ ] **Carga masiva de alumnos (CSV) / carga rápida en serie (`ProfeJugadoresPage.tsx`):** permitir importar o cargar varios alumnos seguidos cuando se suma una escuelita nueva.
  - [ ] **Refactor y limpieza técnica:**
    - Dividir `OrganizadorEtapaPage.tsx` (~67 KB) en subcomponentes dedicados (`OrganizadorConfigTab`, `OrganizadorSedesTab`, `OrganizadorCajaTab`).
    - Dividir `InicioPublicoPage.tsx` (~40 KB) extrayendo subcomponentes de Buscador, Zonas y Cronograma.
    - Eliminar `scripts/seed-dev.mjs` duplicado y mantener `scripts/seed-demo-completo.mjs` como único seed oficial.
- **Tests obligatorios:**
  - [ ] Tests unitarios de exportación CSV (formato de columnas y montos) y detección de estado sin conexión en `PlanilleroFlow.test.tsx`.
  - [ ] Regresión completa (`npm test`, `npm run lint`, `npm run build`) tras el refactor de componentes.
- **Criterio de terminado:** Caja exportable, impresión limpia de llaves/cronograma, app instalable en celular y `OrganizadorEtapaPage` / `InicioPublicoPage` modularizados sin pérdida funcional.

---

### Hito 8 — Evolución Deportiva: Ranking Anual, Auditoría y Simplificación de Canchas *(Back + Front — Tanda 3)*
- **Ramas sugeridas:** `feat/ranking-auditoria-canchas` (desde `develop` en Back y Front)
- **Objetivo:** Explotar el historial de etapas finalizadas para calcular el ranking anual del circuito, agregar trazabilidad de cambios en resultados y alinear el contrato de horarios eliminando el número de cancha fijo en el Backend.
- **Tareas Backend (`circuitomenores-back`):**
  - [ ] **Ranking Anual del Circuito:** cálculo automático de puntos acumulados por año, categoría y jugador/pareja a partir de etapas `Finalizada` (Campeón, Finalista, Semifinal, Cuartos, Zona) con endpoint público cacheado (`GET /api/public/ranking`).
  - [ ] **Auditoría de resultados:** registrar en entidad/tabla de auditoría quién cargó, modificó o deshizo un resultado de partido y la marca temporal UTC, visible para `Organizador` y `SuperAdmin`.
  - [ ] **Simplificación de `NumeroCancha` en `HorarioService`:** hacer `NumeroCancha` opcional/nullable en `AsignarHorarioPartidoDto` y validar capacidad únicamente contando partidos simultáneos (`cantidadPartidosEnFranja < jornada.CantidadCanchas`) en lugar de colisiones por número de cancha fijo.
  - [ ] **Respaldos y política de migraciones en producción:** configurar script/job de backup diario automático de PostgreSQL (`pg_dump`) y separar ejecución de migraciones EF Core de la app en producción (`AutoMigrate = false` en prod).
- **Tareas Frontend (`circuitomenores-front`):**
  - [ ] **Vista Pública de Ranking Anual:** nueva pestaña/página para consultar posiciones acumuladas del año por categoría y escuelita (sin exponer datos sensibles de menores).
  - [ ] **Historial de auditoría en Organizador:** ver quién y cuándo cargó o corrigió un marcador ante consultas en mesa de control.
  - [ ] **Limpieza de `asignacionHorarios.ts`:** quitar el cálculo interno de `numeroCancha` del Frontend una vez simplificado el DTO en el Backend.
- **Tests obligatorios:**
  - [ ] Back: cálculo exacto de puntaje anual, registro de auditoría en carga/corrección/deshacer resultado, y validación de simultaneidad en `HorarioService` sin número de cancha.
  - [ ] Security: verificar que `/api/public/ranking` no expone `dni`, `fechaNacimiento` ni datos de contacto.
  - [ ] Front: tests de visualización de ranking anual y envío simplificado de horarios.
- **Criterio de terminado:** Ranking anual funcionando sobre etapas finalizadas, auditoría trazable de marcadores y contrato de horarios alineado en Back y Front.

---

### Hito 9 — Extras V2 *(Backlog futuro — Respaldo, Difusión y Monetización)*
- **Objetivo:** Sumar funcionalidades de respaldo en Storage externo, difusión y monetización extra una vez estabilizada la operación y la evolución deportiva.
- **Backlog V2:**
  - [ ] Subida de foto de la planilla de papel como respaldo interno (compresión en el navegador a ~100 KB + **Supabase Storage**, **Cloudinary** o **Cloudflare R2**, accesible solo para `Organizador` y `SuperAdmin`).
  - [ ] Sección pública de **Flyers de próximas etapas** e **Historial visual de ediciones pasadas** (campeones, subcampeones y cuadros archivados).
  - [ ] **Banners de sponsors locales** en la vista pública (monetización adicional).
  - [ ] Cola de reintento / sincronización offline avanzada para planilleros en clubes con pérdida total de señal.
  - [ ] **Logos de escuelitas** (subida liviana al mismo Storage externo de V2 + avatar fallback por iniciales en el Frontend).

---

### Hito 10 — Deploy a Producción y Simulacro Real
- **Rama sugerida:** `chore/config-produccion` (desde `develop` en Back y Front)
- **Objetivo:** Tener la plataforma completa corriendo en la nube con costo cercano a `$0` (o ~USD `$5/mes` en competencia) y probarla bajo condiciones reales antes del primer torneo pago.
- **Checklist de infraestructura y despliegue:**
  - [ ] **Base de datos:** crear proyecto PostgreSQL 16 en **Neon.tech** o **Supabase** (tier gratuito) y aplicar migraciones iniciales.
  - [ ] **Backend API:** desplegar `circuitomenores-back` desde `main` usando su `Dockerfile` en **Railway** o **Render** (usar plan pago mínimo ~USD `$5/mes` durante los meses de torneo para evitar cold starts / sleep en pleno sábado).
  - [ ] **Frontend Web:** desplegar `circuitomenores-front` desde `main` en **Vercel** o **Cloudflare Pages** (gratuito), apuntando `VITE_API_URL` al dominio HTTPS de la API.
  - [ ] **Seguridad en producción:** configurar variables de entorno reales (`JWT_SECRET` fuerte, `ConnectionStrings__DefaultConnection`, `CORS_ALLOWED_ORIGINS` solo con el dominio real del front, credenciales iniciales de `SuperAdmin`), HTTPS obligatorio y logs limpios.
  - [ ] **Simulacro End-to-End:**
    - Cargar los datos de un torneo anterior real (~30–40 parejas, varias escuelitas, parejas mixtas y distintas sedes).
    - Correr pagos mixtos, sábado de zonas con 2–3 celulares como planilleros, promoción de 1 pareja a categoría superior, llaves del domingo y consulta pública concurrente desde varios teléfonos.
- **Criterio de terminado:** Flujo completo validado sin errores en entorno productivo real antes de cobrar la primera etapa.

---

## 4. Comandos Rápidos de Uso Diario

### Git Flow
```bash
# Empezar nueva tarea desde develop
git checkout develop
git pull origin develop
git checkout -b feat/nombre-tarea

# Subir rama para abrir PR hacia develop
git push -u origin feat/nombre-tarea
```

### Backend (`.NET 8` + Docker)
```bash
# Levantar PostgreSQL + API con Docker
docker compose up --build

# Levantar solo PostgreSQL en Docker y correr API local
docker compose up -d db
dotnet run --project API

# Compilar y correr tests locales (SQLite en memoria)
dotnet build CircuitoMenores.sln --configuration Release
dotnet test CircuitoMenores.sln --configuration Release --no-build

# Crear nueva migración EF Core
dotnet dotnet-ef migrations add <NombreMigracion> \
  --project Infrastructure \
  --startup-project API \
  --output-dir Data/Migrations
```

### Frontend (`Vite + TS + Vitest`)
```bash
# Desarrollo local
npm run dev

# Validación previa a cada push/PR
npm run lint
npm test
npm run build
```
