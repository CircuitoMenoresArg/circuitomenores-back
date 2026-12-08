# Circuito de Menores de Pádel — Reglas de Negocio, Especificación y Control de Calidad (Backend)

> **PROMPT DE USO OBLIGATORIO EN CADA PR / TAREA**
>
> Actuá como arquitecto y revisor senior de **Circuito de Menores de Pádel (.NET 8 + Clean Architecture + PostgreSQL)**.
> Antes de diseñar, implementar, modificar o aprobar cualquier Pull Request en este repositorio, **leé y verificá punto por punto este documento**.
>
> Reglas de cumplimiento obligatorio:
> 1. **Fidelidad al negocio:** No inventes reglas deportivas, financieras ni permisos que contradigan este documento. Si un requisito tiene un hueco, frená y consultá antes de asumir.
> 2. **Validación en dominio y aplicación:** Toda invariante deportiva, financiera y de unicidad debe validarse en `Domain` / `Application` (nunca confiar solo en el frontend o en la base de datos).
> 3. **Privacidad de menores y seguridad por defecto:** Ningún endpoint público puede filtrar datos sensibles de menores ni información interna. Todo endpoint privado debe validar autenticación y ownership real en el servidor.
> 4. **Tests obligatorios:** Ningún PR entra a `main` sin tests unitarios y/o de integración que cubran casos felices, casos borde y rechazos de seguridad/validación, pasando `dotnet build` y `dotnet test`.
> 5. **Alcance MVP (V1):** No mezclar features de V2 salvo indicación explícita. Mantener el diseño simple, determinista y de costo operativo mínimo.

---

## 1. Contexto y Visión del Negocio

El **Circuito de Menores de Pádel** nuclea torneos juveniles organizados en 4 o 5 etapas anuales (sábados de zonas y domingos de llaves) en distintas sedes y complejos del conurbano/provincia (Quilmes, Berazategui, La Plata, Wilde, etc.).

**Problemática a resolver:**
- Eliminar las planillas manuales en Excel y listados por WhatsApp (correcciones manuales tediosas, demoras hasta las 23:00 para publicar llaves, cálculo manual de desempates y fotos enviadas por WhatsApp para pasar resultados).
- Centralizar el padrón histórico de jugadores y escuelitas sin perder trazabilidad entre etapas.
- Automatizar la liquidación financiera por escuelita/profesor, el armado de zonas, los horarios (turnos de 40 min + break) y la actualización en vivo de llaves.

**Modelo operativo y comercial:**
- Tarifa plana fija por etapa cobrada al organizador de turno por el dueño del sistema (`SuperAdmin`).
- Cada etapa puede tener un organizador distinto y compartir o rotar complejos deportivos entre distritos.

---

## 2. Roles, Permisos y Ownership

| Rol | Alcance y responsabilidades |
| :--- | :--- |
| **`SuperAdmin`** *(Desarrollador / Dueño del sistema)* | Crea etapas del circuito, asigna al organizador de turno (`Etapa.OrganizadorId`), habilita la publicación pública de la etapa (`Publicada`) una vez abonado el servicio y puede administrar el catálogo base. |
| **`Profesor`** *(Responsable de Escuelita)* | Ve información temprana de su etapa/escuelita, inscribe a sus alumnos (en pareja propia o mixta con otra escuelita), visualiza el rendimiento de **la pareja completa** en la que juega su alumno y consulta el estado de cuenta (total, pagado y saldo pendiente) de su escuelita. |
| **`Organizador`** *(Rol dinámico asignado por etapa vía `Etapa.OrganizadorId`)* | Es un usuario `Profesor` (o designado) con permisos de administración **exclusivamente sobre las etapas donde figura como `OrganizadorId`**. Configura sedes, jornadas (Sábado/Domingo), canchas, horarios y breaks; configura precios por categoría; cierra inscripciones; arma/edita zonas y llaves; promueve parejas de categoría el domingo; corrige resultados si hace falta; y registra los pagos de las escuelitas. |
| **`Planillero`** *(Acceso sin usuario/contraseña: Link/QR + PIN de sede)* | Accede mediante el identificador de `EtapaSede` (QR/URL) + código PIN numérico de esa sede. Ve únicamente los partidos asignados a su sede/complejo y carga resultados digitales tanto en zonas abiertas (Sábado) como en partidos de llaves en jornadas de domingo abiertas (`DomingoLlaves`) mientras la categoría no esté finalizada ni sea un BYE. **Al cerrarse la jornada/zona/categoría, o si la modificación requiere recálculo forzado de rondas posteriores (`ForzarResetLlave`), solo el organizador puede corregirlo.** |
| **`Público General`** *(Padres, jugadores y público)* | Solo lectura, sin autenticación, habilitado únicamente cuando la etapa está marcada como `Publicada`. Puede buscar por jugador, escuelita o categoría para ver zonas, sedes, horarios, partidos y llaves en vivo. |

**Reglas estrictas de autorización:**
- Un `Organizador` de la Etapa 1 **no** puede ver la caja ni modificar la Etapa 2 si no es su `OrganizadorId`.
- Un `Profesor` **no** puede inscribir alumnos de otra escuelita como propios, ni modificar inscripciones cuando la etapa cerró inscripciones, ni editar pagos ni resultados.
- Un `Planillero` **no** tiene acceso a información financiera, otros complejos, ni datos personales de jugadores.

---

## 3. Reglas Deportivas Exactas (Motor del Torneo)

### 3.1. Catálogo oficial de categorías (11 categorías iniciales)
- **Escuelita (`TipoFormato = Escuelita4Games`):** `D5`, `D3 menor`, `D3 mayor`, `D2 menor`, `D2 mayor`, `D1`.
- **Competencia (`TipoFormato = Competencia6Games`):** `Competencia A`, `Competencia B`, `Competencia C`, `Competencia D`, `Competencia E`.

*(Nota: los nombres y el seed inicial de las 11 categorías ya están fijados en `CategoriasIniciales` y la migración `InitialCategorias`.)*

### 3.2. Formato de partidos y validación de marcadores
Todas las categorías juegan **al mejor de 3 sets**:

- **Categorías Escuelita (`D5` a `D1`):**
  - **Sets 1 y 2:** a **4 games**.
    - Resultados válidos sin tiebreak: `4-0`, `4-1`, `4-2`.
    - Si empatan **`3-3`** en games → se juega **Tiebreak normal a 7 puntos con diferencia de 2**, cerrando el set **`4-3`** (guardar también puntos del tiebreak, ej. `7-5`, `8-6`).
  - **Set 3 (si empatan 1-1 en sets):** **SuperTiebreak directo a 10 puntos con diferencia de 2** (ej. `10-7`, `12-10`).
    - Por estándar deportivo, este 3er set cuenta como **1 set ganado** y **1-0 en games** en la tabla de posiciones (para no distorsionar la diferencia de games con un `+10`).
- **Categorías Competencia (`Competencia E` a `A`):**
  - **Sets 1, 2 y 3:** sets normales a **6 games**.
    - Resultados válidos sin tiebreak: `6-0`, `6-1`, `6-2`, `6-3`, `6-4`, `7-5`.
    - Si empatan **`6-6`** en games → se juega **Tiebreak normal a 7 puntos con diferencia de 2**, cerrando el set **`7-6`** (guardar también puntos del tiebreak).
  - Si una pareja gana los 2 primeros sets, **no** se carga 3er set.

### 3.3. Estados de partido, W.O. y Retiro
`EstadoPartido`: `Programado`, `Finalizado`, `Walkover`, `Retiro`.
- **`Walkover` (W.O.):** el planillero u organizador marca directamente a la pareja ganadora por no presentación del rival. Computa como partido ganado **2-0 en sets** (sin requerir carga set por set; definir marcador estándar administrativo `4-0 / 4-0` en Escuelita o `6-0 / 6-0` en Competencia si la tabla necesita games consistentes, manteniéndolo explícito y uniforme en el dominio).
- **`Retiro`:** abandono durante el partido; requiere pareja ganadora definida y conserva los games/sets válidos cargados hasta el retiro (adjudicando la victoria a la pareja no retirada).

### 3.4. Cálculo de tabla de posiciones en Zona y Criterios de Desempate
Cada vez que se carga o modifica un resultado en una zona, se recalcula automáticamente la tabla completa.
Ante igualdad de **Partidos Ganados**, se ordena aplicando **estrictamente este orden de prioridad**:
1. **Mayor cantidad de Partidos Ganados** (puntos).
2. **Diferencia de Sets** (`Sets a Favor - Sets en Contra`).
3. **Diferencia de Games** (`Games a Favor - Games en Contra`).
4. **Resultado del enfrentamiento entre sí (Partido directo):** si el empate es entre dos parejas que se cruzaron, o minitabla entre las parejas empatadas si se enfrentaron todas entre sí.
5. **Mayor cantidad de Games a Favor (`GF`).**
6. **Desempate manual del Organizador:** último recurso explícito (registrado con motivo/auditoría) si persiste empate absoluto en todos los criterios matemáticos anteriores.

### 3.5. Grillado horario y jornadas por día
- Duración estimada por turno/partido: **40 minutos** (configurable por etapa si fuera necesario, default `40`).
- **Sin restricciones horarias por pareja:** las parejas juegan en el turno asignado por el algoritmo/organizador.
- **Modelado por sede y jornada/día (`EtapaSedeJornada`):** sábado (zonas) y domingo (llaves) pueden tener distintos horarios de inicio, cantidad de canchas disponibles y ventana de **break de almuerzo** (40 min a 1 hora al mediodía para planilleros).
- **Restricciones duras del algoritmo de grillado:**
  - Nunca superponer dos partidos en la misma cancha y mismo horario dentro de una sede/jornada.
  - Respetar la franja del break de almuerzo (no asignar turnos dentro del break).
  - Garantizar un descanso mínimo entre partidos consecutivos de una misma pareja (al menos 1 turno de descanso entre partidos cuando la agenda lo permita, priorizando no programar turnos pegados).

### 3.6. Armado de Llaves Híbrido y Promoción de Categoría (Sábado → Domingo)
- **Clasificación por formato:**
  - En **Escuelita (`D5` a `D1`)** clasifican **todas** las parejas de cada zona a las llaves del domingo (soportando hasta `Dieciseisavos`, cuadro de 32 con Byes).
  - En **Competencia (`Competencia E` a `A`)** clasifican por defecto los **2 primeros** de cada zona (`1°` y `2°`), contemplando Byes en Octavos/Cuartos para los mejores primeros.
- **Plantillas + Edición Manual:** el sistema sugiere plantillas prearmadas según la cantidad de zonas y clasificados de la categoría, y el organizador puede reasignar manualmente qué etiqueta de clasificación va a cada casillero.
- **Reemplazo y recálculo automático:**
  - Al finalizar todos los partidos de una zona, las etiquetas (ej. `[1° Zona A]`) se resuelven automáticamente por la pareja clasificada.
  - Cada partido de llave debe estar encadenado al siguiente (`PartidoSiguienteId` + `SlotSiguiente: 1 | 2`).
  - Si se corrige un resultado en zona (o un resultado previo en llave), el sistema **recalcula y reubica** automáticamente a la pareja correcta en la llave (bloqueando/advirtiendo si el partido siguiente ya tiene resultado cargado para evitar inconsistencias silenciosas).
- **Promoción de categoría para llaves (Sábado → Domingo):**
  - Aplica a categorías **Escuelita** (en **Competencia** no se promueven parejas; su cuadro queda fijo).
  - Si el sábado una pareja sobresale por nivel, el organizador puede **promoverla a jugar las llaves del domingo en una categoría superior**.
  - **Regla de integridad:** NO se borra ni se altera su participación ni sus resultados del sábado en la zona original; la promoción libera su cupo de clasificación en la llave origen (dejando una pareja menos en esa llave —o subiendo el `3°` si existiera tope de cupos habilitado—) e incorpora la pareja a la llave destino (ajustando los lugares de ambas llaves).

---

## 4. Inscripciones, Parejas Mixtas y Finanzas

### 4.1. Padrón de jugadores, escuelitas e inscripciones
- Base de datos histórica única de `Escuelita` (pueden existir múltiples escuelitas por distrito, ej. Quilmes con 3 escuelitas distintas) y de `Jugador`.
- **Unicidad de inscripción por etapa:** un `Jugador` solo puede estar inscripto en **una sola pareja y una sola categoría por `Etapa`**.
- Un `Jugador` no puede jugar contra sí mismo en la misma `Pareja` (`Jugador1Id != Jugador2Id`).
- **Parejas mixtas:** alumnos de distintas escuelitas/distritos pueden formar pareja.
  - El profesor de cada escuelita puede inscribir a su alumno asociándolo a un compañero (propio o de otra escuelita), evitando duplicar la pareja si ambos profesores intentan cargarla.
  - El profesor puede consultar el fixture y resultado de **la pareja completa** donde participa su alumno.

### 4.2. Snapshot histórico financiero en `Pareja`
- Un jugador puede cambiar de escuelita entre etapas futuras (`Jugador.EscuelitaId` refleja su escuelita actual).
- Para no alterar balances históricos de etapas anteriores, al inscribir una `Pareja` en una `EtapaCategoria` se debe persistir el **snapshot** de:
  - `EscuelitaJugador1Id` y `EscuelitaJugador2Id` vigentes al momento de la inscripción.
  - `PrecioJugador1` y `PrecioJugador2` vigentes según el precio configurado en esa `Etapa` para ese formato (`PrecioEscuelita` o `PrecioCompetencia`).

### 4.3. Liquidación y cobro en bloque por Escuelita (`PagoEscuelita`)
- Los precios varían según formato (`Escuelita` vs. `Competencia`) y etapa/época del año.
- Como hay parejas mixtas, la deuda de cada escuelita se calcula **sumando el arancel individual de cada alumno perteneciente a esa escuelita** (snapshot `EscuelitaJugador1Id` / `EscuelitaJugador2Id`), sin importar con quién formó pareja.
- Los pagos no se tildan como booleanos aislados por jugador sino mediante la entidad **`PagoEscuelita`**:
  - `EtapaId`, `EscuelitaId`, `Monto` (`> 0`), `MetodoPago` (`Efectivo` | `Transferencia`), `FechaPago`, `Observacion`, `RegistradoPorUsuarioId`.
  - Soporta pagos totales, parciales y **mixtos** (ej. Profe Marcos debe `$300.000`: registra `$200.000` Transferencia + `$100.000` Efectivo).
  - El organizador ve por cada escuelita y en el resumen total de la etapa: **Total a cobrar / Total pagado / Saldo pendiente** (sin contar gastos operativos externos como predios, bochas o premios).

---

## 5. Modelo de Datos Objetivo (Entidades y Relaciones)

Ajustes consolidados respecto al diagrama ER inicial:

1. **`Usuario`:** `Id`, `Nombre`, `Email` (único), `PasswordHash`, `Rol` (`SuperAdmin` | `Profesor`), `Activo`.
2. **`Escuelita`:** `Id`, `Nombre`, `Localidad`, `ProfesorId` (FK `Usuario`).
3. **`Etapa`:** `Id`, `Nombre`, `Anio`, `NumeroEtapa`, `OrganizadorId` (FK `Usuario` — dinámico por etapa), `PrecioEscuelita`, `PrecioCompetencia`, `Estado` (`Borrador` | `InscripcionAbierta` | `InscripcionCerrada` | `EnCurso` | `Finalizada`), `Publicada` (`bool`, controlada por `SuperAdmin`).
4. **`Categoria`:** `Id`, `Nombre`, `TipoFormato` (`Escuelita4Games` | `Competencia6Games`), `Orden`. *(Ya implementada en Fase 0).*
5. **`EtapaCategoria`:** `Id`, `EtapaId`, `CategoriaId`, `CantidadZonas`, `Estado` (`Abierta` | `ZonasGeneradas` | `ZonasCerradas` | `LlavesGeneradas` | `Finalizada`).
6. **`EtapaSede`:** `Id`, `EtapaId`, `NombreComplejo`, `Direccion`, `PinPlanilleroHash` (nunca en texto plano).
7. **`EtapaSedeJornada`:** `Id`, `EtapaSedeId`, `Fecha`, `TipoJornada` (`SabadoZonas` | `DomingoLlaves`), `CantidadCanchas`, `HoraInicio`, `HoraInicioBreak`, `HoraFinBreak`, `DuracionTurnoMinutos` (default `40`), `Cerrada` (`bool` — bloquea edición de planilleros).
8. **`Jugador`:** `Id`, `Nombre`, `Apellido`, `Dni` (único nullable/protegido — **nunca expuesto públicamente**), `FechaNacimiento`, `EscuelitaId` (actual).
9. **`Pareja`:** `Id`, `EtapaCategoriaId`, `Jugador1Id`, `Jugador2Id`, `EscuelitaJugador1Id` (snapshot), `EscuelitaJugador2Id` (snapshot), `PrecioJugador1`, `PrecioJugador2`, `ZonaId` (nullable), `PosicionEnZona` (nullable), `EtapaCategoriaLlaveId` (nullable — para promoción del domingo a categoría superior).
10. **`PagoEscuelita`:** `Id`, `EtapaId`, `EscuelitaId`, `Monto`, `MetodoPago`, `FechaPago`, `Observacion`, `RegistradoPorUsuarioId`.
11. **`Zona`:** `Id`, `EtapaCategoriaId`, `Nombre` (ej. `"Zona A"`), `Cerrada` (`bool`), `DesempateManualAplicado` (`bool`).
12. **`Partido`:** `Id`, `EtapaCategoriaId`, `ZonaId` (nullable), `InstanciaLlave` (nullable: `Dieciseisavos` | `Octavos` | `Cuartos` | `Semifinal` | `Final`), `OrdenEnLlave` (nullable), `EtiquetaOrigen1` (nullable), `EtiquetaOrigen2` (nullable), `PartidoSiguienteId` (FK nullable self-reference), `SlotSiguiente` (nullable: `1` | `2`), `Pareja1Id` (nullable), `Pareja2Id` (nullable), `EtapaSedeJornadaId` (nullable), `NumeroCancha` (nullable), `FechaHoraProgramada` (nullable), `Estado` (`Programado` | `Finalizado` | `Walkover` | `Retiro`), `ParejaGanadoraId` (nullable), `Observacion`.
13. **`SetPartido`:** `Id`, `PartidoId`, `NumeroSet` (`1` | `2` | `3`), `GamesPareja1`, `GamesPareja2`, `TiebreakPareja1` (nullable), `TiebreakPareja2` (nullable), `EsSuperTiebreak` (`bool`).

---

## 6. Arquitectura, Concurrencia y Stack Tecnológico

- **Patrón:** Monolito Modular con **Clean Architecture** en la raíz (`API/`, `Application/`, `Domain/`, `Infrastructure/`, `Tests/`), sin microservicios y sin IA generativa paga.
- **Runtime y ORM:** C# `.NET 8` + `Entity Framework Core 8` (Code-First, migraciones explícitas) + `PostgreSQL 16`.
- **Tiempo real:** `SignalR` agrupado por `EtapaCategoriaId` para notificar resultados y cambios de zonas/llaves en vivo sin broadcast global innecesario.
- **Concurrencia y lectura masiva:** `IMemoryCache` en endpoints públicos de consulta (zonas, horarios, llaves) con **invalidación explícita** al cargar/corregir un resultado o modificar llaves, evitando saturar PostgreSQL cuando cientos de padres consultan simultáneamente.
- **Infraestructura:** Docker multi-stage + `docker-compose` + CI en GitHub Actions (`backend-ci` contra `postgres:16-alpine`).

### Convención de Nombres (Código y Archivos)
- **Idioma consistente:** términos de negocio en **español** corto y directo, combinados con sufijos técnicos estándar de `.NET` en inglés (`Service`, `Repository`, `Controller`, `Dto`, `UseCase`, `Input`, `Result`, `Id`, `Utc`).
- **Regla de brevedad:** máximo **2 a 3 palabras** por clase, método, propiedad o variable (evitar frases explicativas en identificadores; usar comentarios XML/breves cuando haga falta aclarar). Ejemplos: `MarcadorService`, `TablaZonaService`, `GrilladoService`, `LlavesService`, `PermitirSeguidos`, `DescansoTurnos`.
- **Archivos:** un tipo principal por archivo con el mismo nombre exacto de la clase (o archivo de modelos por módulo, ej. `MarcadorModels.cs`).

---

## 7. Seguridad, Privacidad de Menores y Validaciones Obligatorias

### 7.1. Privacidad de datos de menores (crítico)
- En **todos** los endpoints públicos (`/api/public/...`, hubs de SignalR públicos) queda **estrictamente prohibido** devolver: `Dni`, `FechaNacimiento`, `Email`, `Telefono`, montos de inscripción, estado de pagos, ni `PinPlanilleroHash`.
- La vista pública solo puede exponer: nombre y apellido del jugador (o inicial si se configurara), nombre de la escuelita, categoría, zona, sede/complejo, cancha, horario y resultados deportivos.
- Usar DTOs dedicados por caso de uso (nunca exponer entidades de `Domain` directamente desde un Controller).

### 7.2. Autenticación, Contraseñas y JWT
- Las contraseñas de `Usuario` deben almacenarse con hash criptográfico fuerte (`BCrypt` o `ASP.NET Identity PasswordHasher` / `Argon2`), nunca en texto plano ni hashes débiles (MD5/SHA256 sin salt).
- Los JWT deben validarse con `Issuer`, `Audience`, `Lifetime` (`ClockSkew` acotado) y clave secreta obtenida exclusivamente desde configuración/variables de entorno (**nunca hardcodeada en el código ni en `appsettings.json` productivos**).
- Al validar permisos de `Organizador`, verificar siempre en base de datos que `etapa.OrganizadorId == currentUserId` (nunca confiar en un header o claim manipulable desde el cliente).

### 7.3. Seguridad del Planillero (QR / PIN)
- `PinPlanilleroHash` debe guardarse hasheado (nunca en texto plano).
- El login del planillero debe recibir `(EtapaSedeId, Pin)` y emitir un token/sesión acotada **únicamente** a esa `EtapaSedeId` y esa `EtapaId` con expiración corta (ej. duración del fin de semana / jornada).
- Aplicar **Rate Limiting** al endpoint de validación de PIN para frenar ataques de fuerza bruta sobre PINs numéricos.
- En cada escritura de resultado de un planillero, validar en servidor:
  1. Que el `Partido` pertenezca a una jornada de **su** `EtapaSedeId` y que la `EtapaSedeJornada` esté abierta (`Cerrada == false`).
  2. Si es partido de zona: que la `Zona` esté abierta (`Cerrada == false`) y la categoría/etapa no estén finalizadas.
  3. Si es partido de llave: que la jornada sea `TipoJornada.DomingoLlaves`, el partido no sea `BYE`, la categoría no esté `Finalizada`, y nunca pueda disparar recálculo forzado (`ForzarResetLlave` se ignora/rechaza si la ronda siguiente ya tiene resultado).

### 7.4. Integridad de datos, Transacciones y Manejo de Errores
- Toda actualización de resultado que dispare recálculo de tabla de posiciones y/o actualización de llave debe ejecutarse dentro de una **transacción de base de datos** (y con control de concurrencia optimista / `RowVersion` o `xmin` en Postgres si dos personas editan al mismo tiempo).
- Nunca atrapar excepciones silenciosamente ni devolver stack traces al cliente; usar un middleware global devolviendo `ProblemDetails` (RFC 7807) con códigos HTTP semánticos (`400`, `401`, `403`, `404`, `409`, `422`).
- Validar todos los DTOs de entrada (longitudes máximas, IDs no vacíos, montos `> 0`, fechas coherentes, marcadores válidos).
- Configurar índices únicos reales en PostgreSQL para respaldar invariantes críticas (ej. email único, orden/nombre de categoría único, unicidad de jugador por etapa).

---

## 8. Alcance: MVP (V1) vs. Extras (V2)

### Entra en V1 (MVP — Primer torneo real en producción)
- Auth (`SuperAdmin`, `Profesor` + `Organizador` por etapa, `Planillero` por `EtapaSedeId` + PIN).
- Gestión de `Etapa`, `EtapaSede`, `EtapaSedeJornada` (Sábado/Domingo, canchas, break), precios y publicación controlada por `SuperAdmin`.
- Gestión de `Escuelita`, `Jugador` y `Pareja` (incluyendo parejas mixtas sin duplicados y unicidad de jugador por etapa).
- Liquidación por escuelita y carga de `PagoEscuelita` (totales, parciales y mixtos `Efectivo`/`Transferencia`).
- Motor deportivo completo: validación de sets/tiebreak/supertiebreak/W.O./retiro, cálculo de zonas + 6 criterios de desempate, grillado de turnos de 40 min respetando break y descanso, llaves híbridas con propagación/recálculo automático y promoción de categoría del domingo.
- Endpoints públicos Mobile-First con `IMemoryCache` y `SignalR` en tiempo real.

### Queda fuera de V1 (reservado para V2)
- Subida y almacenamiento de fotos de planillas en papel (Supabase Storage / Cloudinary / Cloudflare R2).
- Sección de flyers de próximas etapas, banners de sponsors e historial navegable de campeones/ediciones pasadas.
- Exportación a PDF / impresión de planillas físicas.
- Modo offline / cola local de resultados para planilleros sin señal.
- Botón **"Cómo llegar" con Google Maps** por sede (`EtapaSede.GoogleMapsUrl` opcional con fallback gratuito por dirección; *quick win* `$0` evaluable antes del primer torneo si sobra tiempo).
- **Logo / imagen por `Escuelita`** usando el mismo storage externo de V2 (con compresión en front y avatar fallback por iniciales).

---

## 9. Checklist Obligatorio antes de cada PR

Antes de abrir o aprobar cualquier Pull Request, verificar:

- [ ] **Alcance:** ¿El cambio corresponde al MVP (V1) y respeta Clean Architecture (`Domain` sin dependencias de `Infrastructure`/`Api`)?
- [ ] **Reglas deportivas:** ¿Se respetan los 3 sets (Escuelita 4 games + TB en `3-3` + SuperTB a 10; Competencia 6 games + TB en `6-6`), W.O./Retiro, orden estricto de los 6 desempates, break en grillado y promoción sin alterar resultados del sábado?
- [ ] **Finanzas e inscripciones:** ¿Se mantiene la unicidad de jugador por etapa, el snapshot histórico en `Pareja` y el registro de pagos mixtos en `PagoEscuelita`?
- [ ] **Seguridad y privacidad:** ¿Los endpoints públicos omiten DNI, fechas de nacimiento, emails, teléfonos y montos? ¿Se valida ownership en el servidor (`OrganizadorId`, `ProfesorId`, `EtapaSedeId` + zona/jornada abierta)? ¿No hay secretos en el repo?
- [ ] **Base de datos:** ¿Toda modificación al modelo incluye su migración de EF Core limpia, índices únicos y transacciones donde haya recálculos?
- [ ] **Caché y SignalR:** ¿Las escrituras deportivas invalidan el `IMemoryCache` correspondiente y emiten al grupo de SignalR correcto?
- [ ] **Calidad y CI:** ¿Se agregaron tests unitarios/integración para la nueva funcionalidad y pasan `dotnet build`, `dotnet test` y el workflow `backend-ci`?


---

## 10. Flujo de Ramas (Git Flow) y Plan de Seguimiento

### Flujo de trabajo con `develop` y `main`
- **`main`:** rama estable/productiva. **Solo recibe PRs desde `develop`** al finalizar y validar un Hito completo.
- **`develop`:** rama de integración y pre-producción. Recibe todos los PRs de funcionalidades (`feat/*`, `fix/*`, `chore/*`) con tests y CI en verde.
- **Ramas de trabajo:** nacen siempre desde `develop` y vuelven a `develop` por Pull Request (`feat/modelo-datos-y-auth`, `feat/motor-deportivo`, etc.).

### Plan de Seguimiento por Hitos
- [x] **Hito 0 — Cimientos:** Clean Architecture en raíz, seed de 11 categorías, Docker, CI y rama `develop`.
- [x] **Hito 1 — Base de Datos Completa + Auth y Roles:** Entidades completas + migraciones EF Core + JWT + RBAC (`SuperAdmin`, `Profesor`, `Organizador` dinámico por etapa) + tests de seguridad.
- [x] **Hito 2 — Motor Deportivo (`Domain/Services`):** Validador de 3 sets (Escuelita/Competencia/W.O./Retiro), tabla + 6 criterios de desempate, grillado horario (40 min + break) y llaves híbridas con promoción de categoría.
- [x] **Hito 3 — Gestión Pre-Torneo y Finanzas (Back + Front):** Etapas, sedes/jornadas, escuelitas, jugadores, parejas mixtas (sin duplicados) y pagos en bloque/mixtos (`PagoEscuelita`).
- [ ] **Hito 4 — Operación del Sábado (Back + Front):** Generación/edición de zonas, grillado, acceso de Planillero por `(EtapaSedeId, Pin)` con Rate Limiting, carga en vivo y cierre de zona/jornada.
- [ ] **Hito 5 — Llaves del Domingo y Vista Pública en Vivo (Back + Front):** Armado/edición de llaves, promoción a categoría superior, `SignalR` por categoría + `IMemoryCache` + vista pública Mobile-First.
- [ ] **Hito 6 — Deploy y Simulacro Real:** PostgreSQL en Neon/Supabase, API en Railway/Render, Front en Vercel/Cloudflare Pages y simulacro con torneo real.
- [ ] **Hito 7 — V2 / Extras (Post-lanzamiento):** Fotos de planillas, flyers, historial de campeones, sponsors, PDF y modo offline de planillero.
