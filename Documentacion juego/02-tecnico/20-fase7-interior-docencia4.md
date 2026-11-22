# Fase 7.4–7.9 — Interior de Docencia 4 y conexión con el exterior

> Escrito el 2026-09-09, después de cerrar la fachada de Docencia 4.
> Responde a: *¿en qué fase hacemos el interior del edificio?*
> Doc hermano: `19-fase7-arte-blender.md` (pasillo) · `03-produccion/02-plan-maestro-fases.md` (plan maestro)

---

## Decisión: el interior va ANTES que el detalle del exterior

Veníamos por el jardín delantero, la vialidad y Docencia 3. **Se posponen.** Primero el interior,
por tres razones concretas — no por gusto:

**1. Ahora mismo nada del arte se juega.** `Pasillo_UTEZ_Art.unity` es una escena de prueba:
no tiene Player, ni enemigo, ni las puertas abren. Toda la lógica (Fases 1–6, terminada) sigue
corriendo en cajas grises. El salto visible más grande del proyecto no es modelar más — es
**meter el pasillo que ya existe dentro de un nivel real**. Eso no requiere abrir Blender.

**2. El interior define la huella real del edificio.** El exterior está modelado con **14 m de
fondo**. Si el pasillo (4.5 m) es central con aulas a los dos lados, quedan ~4.7 m por aula — y
las fotos de `08-interior/aulas-labs/` muestran laboratorios claramente más profundos que eso.
O el edificio es más hondo de lo que modelé, o el pasillo no está centrado. **Si detallo el
jardín ahora y luego el edificio tiene que crecer, el jardín se rehace.** Ver "Medición
pendiente" abajo.

**3. El extremo cercano del pasillo es un vacío negro** (y = −17.75). Se arregla con el
vestíbulo y las escaleras, que son interior.

El exterior no se tira: la fachada, el estacionamiento y el andador ya están y no se tocan.
Lo que se pospone es el **detalle decorativo** (jardín, palmeras, vialidad, Docencia 3).

---

## Dónde estamos (2026-09-09)

| Cosa | Estado | Dónde |
| --- | --- | --- |
| Lógica de juego (Fases 1–6) | ✅ completa | `Assets/_Project/Scripts/` |
| Niveles L01–L03 | ✅ jugables, **en blockout gris** | `Assets/_Project/Scenes/` |
| Kit pasillo Docencia 4 PB | ✅ modelado, horneado, en Unity | `Art/{Models,Textures,Materials,Prefabs}/PasilloUTEZ/` |
| Pasillo armado en Unity | ⚠️ **escena de prueba, no jugable** | `Scenes/Pasillo_UTEZ_Art.unity` |
| Exterior Docencia 4 | ✅ modelado en Blender, **sin exportar** | `05-arte/blender/TN_UTEZ_Docencia4_Exterior.blend` |
| Aulas / labs / escaleras | ⬜ nada | — |
| Entorno detallado, Docencia 3 | ⬜ pospuesto | — |

Medidas duras del pasillo (de `layout.json`, no cambiar):
`35.5 m largo · 3.401 m ancho libre · 3.05 m alto · loseta 0.50 m · pilares cada 7.0 m · y ∈ [−17.75, 17.75]`

---

## El mapa: qué es Docencia 4 dentro del juego

Los tres niveles de la Fase 5 caen casi solos sobre el edificio real:

| Nivel | GDD dice | Espacio real de Docencia 4 |
| --- | --- | --- |
| **Level_01** — Laboratorio | llave en el lab → final del pasillo | **Planta baja**: pasillo + lab de cómputo |
| **Level_02** — Ala de aulas | fusible en un aula → final del pasillo | **Planta alta**: mismo pasillo, aulas |
| **Level_03** — Escape | panel + cruzar el portón | **Vestíbulo → salida → andador → estacionamiento** |

Esto es importante: **no hay que inventar tres edificios.** Docencia 4 con sus dos plantas y su
exterior da los tres escenarios de la rúbrica. El resto del campus (Fase 7.9) es contenido extra,
no requisito.

---

## Fase 7.4 — El pasillo se vuelve nivel jugable ✅ **HECHA (2026-09-09)**

**Sin abrir Blender.** Todo Unity. `Level_01` ya se juega dentro del pasillo real de Docencia 4.

Todo está en un solo menú, re-ejecutable:
`Tools → TurnoNocturno → Pasillo UTEZ → 4 - Convertir Level_01 al pasillo (7.4)`
(script: `Assets/_Project/Scripts/Editor/Dev_SetupPasilloLevel01.cs`)

| # | Tarea | Estado |
| --- | --- | --- |
| 7.4.1 | Tapar el vacío del extremo cercano | ✅ remate + puertas de cristal reflejados |
| 7.4.2 | Meter el pasillo en `Level_01` | ✅ 1360 piezas, medidas verificadas |
| 7.4.3 | Reubicar los objetos de lógica | ✅ spawn, pickups, lockers, checkpoint, waypoints, fin de nivel |
| 7.4.4 | Apagar el blockout gris | ✅ **desactivado, no borrado** |
| 7.4.5 | Cablear las 4 puertas de aula | ✅ con `AulaDoor`, no con `Door` (ver abajo) |
| 7.4.6 | Hornear NavMesh | ✅ vía colliders, no vía 1278 mallas |
| 7.4.7 | Afinar iluminación | ✅ **primer pase**, falta decidir baked vs realtime |
| 7.4.8 | Oclusión y batching | ⬜ pendiente medir FPS |

**Verificado:** Play sin un solo error ni warning; HUD, linterna, estamina y enemigo corriendo
dentro del pasillo.

### Nada de coordenadas a ojo

El mapeo Blender→Unity invierte Z, así que **el EXIT cae en −Z**. El script no lo asume: busca
el letrero, mide el bounds y expresa todo como *metros desde el extremo tapado*. Si el kit
cambia, las posiciones siguen cuadrando.

### Por qué `AulaDoor` y no `Door`

La hoja de la puerta está **horneada dentro de la malla del muro** (`WallBayDoor` es una pieza
con un solo material). No puede girar: si le pones `Door.cs` gira el muro entero.

`AulaDoor` (`Scripts/World/AulaDoor.cs`) es el trigger de interacción: hoy da prompt
*"Aula N (cerrada)"* y emite `door_locked_rattle` (el mismo tag que ya escucha la IA). Trae un
campo `escenaAula`: en la 7.5 se rellena y la puerta carga el aula de forma aditiva.

Si algún día se quiere que la hoja gire de verdad, hay que exportarla como pieza aparte desde
Blender (`SM_DoorLeaf.fbx`). Vale la pena hacerlo en la 7.5, que ya se vuelve a Blender.

### Dos bugs que aparecieron al mirar de cerca

**1. Todas las piezas rotadas estaban 180° mal.** Síntoma visible: el letrero del fondo se leía
**`TIX3`**, y las dos puertas de aula del arranque caían junto al pilar equivocado (el 2º en vez
del 1º), rompiendo la regla "salta 2 pilares" que es dato del edificio real.

Causa: `Rot()` en `Dev_SetupPasilloUTEZ.cs` reconstruía la rotación con `LookRotation` mirando a
dónde apunta el +Y de Blender. Eso deja un giro de 180° colado, porque el cambio de ejes
**invierte la quiralidad** (determinante −1) y la malla importada ya lo trae dentro. Lo correcto
es conjugar: `R_unity = Map · R_blender · Map⁻¹`. Corregido y comentado en el propio método.

Afectaba a bancas, extintores, letrero y bahías con puerta — todo lo que tuviera rotación.
**Si algún día se re-exporta el kit, esta corrección tiene que seguir ahí.**

**2. La pieza `EndCap` no cierra del todo la sección.** Entre el marco de las puertas y el muro
queda un hueco por el que se ve el skybox en cuanto miras de lado. Pasa en **los dos extremos**:
viene del kit, no del remate nuevo. Tapado por ahora con un fondo oscuro por fuera de cada
extremo (`Fondos`, sin collider, no toca el NavMesh). El arreglo bueno es ensanchar la malla en
Blender — anotado para la 7.5.

### Lo que quedó provisional

- **Los 5 lockers son cajas grises.** El pasillo real no tiene lockers; hacen falta como
  escondite (regla de la Fase 4.6: 1 sellado por cada 5). En la 7.5 hay que decidir si se
  cambian por un prop creíble de pasillo o se mudan dentro de las aulas.
- **La llave está tirada en el pasillo**, porque el laboratorio todavía no existe. Vuelve al lab
  en la 7.5 y el nivel recupera su loop de verdad.
- **La iluminación es un primer pase** (intensidad 0.85, rango 6, ambiente a noche). Los tramos
  oscuros ya vienen de la geometría: 14 de 48 lámparas están apagadas, así que **no se apagan
  luces** — la lámpara emisiva quedaría brillando sin luz.

---

## Fase 7.5 — Aula tipo + Lab de cómputo ✅ **HECHA (2026-09-09)**

**Fondo del edificio: 20 m** (medido por Oscar). De ahí sale todo lo demás:
20 − 4.5 del pasillo = 15.5, a repartir entre los dos lados → **aulas de 7.80 m de fondo**.
Ancho de sala 10.40 m, altura libre 3.05 m (la misma del pasillo, tiene que casar).

Todo el módulo es de 2.60 m: 3 módulos de fondo × 4 de ancho. La loseta es de **0.52 m**
(2.60 / 5) a propósito — con 0.45 los paneles horneados no casaban entre sí.

| Qué | Dónde |
| --- | --- |
| Modelo | `05-arte/blender/TN_UTEZ_Aulas.blend` |
| Kit | 18 piezas, 604 polígonos en total |
| Aula_101 | 131 objetos |
| Lab_Computo | **192 objetos, 11 146 polígonos** (versión 2026-09-10) |
| Vestibulo | 241 objetos |
| Texturas horneadas | 55 PNG (BaseColor / Normal / MetallicSmoothness + 1 Emission) |
| En Unity | `Scenes/Aula_101.unity` y `Scenes/Lab_Computo.unity`, aditivas |
| Menú | `Tools → TurnoNocturno → Aulas UTEZ → 1, 2, 3` (o `Todo`) |

**Verificado en Play:** al pulsar E en la puerta, la escena del aula se carga aditivamente y el
jugador aparece dentro; el trigger de vuelta lo saca y descarga la escena. Cero errores.

### Cómo se cruza la puerta (y por qué así)

La hoja de la puerta está horneada dentro de la malla del muro y su collider no tiene hueco,
así que **no se puede atravesar caminando**. `AulaDoor` carga la escena y **mueve al jugador
~1.7 m al otro lado del muro**. No es un teletransporte a otro sitio: las aulas están modeladas
pegadas al pasillo, **en las mismas coordenadas de mundo**, así que al cargarlas encajan solas.

Las otras **2 puertas siguen cerradas**: hacen falta 2 salas más. Con el kit ya hecho es
ensamblar y volver a exportar, no modelar de cero.

### Herramientas de pipeline que quedaron

Junto a los `.blend`, para que no se pierdan entre sesiones:
- `05-arte/blender/tnlib.py` — helpers de malla y materiales
- `05-arte/blender/bakelib.py` — horneado a texturas, con las trampas documentadas arriba del archivo

---

## Notas de la 7.5 (referencia)

**Cada aula es una escena aditiva** (decidido en la fase del pasillo): la puerta dispara la
carga. Ventaja doble — la escena del pasillo no engorda, y varias personas del equipo pueden
trabajar aulas distintas sin pisarse.

### Kit de aula (modular, se comparte con el lab)

De `08-interior/aulas-labs/` y `08-interior/pasillos/`:

- **Plafón suspendido**: rejilla T metálica + placas acústicas blancas, luminarias empotradas
  (dos tamaños) y **rejillas de clima** (cuadros oscuros con lamas). *Este kit sirve igual para el
  pasillo* — conviene hacerlo bien una vez.
- **Piso**: loseta blanca grande, junta oscura, brillo alto (refleja las luminarias).
- **Banda de ventanas alta** con marco negro — es **la misma banda oscura que se ve desde la
  fachada**. Cuadra interior y exterior de golpe.
- **Muro de acento vino** + pizarrón blanco + proyector colgado.
- Mobiliario: mesas largas grises con monitores, sillas de paleta de madera, sillas de oficina.
- **Gradas**: el lab de cómputo tiene el piso escalonado (`08-laboratorio-computo-gradas.jpeg`).
  Ojo con el NavMesh del enemigo ahí.

### Tareas

| # | Tarea | Estado |
| --- | --- | --- |
| 7.5.1 | Medir el fondo real del edificio | ✅ 20 m |
| 7.5.2 | Kit de plafón + piso + banda de ventanas | ✅ |
| 7.5.3 | Aula tipo | ✅ `Aula_101` |
| 7.5.4 | Lab de cómputo con gradas | ✅ **rehecho 2026-09-09** |
| 7.5.5 | Hornear + exportar + importar | ✅ |
| 7.5.6 | Carga aditiva desde la puerta + retorno | ✅ probado en Play |
| 7.5.7 | Poner lo que pide el GDD | ✅ la llave de L01 vuelve al laboratorio |
| 7.5.8 | Que el enemigo pueda entrar al aula | ⬜ **no hecho**, ver abajo |

**Truco de alcance que funcionó:** con **una** aula y **un** lab se cubren las 4 puertas —
se varían props, luces encendidas/apagadas y orientación. No hay que modelar 4 aulas distintas.

### El grid del interior: módulo 2.00 m, loseta 0.50 m

**Un aula abarca 2 crujías de pilar.** El pilar del pasillo va cada 7.00 m, así que un aula
mide **14.00 m** de largo. Con el módulo viejo de 2.60 eso no daba entero (14.0 / 2.6 = 5.38),
así que el kit interior se remoduló:

| Antes | Ahora |
| --- | --- |
| Módulo 2.60 m | **Módulo 2.00 m** |
| Loseta 0.52 m | **Loseta 0.50 m** — la misma del pasillo |
| Aula 10.40 × 7.80 | **Aula 14.00 × 8.00** (7 × 4 módulos) |
| Edificio 19.6 m de fondo | **19.95 m** |

Dónde cae cada sala, ahora sí alineado con los pilares (que están en y = ±3.5, ±10.5, ±17.5):

| Sala | Lado | Y | Puerta |
| --- | --- | --- | --- |
| `Lab_Computo` | izquierdo | −17.50 … −3.50 | y = −16.50 |
| `Aula_103` | derecho | −17.50 … −3.50 | y = −16.50 |
| `Aula_101` | derecho | −3.50 … 10.50 | y = +2.50 |
| `Aula_102` | izquierdo | −3.50 … 10.50 | y = +2.50 |

Remodular obliga a rehacer las piezas que dependen del módulo (piso, plafón, los tres muros,
faja, muro del pasillo) **y a rearmar todas las salas**, por la trampa de `commit()` de más
abajo.

### El laboratorio de cómputo (rehecho contra las fotos)

La primera versión tenía las gradas cruzadas, como un auditorio. En
`08-laboratorio-computo-gradas.jpeg` y `08-laboratorio-computo-filas.jpeg` se ve que son
**franjas a lo largo del aula** que suben hacia el muro de ventanas, y cada franja lleva una
fila larga de mesas.

| Dato | Valor |
| --- | --- |
| Sala | **8.00 × 14.00 m** (2 crujías de pilar) |
| Pasillo lateral | 2.50 m, del lado del corredor, a nivel de piso |
| Franja del fondo | 2.00 m, a todo lo ancho (extremo y = −3.50) |
| Filas | **3**, a niveles 0.00 / 0.20 / 0.40 — la primera al ras del piso |
| Fondo de grada | fila 1: 1.50 m · filas 2 y 3: **2.00 m (4 losetas)** |
| Puestos | **39** (13 por fila) + el del profesor |
| Cada fila | 2 en diagonal · hueco 0.45 · 9 en línea (4 mesas) · 2 en diagonal |
| Largo de fila | 9.82 m, **centrada**: 1.02 m libres en cada punta |
| Piezas nuevas | `BK_TV`, `BK_Claraboya`, `BK_GradasLab` rehecha |

**La mesa va al borde bajo de su grada y la silla con el monitor van DETRÁS**, no delante:
el alumno se sienta sobre su grada mirando pendiente abajo. La primera versión lo tenía al revés.

**El TV y el escritorio van en el muro largo del lado del pasillo** (x = −1.8355), que es al
que miran las filas: las gradas suben *alejándose* del corredor, así que el alumno se sienta
mirando pendiente abajo, hacia ese muro. En los muros cortos (los laterales, y = −17.50 y
y = −3.50) no los ve nadie — ahí los tenía puestos y estaba mal. Van más o menos a media
crujía (y = −7.50), con el locker al lado, tal como en `08-laboratorio-computo-gradas.jpeg`.
Y no lleva mesas sueltas ni bote de basura: eso me lo había inventado.

**Las filas no pueden tocar los muros de las puntas.** Con el ancho anterior el jugador se
quedaba encajonado en el extremo de la puerta. La fila se recortó (tramo recto de 4 mesas en
vez de 5, paso 0.72 y hueco 0.45) y se **centra** en el largo útil, así que quedan 1.02 m de
paso en cada punta. Comprobado en Unity con un barrido de `Physics.CheckCapsule` de radio
0.32 m: el pasillo lateral queda libre de z = 5.5 a z = 17.3 y la franja del fondo entera.

Las dos puntas de cada fila van **giradas 22° hacia el pasillo**, como en las fotos, y entre
la punta del lado de la puerta y el tramo recto queda un hueco de 0.55 m. Comprobado con
rayos en Play: el piso va 0.00 → 0.20 → 0.40 cruzando el aula.

**Orientación de los puestos:** cada mesa se apoya contra la contrahuella de la grada de arriba
y el usuario se sienta delante, mirando pendiente abajo. Por eso desde el pasillo se ven las
pantallas y los teclados quedan del lado del usuario, como en las fotos.

**Detalles que faltaban y ahora están:** la franja vino bajo la banda de ventanas (aparece en
todas las fotos de interior, y `BK_WallWin` la tenía lisa), la claraboya del plafón, el TV
grande del fondo y las rejillas de clima.

**El muro del TV es CLARO.** Lo tenía todo en vino; en las fotos es beige y el vino es solo la
columna del lado de las ventanas.

**Dos errores que destapó un primer plano:** la silla de oficina era un cajón, y su base de 5
aspas estaba desparramada — rotaba cada aspa alrededor de *su propio centro* en vez del eje, e
iteraba por caras, así que los vértices compartidos se rotaban dos veces.


**Los muros de linde van DENTRO de cada sala.** Ponerlos hacia afuera hace que dos aulas
contiguas se invadan 14 cm mutuamente en el linde que comparten (y = −3.50). Se notó porque el
muro trasero de `Aula_102` se tragaba entero el TV del laboratorio: el rayo de comprobación
golpeaba `Aula_102_Wall_068` en vez del TV. En Unity no se vería (las salas cargan por
separado), pero en Blender sí y además cada sala perdía 14 cm de fondo.

### Trampa nueva del pipeline

**Rehacer una pieza del kit con `commit()` deja huérfanas las instancias ya colocadas.**
`commit()` borra el datablock de malla, así que las salas que usaban esa pieza la pierden en
silencio: al tocar `BK_WallWin` y `BK_SillaOficina`, las tres aulas se quedaron sin sus muros de
ventana y sin la silla del profesor, y solo se notó al contar instancias en el export
(73 → 68). **Después de tocar una pieza compartida hay que rearmar TODAS las salas que la usen**,
no solo la que estabas editando.

### Lo que falta y hay que decidir: ¿el enemigo entra al aula?

Ahora mismo **no puede**. El NavMesh está horneado en `Level_01` y solo cubre el pasillo; las
escenas de aula no llevan NavMeshSurface, y aunque la llevaran **la puerta no tiene hueco
físico**, así que no habría por dónde pasar.

Hay dos caminos y es decisión de diseño, no técnica:
- **El aula es refugio**: el enemigo se queda fuera y te espera. Barato y da respiro al jugador.
- **El enemigo entra**: hace falta `NavMeshSurface` horneado en cada escena de aula y un
  `NavMeshLink` en la puerta. Más tenso, más trabajo.

### Cuatro cosas que se aprendieron (para no repetirlas)

1. **Escala negativa para espejear invierte las normales.** Las gradas del lab salieron con el
   sombreado del revés. Se arregla metiendo el signo en las coordenadas al construir la malla,
   no escalando después.
2. **`JsonUtility` de Unity no lee diccionarios.** El layout tuvo que reescribirse con `salas`
   como lista.
3. **Las herramientas MCP solo ven la escena activa.** Buscar un objeto de una escena cargada
   aditivamente devuelve vacío aunque exista: hay que activarla antes de consultar.
4. **Muro de fondo y muros laterales dejan un hueco de 14 cm en las esquinas.** Se ve el
   skybox de refilón. Tapado con una caja oscura por fuera (`Fondo_Exterior`); cuando exista el
   exterior de verdad (7.7), se quita.

---

## Fase 7.6 — Vestíbulo, escaleras y planta alta ✅ **HECHA (2026-09-09)**

Probado en Play de punta a punta: pasillo → vestíbulo → escalera → **planta alta**, las tres
escenas cargadas a la vez y sin un solo error.

| Qué | Dato |
| --- | --- |
| Vestíbulo (bloque central, rehecho 2026-09-16) | 256 objetos, 7 871 polígonos, 20.00 × 8.00 m, escena `Vestibulo.unity` |
| Planta alta del pasillo | 1 360 piezas a **+3.50 m**, escena `Pasillo_P2.unity` |
| Piezas nuevas del kit | escalera (tramo y descanso), barandal, muro cortina, acceso principal, mostrador, **locker**, muro contra el pasillo |
| Menú | `Tools → TurnoNocturno → Aulas UTEZ → 4 - Planta alta del pasillo (7.6)` |

**Altura de piso a piso: 3.50 m** (3.05 libres + 0.45 de entrepiso). Sale del exterior ya
modelado: dos plantas bajo el pretil de 7.80.

**La planta alta no se modeló.** Es el mismo `layout.json` del pasillo instanciado con un
desplazamiento en Y. Contenido casi gratis, y si el kit del pasillo cambia, la planta alta
se rehace con un clic.

> **Superado el 2026-09-16** — ver "Refactor del bloque central" más abajo. El vestíbulo ya
> no es una caja pegada al final del pasillo: es el bloque central del edificio, con el acceso
> en la fachada larga.

~~El vestíbulo va detrás del remate del pasillo, siguiendo `04-acceso-vestibulo-interior.jpeg`:
entras por las puertas de cristal y la escalera está ahí mismo, contra un muro cortina de doble
altura.~~ El hueco de la escalera sube hasta 6.55 m y desde la planta alta te asomas a él por
encima del barandal.

### Correcciones del 2026-09-10

**La boca del pasillo no lleva puerta.** Hasta ahora `TaparExtremo` reflejaba el remate del
EXIT *con sus puertas de cristal* en el extremo del vestíbulo, así que el pasillo tenía puerta
en los dos lados. El usuario lo corrigió: **solo la del fondo**. Ahora la sección la cierra el
`BK_MuroPasillo` del vestíbulo (16 m con un vano de 4.50) y desde el vestíbulo se ve el pasillo
de frente. Tres detalles que hubo que resolver:

- **La cámara limpiaba en azul.** Con `RenderSettings.skybox = null` la `PlayerCamera` seguía
  con `clearFlags = Skybox`, y el color de fondo del template es azul. Cualquier hueco lo
  enseñaba (es el mismo bug de la franja azul de la escalera). Ahora limpia a negro casi puro:
  un hueco lee como oscuridad, que es lo que toca de noche.
- **Sin el remate, el jugador se caía por la boca** mientras el vestíbulo no está cargado. Se
  puso `Tope_Cercano`, un `BoxCollider` invisible de 5.2 × 4 × 0.2 en z = 17.86.
- **El tope va DETRÁS del trigger de la puerta.** El `Interactor` lanza un rayo desde la cámara
  y se queda con el primer impacto; un collider por delante mataría el prompt de "Entrar al
  vestíbulo". El trigger acaba en z = 17.78, el tope empieza en 17.76 → el rayo pega antes en
  el trigger. Comprobado con raycast.

**La escalera se movió a la mitad oeste** *(superado el 2026-09-16: ahora va al fondo del
bloque central)*. Estaba en la mitad contraria; el usuario señaló el
fondo que se ve de frente al salir del pasillo. En Unity el hueco pasa de x [0, 6] a
x [−6, 0] (en Blender, i = 1,2,3 → i = 4,5,6). Con la escalera ahí, el mostrador, el bote y el
locker se pasan al lado libre, y el acceso principal baja de la crujía 5 a la 2 para no dar
contra el hueco.

**Es una TRASLACIÓN de 6 m, no un espejo.** La escalera es quiral: espejarla la haría girar a
la derecha, que es justo lo que se corrigió antes. Verificado con raycast en Unity —subiendo
por x = −1.4 llega al descanso a 1.75 y vuelve por x = −4.3 hasta 3.50: sigue girando a la
**izquierda**.

### Refactor del bloque central (2026-09-16)

**Qué estaba mal.** El vestíbulo era una caja de 16 × 8 m pegada *al final* del pasillo, con el
acceso mirando en el eje del pasillo. Visto desde afuera (Blender), la entrada quedaba en la
fachada **corta** y las dos filas de aulas salían hacia atrás como dos alas. En el edificio real
no es así:

- `04-acceso-principal-frontal.jpeg` / `-utez-logo.jpeg`: la entrada está en la fachada
  **larga**, la de los paños vino y las aletas beige.
- `04-acceso-vestibulo-interior.jpeg`: desde el lobby, al fondo está la **escalera**, y el
  pasillo de las aulas (el nuestro, con los pilares rojos) sale a la **izquierda**.
- `04-acceso-escaleras-interior-arriba.jpeg`: la escalera sube hacia la fachada trasera, que
  es vidrio de doble altura; el tramo de vuelta queda a la izquierda.
- `04-escaleras-descanso-superior.jpeg`: arriba, el hueco va entre dos muros, con el tramo de
  vuelta pegado al de la izquierda.

El esquema del usuario (recuadros sobre el Blender): a la izquierda del acceso, **Lab al frente
(amarillo) · pasillo (naranja) · aula atrás (azul)**.

**Lo que ya estaba bien y no se tocó.** El pasillo y las aulas ya tenían esa relación: el Lab
está del lado de la fachada (sus ventanas dan a +X de Unity) y es la primera sala junto al
bloque; Aula_103 es la primera del lado de atrás. Lo único mal era el bloque de la entrada.

**El bloque nuevo** ocupa todo el fondo del edificio, en línea con el ala:

```
              y = -17.75 (boca del pasillo de aulas)
   x -9.84 .. -3.84   LOBBY     en línea con el Lab        acceso de 4 m en x = -9.84
   x -3.84 ..  4.16   CRUCE     el pasillo lo atraviesa    cancel de vidrio en x = -3.84
   x  4.16 .. 10.16   ESCALERA  en línea con las aulas     vidrio doble altura en x = 10.16
              y = -25.75 (ala norte, Soporte y Sistemas: cancel cerrado)
   (coordenadas de Blender; Unity = -x, z, -y)
```

- **Escalera girada −90°, no espejada.** Sube hacia el fondo; el tramo de subida cae del lado
  norte y el de vuelta del lado del ala, así que mirando al fondo la media vuelta es a la
  izquierda, como en la foto. Hueco de 3 × 3 módulos pegado al lado del ala; del lado norte
  queda una franja de 2 m con piso arriba y abajo.
- **Cancel del lobby** con dos puertas abiertas (se cruza) y dos fijos. Su vidrio va en pieza
  aparte (`BK_CancelVidrio`, `BK_CancelVanoVidrio`) con Lit transparente: cada pieza sale de
  Blender con **un** material y el vidrio horneado es opaco — el cancel tapaba la vista al
  cruce, que es justo lo que se ve en la foto.
- **Ala norte cerrada** con cancel opaco y pilares vino (`08-vestibulo-soporte-sistemas.jpeg`).
  Desde el pasillo, al fondo del cruce se ven esas puertas.
- **Planta alta**: el cuarto sobre el lobby queda cerrado (muro en x = −3.84); el resto es el
  descanso de arriba, con el hueco protegido.
- **`BK_BarandalHueco`**: una sola pieza a medida en coordenadas de mundo. Los módulos de
  1.30 m no daban las longitudes del hueco y encimarlos parpadea. De paso quedó bien el
  barandal del descanso: los 4 módulos viejos estaban girados 90° (perpendiculares al borde).
- **Muro cortina a 2.00 m** (era de 2.60 colocado cada 2.00: se encimaba 67 cm) y **acceso de
  4.00 m** centrado en el lobby.
- **Luces en damero**: 29 puntuales en vez de 51.

**Verificado en Unity**, con el `CharacterController` real del jugador (h 1.8, r 0.35, step 0.3):

| Recorrido | Resultado |
| --- | --- |
| cruce → tramo 1 → descanso | llega a y = 1.83 |
| descanso → tramo 2 → planta alta | llega a y = 3.58 |
| planta alta → boca del pasillo de arriba | libre hasta el trigger `Subir_Pasillo` |
| lobby ↔ cruce por cada puerta del cancel | pasa en los dos sentidos |
| contra un fijo del cancel | se detiene en x = 3.35 |
| destino de `Bajar_Vestibulo` (0, 3.50, 19.60) | piso libre — **arregla el P0 de la auditoría** |

**Piezas y scripts**: `05-arte/blender/salas/09_kit_bloque_central.py` (piezas),
`04_vestibulo.py` (armado, reescrito), `10_hornear_bloque_central.py`. En Unity se agregaron las
piezas a `Dev_SetupAulasUTEZ.Piezas`; `CancelVano` y `BarandalHueco` van con `MeshCollider`
(con caja, el cancel tapaba el paso y el barandal tapaba la escalera entera). Respaldo del blend
antes del cambio: `05-arte/blender/_respaldos/TN_UTEZ_Aulas_2026-09-16_antes-bloque-central.blend`.

**Orden para rehacerlo:** Blender `09` → `04` → `10` → `08`; copiar FBX + PNG; Unity
`Aulas UTEZ` 1 → 2 → 3 → **4** (el 4 vuelve a poner `Subir_Pasillo` en el vestíbulo; si no se
corre, la escena nueva se queda sin subida).

**Pendiente para la 7.7.2 — el exterior NO cuadra todavía** *(resuelto en Blender: el usuario
eligió el camino 1; ver la sección siguiente)*. El exterior mide 14.2 m de fondo y
35.2 m de largo, con el acceso en la crujía y ∈ [0, 3.5] y sólo **5 crujías** (17.5 m) del lado
del letrero. El interior mide **20 m** de fondo y el ala de aulas **35.5 m** (10 crujías) más el
bloque de 8 m. Para juntarlos hay dos caminos:

1. crecer el exterior: fondo 14 → 20 m y el ala del letrero de 5 a 10 crujías, o
2. acortar el pasillo a **8 crujías (28 m)**: es justo donde ya terminan las aulas (los últimos
   7.25 m del lado del EXIT no tienen sala), y en `02-fachada-larga-perspectiva.jpeg` se cuentan
   7–8 aletas del acceso al final. Toca el layout de gameplay de Level_01.

Orientación entre los dos archivos: el interior está girado **180°** respecto del exterior (su
fachada de acceso mira a −X de Blender; la del exterior a +X). Es giro, no espejo: en los dos,
mirando la fachada desde afuera, el ala de aulas queda a la izquierda.

### Acabados del pasillo, pilares vino y exterior crecido (2026-09-16, 2a parte)

El usuario comparó en Unity el cruce con el pasillo: *el piso, el techo y las paredes del
pasillo están mucho más detallados*. Pidió tres cosas: que todo tome esos acabados, que los
pilares naranjas del pasillo sean los rojos (vino) del bloque central, y **crecer el exterior**
(camino 1 de la sección anterior).

**1. Las luces de TODAS las escenas de aulas estaban bajo el piso — desde la 7.5.** Era la causa
principal de que se vieran peor. `BK_LampOn` tiene el origen en el piso y la lámpara modelada a
~3 m; `Dev_SetupAulasUTEZ.Luces()` ponía la luz en el origen menos 12 cm. Resultado: luces a
y = −0.12 (y a 3.38 en la planta alta, dentro de la losa) que alumbraban el plafón desde abajo y
dejaban el piso sin luz directa. En el pasillo están a 3.07, justo bajo el plafón: por eso allá
el piso brilla y el techo se ve oscuro y moteado. Ahora la luz va 1.5 cm bajo la lámpara real
(bounds de su renderer), con la intensidad del pasillo (0.85). El vestíbulo volvió a **una luz
por plafón** (57; el renderer es Forward+).

**2. Acabados del pasillo en aulas, lab y bloque central** (`salas/11_acabados_pasillo.py`).
Se traen los materiales procedurales del kit del pasillo (`Mat_UTEZ_FloorTile`, `Grout`,
`CeilingTile`, `CeilingGrid`, `WallBeige`, `Baseboard`) y se ponen en `BK_Floor`, `BK_Ceil`,
`BK_Wall`, `BK_WallWin`, `BK_WallVino` (zoclo), `BK_Faja`, las huellas de la escalera y las gradas.
Solo se cambian **ranuras** de material: la geometría no se toca y las instancias no se orfanan.

- El pasillo arma el piso con losetas sueltas de 0.49 y una junta debajo; aquí la junta se dibuja
  con la rejilla procedural de 0.50 (color, rugosidad y hundido de `Mat_UTEZ_Grout`).
- La variación por loseta del pasillo sale de `Object Info > Random`, que en una losa de 16
  losetas da **un** valor: se cambió por ruido blanco sobre la celda de 0.50.
- **Resolución.** La loseta del pasillo está horneada a ~1000 px/m y `BK_Floor` lo estaba a 256.
  Piso, plafón y muros van ahora a 2048. Y se quitaron las caras que nunca se ven
  (`salas/12_caras_ocultas.py`): la cara de abajo del piso y la de arriba del plafón se llevaban
  **la mitad del atlas**. Con eso la loseta quedó en ~960 px/m.
- **Gradas del lab:** encima llevan losas `BK_Floor` (1 mm arriba); el volumen de la grada queda
  como colisión. Antes eran 4 × 12 m en una sola textura.
- **Muro del cruce:** la pieza de 20 m (`BK_MuroPasillo`) se retiró; ahora son módulos `BK_Wall`
  escalados 1–3 % a lo largo. Para eso el export y `Dev_SetupAulasUTEZ` aceptan `escala` por
  instancia (Blender x, y, z → Unity x, z, y; la rotación ya va en el root del prefab).
- `BK_Faja` se hornea a 3.05 de altura: `WallBeige` oscurece los primeros 0.85 m sobre el piso
  (usa Z de mundo) y la faja no está al ras del piso.

**3. Pilares.** El prefab `PillarRed` del pasillo ahora se arma con `SM_PilarVino` +
`Mat_Aula_PilarVino` (`Dev_SetupPasilloUTEZ.Sustitutos`, menú `Pasillo UTEZ/5`). Como es el
prefab, cambian solos Level_01, Pasillo_P2 y la escena de arte. `BK_PilarVino` pasó a 3.10 de alto
como el del pasillo. **Trampa:** el pilar del pasillo tiene el origen al CENTRO (el layout lo pone
a 1.55 m) y el de aulas en la BASE; sin un desfase de −1.55 en el prefab el pilar quedaba flotando
y por debajo se veía lo de atrás.

**4. Exterior crecido** (`exterior/01_crecer_d4.py`, corre sin interfaz). Fondo 14 → 21 m y lado
del letrero de 5 → 11 crujías (testero sur de y = −17.5 a −38.5). Testeros y azotea se ensancharon
moviendo sus vértices extremos; la fachada trasera y sus reflectores se fueron 7 m atrás; 6 crujías
nuevas por lado siguiendo el ritmo ciega-abierta-abierta de la trasera. Todo el jardín del sur
(andador, terrazas, muros de piedra, rampa, escaleras, palmas, punto de reunión, cajones: 63
piezas) se recorrió 21 m al sur; lo que cruza el corte (terreno, pasto y andador del frente, muros
del frente) se estiró; la franja del frente se continuó copiando su propio patrón (19 piezas). La
palma que ya se metía en la trasera se movió detrás de la fachada nueva. Respaldo:
`_respaldos/TN_UTEZ_Docencia4_Exterior_2026-09-16_antes-de-crecer.blend`.

Encaje con el interior: **ext = giro 180° (int) + (−10.3255, −20.0)**. Deja la cara exterior del
muro de fachada del interior en la cara interior de la bahía (x = −0.35), el fondo del bloque
central a 2 cm de la bahía trasera, el remate del pasillo 30 cm antes del testero sur, el acceso
principal en el centro de la bahía de acceso (y = 1.75) y el acceso lateral en el eje del pasillo
(x = −10.33). **El interior todavía no se movió a ese origen** — eso es la 7.7.2 en Unity.

**Verificado en Unity** (CharacterController del jugador): la escalera sube a 3.58; las dos
puertas del cancel se cruzan en los dos sentidos; desde el cruce hacia el pasillo el jugador se
detiene en el tope (z = 18.39); contra los módulos de muro se detiene en z = 18.18; el destino de
bajar de la planta alta sigue libre.

**Pendiente visible:** el sofito de la escalera lleva la loseta del piso (se ve como un techo de
losetas); el diseño de la escalera sigue esperando las fotos. El piso del pasillo está 4 cm más
alto que el de las salas (el kit del pasillo pone la loseta de 0 a 0.04): en la boca se nota un
escalón mínimo. *(El escalón se resolvió en la 3a parte: las salas ya usan la loseta del pasillo.)*

### Piso y plafón iguales al pasillo, gradas con paso y claraboya (2026-09-16, 3a parte)

El usuario, con capturas: el techo y su luz seguían distintos (*en el pasillo la luz se ve dentro
del techo*), el piso mejoró pero seguía distinto, y en el lab su personaje no pasaba entre los tres
niveles de piso. Pidió más espacio sin quitar nada.

**1. Por qué el plafón del pasillo se ve así.** Cada placa (0.49, de 3.0775 a 3.1025) tiene encima
la retícula: un plano gris a 3.10–3.12 que asoma por la junta de 1 cm. La lámpara (0.48) queda al
ras y **tapada por su propia placa**. Lo que se ve como "luz dentro del techo" es el punto de luz a
3.068, 1 cm bajo la placa, que la ilumina en círculo. Una losa horneada de 2 m no puede imitar eso.

**2. Se usan las piezas del pasillo** (`Scripts/Editor/Dev_LosasPasilloUTEZ.cs`, nuevo). Cada sala
exporta en `layout_aulas.json` una lista de `losas`: rectángulos de piso o de plafón con su nivel,
sus huecos y, en las gradas, la nariz como polilínea. `BK_Floor`, `BK_Ceil`, `BK_LampOn` y
`BK_LampOff` se siguen poniendo en Blender (para ver la sala), pero Unity no los usa. En Unity:

- Cada losa se parte en trozos convexos y cada trozo se llena con `FloorTile` / `CeilingTile` en
  la **retícula del pasillo** (juntas en múltiplos impares de 0.25). En la boca del vestíbulo y en
  las puertas las juntas siguen de largo. La junta y la retícula son los planos del pasillo,
  escalados a cada trozo.
- Las losetas del borde **se cortan con planos**, no se escalan: conservan su textura y llevan
  tapa en el corte (se ve en las narices diagonales de las gradas).
- Todo queda en 4 mallas por sala más una de colisión (`Art/Models/AulasUTEZ/Generados/`, unos
  30 MB en total). La colisión de las gradas es maciza desde el piso.
- Las lámparas de Blender se cambian por `CeilingLampOn` / `CeilingLampOff` del pasillo, en la
  placa libre más cercana. Si caen sobre un clima o sobre la claraboya, se recorren (3 en el
  vestíbulo y 1 en el lab). La luz queda a 3.068, con 0.85 y rango 6, igual que en el pasillo.
- La junta y la retícula usan copias sin AO ni normal (`Mat_Aula_JuntaPasillo`,
  `Mat_Aula_ReticulaPasillo`). Esos mapas están horneados con las losetas del pasillo, así que
  escalados marcarían juntas que no existen. El AO de URP solo afecta la luz ambiental, que aquí
  es casi cero.
- **Alturas.** El piso queda a 0.04, como el del pasillo, así que **se acabó el escalón de 4 cm**
  en la boca y en las puertas. Por eso lo que se apoya en el piso sube 4 cm y lo que cuelga del
  plafón (climas y proyector) sube 2.75 cm (`Dev_SetupAulasUTEZ.Ajustes`). Los plafones pasan por
  encima de los muros exteriores, igual que el del pasillo sobre los suyos: el muro llega a 3.05
  y la placa está a 3.0775, y sin eso quedaba una rendija hacia afuera.
- Las aulas se enciman con la columna de losetas del pasillo que pasa bajo su muro
  (x 1.84..2.25). Son las mismas losetas en el mismo lugar y no se nota nada.

**3. En el lab el jugador no pasaba, por dos causas.**

- Las mesas en diagonal de las gradas 2 y 3 **salían 52 cm por fuera de la nariz** de su grada.
  Flotaban sobre el paso de la fila de abajo y lo tapaban en los dos extremos. En
  `08-laboratorio-computo-gradas.jpeg` el borde de la grada sigue a las mesas. Ahora la nariz es
  una polilínea: recta, diagonal paralela a las alas y otra vez recta hasta los muros.
- La silla de oficina tenía una caja de 0.60 (la de la estrella). Ahora su colisión es una
  cápsula de r 0.22 (asiento y respaldo) y la silla va metida bajo la mesa, 0.40 detrás de su
  centro (antes estaba a 0.95 y luego a 0.65).

| Medida | Valor |
| --- | --- |
| Aisle del frente | 1.70 (1.02 libres junto al escritorio del profesor) |
| Gradas | 2.10 cada una, a 0.20 y 0.40 |
| Paso tras las sillas, tramo recto | **1.08 m** en las tres filas |
| Paso tras las sillas, alas | **0.93 m** |
| Lo que pide el jugador | 0.82 junto a una grada, 0.86 entre dos obstáculos |
| Extremos de las filas | 1.32 m libres |

Se conservan los 40 puestos, las 19 mesas, la TV, el escritorio del profesor, el locker y los
climas. `BK_GradasLab` ya solo trae los peraltes: la huella la ponen las losetas. Los peraltes se
parten en tramos sueltos de 1 m para que el horneado (2048) no salga borroso; un peralte de 13 m
en una sola isla de UV se llevaba todo el ancho del atlas.

**4. La claraboya era una caja maciza.** Desde abajo se veía un cuadro negro, y con el hueco del
plafón nuevo asomaban las puntas de un rombo. Se rehízo (`salas/13_claraboya.py`) como en
`08-laboratorio-computo-claraboya.jpeg`: hueco de 2 × 2 placas centrado en una junta, marco de
1.10, paredes de 30 cm y una pirámide de vidrio con cruz que brilla. Se modela ya a la altura del
plafón del pasillo, así que en Unity no se le suma nada.

**5. Dos cosas de las aulas.** El bote de `Aula_103` estaba **en la puerta**; ahora va en la
esquina de las ventanas. El punto de llegada de las aulas caía encima de una silla; ahora está en
x = 2.75, entre el muro del pasillo y la primera columna de sillas, fuera del trigger de salida.
El del lab pasó a (−2.95, −16.75).

**Verificado** con el CharacterController del jugador:

- el paso tras las filas 1, 2 y 3 en el tramo recto;
- la fila 1 por las dos alas hasta los extremos;
- subir y bajar las gradas por los dos extremos;
- el aisle completo, pasando el escritorio del profesor;
- las aulas desde su punto de llegada;
- el cancel del lobby por sus dos vanos;
- la escalera de subida y de bajada (el piso de arriba queda a 3.54).

Los 11 destinos de puerta quedan libres. Capturas en `05-arte/exports-unity/TN_UTEZ_Losas_*.png`.

**Nota de gameplay:** `Pickup_Key_Aula` (de Level_01) quedó sobre la grada 2, junto a la nariz y
bajo el borde de una mesa. Se alcanza desde el paso de la fila 1. *(Se movió en la 4a parte.)*

### Lab: paso transversal, TV fuera del pilar y gradas hasta el fondo (2026-09-16, 4a parte)

El usuario pidió tres ajustes con capturas del juego:

1. **El hueco entre las 2 mesas en diagonal y las 4 en línea** le gusta, pero tiene que caber
   el personaje.
2. **La TV se veía atravesada por el pilar** (el pilar vino del pasillo está en y = −10.5,
   justo al centro del lab, y ahí estaba la TV). Además, entre el escritorio del profesor y las
   computadoras de enfrente había muy poco espacio; pidió 1 o 2 losetas más.
3. **Al fondo quedaba una franja plana grande** (1.40 m), donde además no se veían las gradas.
   Sugirió usar ese espacio para el punto 1.

Qué se hizo (`salas/03_lab_computo.py`):

- **Sin franja plana.** Las gradas llegan hasta el muro del fondo, como del lado de la puerta.
  Las filas crecen 1.25 m y el hueco pasa de 0.45 a **1.70 m** (1.57 libres, porque la esquina
  de la mesa del ala entra 13 cm). Queda un **paso transversal** que cruza las tres filas: se
  baja o se sube de grada en grada por el mismo hueco.
- **TV y escritorio del profesor en la crujía de la puerta**, centrados en el paso transversal
  (y = −13.85; el pilar queda a 3 m y el marco de la puerta a 1.3 m). Delante del profesor ya no
  hay computadoras: **3.17 m libres** hasta la nariz de la grada 2 (antes 1.02). La mesa del
  profesor es la de alumno escalada a 1.40 × 0.60, así sus esquinas quedan a 1.07 m de la mesa
  del ala (con la de 1.60 × 0.70 eran 0.94).
- **Extremos de las filas**: 1.18 m del lado de la puerta y 1.47 al fondo. Con las filas
  centradas, entre el ala del fondo y el locker quedaban 0.84 m, menos de lo que pide el
  jugador; así quedan 0.98.
- **Locker** en la esquina del fondo del aisle, de espaldas al muro. En su sitio de antes
  tapaba el aisle (el ala del fondo ahora llega más lejos) y se metía 4 cm en el muro.
- **Llave** (`Pickup_Key_Aula`, `Dev_SetupPasilloLevel01.cs`): en x = 5.70 quedaba medio fuera
  de la nariz de la grada 2. Pasó a x = 7.20, al centro del paso de la fila 2, sobre la misma
  grada. Se movió también en Level_01.

Los pasos tras las filas no cambian (1.08 m en el tramo recto y 0.93 en las alas).

**Verificado** con el CharacterController del jugador:

- el paso transversal de la grada 3 al aisle y de vuelta;
- las tres filas en el tramo recto;
- la fila 1 por el hueco y el ala de la puerta hasta el aisle;
- la fila 1 por el ala del fondo, pasando junto al locker;
- el aisle completo, pasando el escritorio del profesor;
- subir y bajar las gradas por los dos extremos;
- la fila 2 desde el hueco hasta el extremo del fondo.

El destino de la puerta sigue libre. Capturas: `05-arte/exports-unity/TN_UTEZ_Lab_*.png`
(`TN_UTEZ_Lab_planta.png` es la vista de arriba sin plafón).

**Trampa que volvió a salir:** el 03 rehace `BK_GradasLab` con `commit()`, así que después de
cada corrida del 03 hay que hornear las gradas otra vez antes del 08 (`SOLO = "BK_GradasLab"`).

### Lab: segundo paso transversal (2026-09-17)

El usuario pidió que las dos computadoras en diagonal del **otro** extremo se separaran del
tramo recto igual que las del lado de la TV. Con el espacio de la 4a parte no alcanzaba para
dos huecos de ~1.2 m, así que se reacomodó la fila completa (`salas/03_lab_computo.py`,
respaldo en `_respaldos/03_lab_computo_antes_hueco_b.py`):

- **Dos pasos:** A = 1.25 m (el de la TV, 1.12 libres) y B = 1.15 m (1.02 libres).
- **Mesas de las alas a 1.40 m** en vez de 1.60 (la de alumno escalada en X). Sus dos
  equipos se corren hacia el centro de la mesa (`SESGO_EQUIPO`) para no quedar en la orilla.
- **Filas centradas** entre los dos muros: 1.16 m en cada extremo (1.03 libres).
- **TV y profesor** siguen centrados en el paso A (y = −14.27). La mesa del profesor pasó a
  **1.20 × 0.60**; su esquina queda a 1.02 m de la mesa del ala.
- **El locker** se fue al paso B, contra el muro del pasillo (y = −6.67): el aisle le deja
  1.19 m.

**Verificado** con el CharacterController en las tres filas y por los dos pasos, subiendo y
bajando gradas. Las gradas se hornearon otra vez (el 03 las rehace con `commit()`).
Capturas: `05-arte/exports-unity/TN_UTEZ_Lab_pasoB_*.png` (`_planta` es la vista sin plafón).

### Cuatro cosas que salieron mal y qué las causaba

**1. Todo lo secundario se veía amarillo.** El más gordo, y venía de la 7.5 sin que se notara.
Las piezas llegaban a Unity con **una submalla por material de Blender** (hasta 5 en
`WallBayDoor`), y el código solo asignaba el material horneado a la ranura 0. En la 7.5 no
cantaba porque Unity rellenaba las demás con materiales sacados del FBX; al meter las aulas
en el importador (`materialImportMode = None`) esas ranuras se quedaron vacías.
Arreglado **en el origen**: al exportar se colapsa cada pieza a un solo material, como ya hacía
el kit del pasillo. 24 de 26 piezas tenían más de uno — o sea que además eran 2–5 draw calls
por objeto. El colapso se hace sobre una copia, para no perder los materiales del `.blend`.

**2. Los barandales flotaban.** Los puse como pieza suelta rotada "a la pendiente" y quedaron
en el aire. Ahora el barandal va **dentro de la malla de la escalera**: no hay nada que
cuadrar a mano.

**2 bis. La escalera estaba mal de forma (corregido el 2026-09-09).** La hice como un tramo
recto con un descanso a media altura. **Es una escalera en U** (media vuelta): dos tramos
paralelos en sentido contrario con el descanso contra la fachada acristalada.

Se ve en `04-escaleras-descanso-superior.jpeg` (desde la planta alta, el hueco entre los dos
pretiles) y en `_descartadas/WhatsApp Image 2026-09-08 at 2.21.47 PM (4).jpeg`: subiendo el
primer tramo, arriba a la izquierda aparece **el sofito inclinado del tramo de vuelta pasando
por encima**. Eso solo pasa en una U.

Cómo quedó, y de dónde salen los números:

| Dato | Valor |
| --- | --- |
| Tramos | 2 de 10 peraltes, huella 0.29 / peralte 0.175 |
| Ancho de tramo | **2.40 m** cada uno (en las fotos son anchos) |
| Ojo entre tramos | 0.25 m |
| Huella total | 5.05 m de ancho × 4.55 m de fondo |
| Descanso | 2.30 m de fondo, a 1.75 m, **llega hasta la fachada** |

**Sentido del giro:** subiendo el primer tramo, la media vuelta queda a la **IZQUIERDA**.
La primera versión la tenía a la derecha. En Unity el tramo de subida está en X ~3.95..6.35 y
el de vuelta en X ~1.30..3.70; si alguien vuelve a exportar la pieza y sale al revés, es que
se intercambiaron los dos carriles en el eje X local.

Otras dos que cayeron con eso:

- **El barandal del descanso no existía.** Lo había escrito con `y0 == y1`, es decir un tramo
  de longitud cero: no generaba geometría y dejaba **1.75 m de caída sin proteger** a los dos
  lados del descanso. Además el descanso se quedaba a 65 cm de la fachada, con el hueco abierto.
  Ahora el descanso llega al muro y los dos lados llevan barandal.
- **El barandal de planta alta no llevaba zócalo.** En
  `04-escaleras-descanso-superior.jpeg` se ve claramente el bordillo de concreto bajo el vidrio.
  `BK_Barandal` se rehízo con el mismo perfil que el de la escalera: zócalo, tubo bajo, vidrio
  oscuro y tubo alto.
| Hueco en la losa | 2 × 2 módulos (5.20 × 5.20 m), **separado de los muros** |
| Vestíbulo | 15.60 × 7.80 m (6 × 3 módulos) |

**El hueco NO va pegado a la pared.** En la primera versión el vestíbulo era de 5 módulos y la
escalera quedaba a 15 cm del muro oeste: se veía todo encimado. Ahora son 6 módulos y queda un
módulo entero (2.60 m) de piso entre la escalera y el muro.

**El barandal del borde norte solo cubre el arranque del tramo de subida.** Donde DESEMBOCA el
tramo de vuelta va libre, o el jugador no puede salir de la escalera — pasó exactamente eso al
invertir el giro y no mover el barandal con él. Comprobado con rayos: paso libre en todo el ancho.

**Es UNA sola pieza** (`BK_EscaleraU`, 471 polígonos). Montarla por partes fue justo lo que
descuadró los barandales la primera vez.

El barandal sigue las fotos: **pretil bajo de concreto**, vidrio oscuro encima, y tubo vino
arriba con otro tubo bajo el vidrio. No es un barandal de balaustres.

Al meterla salieron dos cosas más, ambas del entrepiso:

- **Faltaba el canto de losa.** Los muros del kit miden 3.05 y el piso a piso es 3.50, así que
  quedaba una **ranura de 45 cm abierta en todo el perímetro** del vestíbulo por la que se veía
  el fondo de cámara: una franja azul cruzando la escalera. Se cierra con `BK_Faja`, una pieza
  de 2.60 × 0.45 que va a z=3.05 en fachada, laterales y muro del pasillo.
- **La caja `Fondo_Cercano` de la 7.4 estorbaba.** Era la que tapaba la fuga de skybox del
  remate del pasillo; mide 8 × 7 × 3.4 m y con el vestíbulo detrás quedaba **dentro de él**,
  atravesando la escalera. Se eliminó: ese extremo ya lo cierra la escena del vestíbulo. La del
  extremo del EXIT sigue haciendo falta.

**3. Cambiar de planta no subía al jugador.** `AulaDoor` conservaba la altura actual al cruzar
—correcto mientras todo pasaba en el mismo piso—, así que cargaba la planta alta y te dejaba
abajo. Ahora usa la cota del destino y el CharacterController asienta solo.

**4. El vestíbulo salió negro en el primer render**: se me olvidaron las luminarias, y encima
había dejado el hueco de la escalera sin techo por arriba.

### Lo que también entró aquí

- **Las 4 puertas del pasillo ya llevan a algún sitio**: `Aula_101`, `Aula_102`, `Aula_103` y
  `Lab_Computo`. Ninguna queda cerrada.
- **Los lockers ya no son cajas grises**: hay un armario metálico horneado (`BK_Locker`).
  *(Desde 2026-09-17 los escondites usan los casilleros de Blender: ver "Objetos del juego".
  `BK_Locker` se queda como mueble en el lab y el vestíbulo.)*
- La llave de `Level_01` está dentro del laboratorio.

**Ojo con el orden de los menús:** `Pasillo UTEZ/4` vuelve a crear las puertas y las deja
cerradas. Después hay que correr siempre `Aulas UTEZ/3` o no se podrá entrar a ninguna.

---

## Fase 7.6 — notas de referencia

Lo que convierte el pasillo en un *edificio*. Refs: `04-accesos-escaleras/`.

- **Vestíbulo**: puertas de cristal de doble hoja con marco oscuro, piso de loseta blanca,
  plafón, mostrador. `04-acceso-vestibulo-interior.jpeg` muestra que **la escalera está justo
  al entrar** y los pasillos salen a los lados.
- **Escalera**: peldaños de loseta, **barandal tubular vino con paneles de vidrio**, muro cortina
  de piso a techo con montantes negros mirando al estacionamiento.
- **Planta alta**: el mismo kit de pasillo con otra iluminación y otros props. Contenido casi
  gratis: duplica el espacio jugable sin modelar un pasillo nuevo.

Esto además **cierra el vacío negro** de 7.4.1 con geometría de verdad, y da el punto por donde
Level_03 sale al exterior.

---

## Objetos del juego hechos en Blender ✅ **HECHA (2026-09-17)**

El usuario mandó hojas de referencia y pidió rehacer "muchísimo mejor" los objetos del juego:
el casillero (**dos**: uno que el monstruo revisa y otro, con otro diseño, que no puede abrir),
la linterna, su batería, la llave de las aulas y los lanzables (libro de texto, material de
laboratorio de vidrio, grapadora vintage de metal, teclado viejo y taza de cerámica rota).

Todo vive en `05-arte/blender/props/` (ver su `LEEME.md`) y en Unity lo arma
`Dev_SetupPropsUTEZ.cs` (`Tools → TurnoNocturno → Props UTEZ`).

| Pieza | Triángulos | Textura |
| --- | --- | --- |
| Casillero normal | 997 | 2048 |
| Casillero sellado | 5 604 | 2048 |
| Linterna + mica | 3 908 + 394 | 2048 + 256 |
| Batería | 884 | 1024 |
| Llave | 1 629 | 1024 |
| Libro / grapadora / teclado / taza | 2 432 / 536 / 1 286 / 1 736 | 1024 |
| Matraz + líquido / matraz roto / taza rota | 1 826 + 380 / 752 / 922 | 512 |

**Cómo entró al juego sin cambiarle el dueño a la lógica** (los scripts solo ganaron campos
opcionales):

- `Locker_HideSpot` lleva los dos modelos. `SealedLockerDirector` sigue eligiendo el sellado
  al empezar (1 de cada 5) y `HideSpot` enciende `Visual_Sellado` en lugar de teñir de rojo;
  la esfera roja ya no se pone si hay modelo sellado. Las cajas grises quedan solo como
  colisión. La rejilla de la puerta tiene lamas de verdad a la altura de la cámara del
  escondido: se ve hacia afuera entre ellas.
- **Level_01:** los 5 casilleros se reparten con un buscador de huecos que esquiva pilares,
  vanos de puerta, bancas, extintores, la terminal y los pickups (antes Lab_02 atravesaba el
  pilar de z = 3.5 y Lab_03 tapaba la puerta de Aula_102). La espalda ya no se mete 6 cm en el
  muro (x = ±1.37). Se quitó el armario del kit de aulas que colgaba de cada uno.
- **Linterna en la mano** del Player (hija de la cámara, sin sombra). La luz sale de la mica y
  sigue apuntando a donde se mira. `FlashlightController` prende la emisión de la mica con la
  luz, y mientras el jugador está escondido guarda el modelo y mete la luz al casillero (si no,
  el modelo atravesaba la puerta y la luz salía por fuera). Adentro va al 10 % y apuntando un
  poco al piso: con la puerta a 25 cm el foco la quemaba.
- **Lanzables:** `DistractorThrower` tira uno al azar con giro. El libro, la grapadora y el
  teclado se quedan en el piso; el matraz y la taza se cambian por sus pedazos. El vidrio se
  oye más lejos (16 m). El proyectil ya no choca con el propio jugador al salir (el teclado
  nacía tocando el CharacterController).
- **Pickups** de Level_01/02/03: batería, llave y un montón de lanzables (libro, grapadora y
  taza) en lugar de los primitivos. Pivote en el piso y collider **trigger**: el Interactor los
  sigue viendo y el jugador ya no se sube encima. El fusible no se rehízo.

**Tres cosas que salieron mal:**

1. **La llave llegó a Unity sin triángulos.** Los FBX vienen a escala 1/100 y el "Generate
   Lightmap UVs" del importer la vaciaba. Ese ajuste ya no aplica a la carpeta de props.
2. **Todo lo metálico se horneaba negro.** El pase de color de Cycles pesa por (1 − metal), y
   el mapa metálico leía el `default_value` (0) aunque el metal viniera de nodos. Corregido en
   `bakelib.py` (trampa 4). Las piezas de aulas con metal horneadas antes siguen igual; si se
   vuelven a hornear, su color sale bien.
3. **Un metal puro se ve negro en Level_01**, que apaga los reflejos de entorno a propósito.
   Los objetos se hornean con el metal recortado a 0.5 (`proplib.METAL_MAX`). El arreglo de
   fondo es una sonda de reflejos por escena; queda pendiente con la decisión de la luz.

**Probado en Play** (con el enemigo apagado para que no interrumpa): el sellado sale al azar y
sin esfera; esconderse y salir guarda y devuelve la linterna; el matraz y la taza se rompen y
sus pedazos quedan en el piso, separados del muro; libros y teclados caen de plano o recargados
en el muro; la batería y el montón de lanzables se enfocan con el rayo a 2 m y se recogen.
Level_02 y Level_03 tienen sus 10 casilleros con el modelo nuevo.
Capturas: `05-arte/exports-unity/TN_UTEZ_Props_*.png`.

### Más lanzables, fusible, punto de guardado e inventario (2026-09-17, 2a parte)

El usuario pidió: agregar como lanzables la lata, el ladrillo, la llave inglesa, el engrane y
la piedra de su hoja de referencia; **el fusible** (mandó la foto del cerámico con cinta);
un **punto de guardado** que fuera una grabadora de carrete con luz cálida ("el personaje graba
su progreso en las cintas que dejaron los profesores"); un **inventario con la temática** y una
**barra de acceso rápido de 4 lugares** (uno la mano y tres objetos); y un **catálogo en .md**
de todos los objetos para poder pedirlos por su nombre.

**Piezas nuevas de Blender** (`props/06_lanzables_extra.py` y `props/07_fusible_grabadora.py`):

| Pieza | Triángulos | Qué es |
| --- | --- | --- |
| Lata | 3 717 | Lata de refresco aplastada (acordeón, tapa ladeada y marca "FRESKA") |
| Ladrillo | 1 764 | Tabique rojo con 5 esquinas astilladas y restos de mezcla |
| Llave inglesa | 1 593 | Oxidada, con canal en el mango y el gusano asomando |
| Engrane | 1 738 | 16 dientes, cubo con barreno y cuñero |
| Piedra | 1 130 | Piedra de jardín con dos caras rotas |
| Fusible | 3 730 | Cerámico 600 V / 100 A, casquillos corroídos y cinta negra deshilachada |
| Grabadora + luz | 6 571 + 134 | Carrete abierto "SONORAMA 707": vúmetros, teclas, perillas, asa con cinta de ducto |
| Carrete | 1 928 | Pieza aparte: gira mientras graba |
| Mesita | 752 | Mesa de madera con cajón (sirve para cualquier rincón) |
| Papeles | 3 421 | Tres hojas y una libreta "BITÁCORA" |

**Cómo entró al juego:**

- **Diez lanzables** en total, cada uno con su ficha de inventario y su proyectil. El ruido va
  con el material: vidrio, ladrillo y metal 16 m; cerámica y lata 15; libro y piedra 13.
- **El fusible** ya no es un cilindro verde: es el modelo, y también se ve en la mano.
- **Punto de guardado**: `PuntoGuardado` (mesita + grabadora + carretes + papeles + luz cálida
  de punto seguro). `CheckpointTerminal` gira los carretes 2.5 s al grabar y hace latir la luz.
  En Level_01 se movió al muro contrario (en el sitio de antes se encimaba con la banca).
- **Inventario (Tab o I)**: 8 × 2 lugares con icono, cantidad y descripción de cada objeto.
  Se arrastra a la barra o se apunta con el mouse y se aprieta 2/3/4. Con el inventario abierto
  **el tiempo sigue corriendo**, pero el jugador no se mueve.
- **Barra rápida de 4 lugares**: el 1 es la mano vacía (modo sigilo: sin luz) y del 2 al 4 van
  objetos. Teclas 1-4 o rueda del mouse. Lo elegido se ve en la mano.
- **Linterna**: ahora es un objeto de la barra. F la saca y la prende; al cambiar de lugar se
  guarda y se apaga. Clic derecho sigue lanzando aunque traigas la linterna (se tira con la
  otra mano el primer lanzable de la barra).
- **Baterías**: si la linterna está llena, la batería se guarda en el inventario y se usa con
  clic derecho sobre ella.
- Los **5 tiros libres** de antes se cambiaron por objetos de verdad: el jugador empieza con
  3 piedras y 2 latas.
- **Guardado**: el checkpoint y el paso de nivel ahora guardan **cantidades** (id:cantidad);
  las partidas viejas (solo el id) se siguen leyendo.

**Iconos e interfaz**: los iconos del inventario son renders de los propios modelos con fondo
transparente (dos pasadas, fondo negro y blanco, para sacar el alfa). El marco de los lugares,
el panel, la viñeta y el icono de la mano se dibujan por código (`InventarioTexturas`).

**Catálogo**: `05-arte/CATALOGO-OBJETOS.md` con miniatura, nombre, medidas y uso de los 74
objetos (props, mobiliario de aulas y kit del pasillo). Se regenera con `Props UTEZ/8`.

**Probado en Play** (enemigo apagado): la barra y el inventario se dibujan y responden; la
piedra y la lata se ven en la mano; se lanza lo que traes o el primero de la barra; el ladrillo
se recoge con el prompt correcto; la grabadora guarda con cantidades y gira sus carretes.
Capturas: `05-arte/exports-unity/TN_UTEZ_Inventario.png`, `TN_UTEZ_BarraRapida.png`,
`TN_UTEZ_ObjetoEnMano.png`, `TN_UTEZ_Guardado_*.png`, `TN_UTEZ_Pickup_*.png`.


### Sonidos, reflejos y personaje del jugador (2026-09-17, 3a parte)

El usuario pidió cuatro cosas: **sonido** para los impactos y la grabadora (y de dónde salen
esos sonidos), aclarar que **el panel eléctrico y el portón NO van en Docencia** sino en la
entrada principal de la universidad, **los reflejos** que se habían propuesto, y un
**personaje** para verse en los reflejos y verse las manos, con la sudadera guinda, la mochila
y el pantalón de carga de su hoja de referencia.

#### 1. Sonido — de dónde sale

> **Actualizado en la ronda 7** (2026-09-18): ya hay sonido en todo el juego, con descargas de
> Kenney y Mixkit; los lanzables suenan con golpes de Kenney y los sintetizados de aquí quedan
> para la grabadora. Ver "Sonido en todo el juego (ronda 7)" y `05-arte/audio/LEEME.md`.

El proyecto no tenía un solo audio. Las cuatro maneras de conseguirlos son:

| Camino | Qué cuesta | Cuándo conviene |
| --- | --- | --- |
| **Sintetizarlos** (lo que hicimos) | Nada; un script de Python | Golpes, zumbidos, motores: sonidos cortos y físicos |
| Bancos libres CC0 (freesound, Kenney, Sonniss GDC) | Nada, pero hay que revisar licencia y limpiar | Ambientes largos, pasos, voces |
| Grabarlos en la UTEZ | Una tarde y una grabadora o el celular | Lo que debe sonar a ESE edificio: puertas, casilleros, pasillo |
| Generadores de IA (fal.ai en el MCP) | Cuenta de pago con clave propia | Prototipos rápidos; hoy está sin configurar |

`05-arte/audio/sintetizar.py` genera **24 WAV** (mono, 16 bits, 44.1 kHz) en
`Assets/_Project/Audio/SFX` sin librerías raras (solo `wave` y `math`). Cada golpe se arma
igual que suena en la realidad: un *transitorio* (el chasquido del choque) más un conjunto de
*modos* (las frecuencias a las que vibra el objeto) que se apagan cada uno a su ritmo.

| Familia | Cómo se construye | Se oye en |
| --- | --- | --- |
| Vidrio (3) | Parciales inarmónicos 3.7–4.9 kHz, cola de 0.5–0.7 s y esquirlas | Matraz |
| Cerámica (2) | Dos modos altos, cola corta | Taza |
| Metal (3) | Modos 0.6–0.8 kHz, cola larga de 0.9–1.4 s | Llave inglesa, engrane |
| Lata (2) | Metal corto con retumbo de la lámina | Lata |
| Libro (2) | Golpe sordo de 0.32 kHz, 0.20 s | Libro |
| Piedra / Ladrillo (2+2) | Ruido filtrado con rebotes | Piedra, ladrillo |
| Plástico / Grapadora (2+2) | Clic seco con resorte | Teclado, grapadora |
| Grabadora (4) | Motor y zumbido en bucle (con cruce), arranque y paro | Punto de guardado |

En Unity los reparte `Props UTEZ/9 - Sonidos`: los importa como PCM en memoria (sin retardo al
golpear) y le pone su familia a cada uno de los 11 proyectiles. `Sonido.Reproducir` crea una
fuente 3D temporal con el tono movido al azar (±7 %) para que dos golpes iguales no suenen
clonados, y el volumen sale de la velocidad del choque: un roce no suena como un estrellón.
La grabadora trae dos fuentes: `Zumbido` (bucle bajito, siempre; ayuda a encontrarla a oscuras)
y `Motor` (solo mientras graba, con su arranque y su paro).

> Probado en Play: se lanzaron llave, matraz y ladrillo; los tres registraron impacto y sonido,
> el zumbido suena desde el Awake y el motor arranca al grabar.

#### 2. El panel eléctrico y el portón van en la entrada principal

Quedan **fuera de Docencia 4**. En Level_01 los objetos de la Fase 5
(`ElectricalPanel_Substation`, `ExitGate_Porton`, `Exit_WinTrigger`) ya estaban apagados desde
que el pasillo de verdad reemplazó al gris; se quedan apagados como referencia y **se rehacen
en el área de la entrada de la universidad** cuando toque (7.7). El fusible se sigue
encontrando dentro del edificio: es lo que uno se lleva a la entrada.

#### 3. Reflejos de ambiente — `Dev_ReflejosUTEZ`

Las escenas de interior no tienen cielo y el reflejo de ambiente estaba en *Custom* con el
cubemap **vacío**: los metales (casilleros, extintor, la mica de la linterna) salían planos.
Ahora hay **sondas de reflejo horneadas**, una cada 7 m del pasillo con 1.6 m de traslape para
que URP mezcle entre vecinas, y una por sala; el cubemap de la sonda del centro se usa como
reflejo de ambiente para lo que quede fuera de las cajas.

| Escena | Sondas | Escena | Sondas |
| --- | --- | --- | --- |
| Level_01 | 6 | Lab_Computo | 3 |
| Pasillo_P2 | 6 | Aula_101/102/103 | 3 cada una |
| Vestibulo | 2 | Level_02 y Level_03 | 0 (siguen en gris, no hay qué reflejar) |

**Trampa que costó el primer intento** (documentada en `Dev_Estaticos.cs`):
`GameObjectUtility.SetStaticEditorFlags` marca **solo** el objeto que le pasas, no a sus hijos
— en el Inspector, Unity pregunta "¿también los hijos?"; por código no pregunta nada. Como los
prefabs del kit guardan la malla en un hijo (`FloorTile_00_00/SM_FloorTile`), el renderer no
tenía `ReflectionProbeStatic` y el horneado veía la escena vacía: cubemaps negros. Ahora las
cinco herramientas de montaje llaman a `Dev_Estaticos.Marcar` (recursivo) y `Propagar` arregla
las escenas ya montadas: en Level_01 heredaron los flags **1 360 renderers**.

Las sondas son horneadas, no en tiempo real: cuestan cero en ejecución y solo guardan el
edificio (nada que se mueva). Comparación en `05-arte/exports-unity/reflejos-antes.png` y
`reflejos-despues.png`: el piso devuelve las lámparas y los casilleros vuelven a leerse como
lámina pintada.

#### 4. El personaje — `props/10_personaje.py` y `Dev_SetupPersonajeUTEZ`

Va **por piezas sueltas y sin huesos**: el origen de cada pieza es su articulación y en Unity
`CuerpoJugador` las gira con senos y cosenos (paso, respiración, brazo de la linterna en alto,
agachado). Para un juego en primera persona, donde el cuerpo solo se ve en la sombra y en el
reflejo, alcanza y sobra — y no hay que rigear ni animar nada.

| Pieza | Triángulos | Origen | Qué trae |
| --- | --- | --- | --- |
| Cuerpo | 2 501 | Los pies | Sudadera guinda con escudo UTEZ, bolsa canguro, cordones, capucha caída, cuello, cabeza, pelo y cara |
| BrazoDer / BrazoIzq | 698 c/u | El hombro | Manga y mano relajada |
| PiernaDer / PiernaIzq | 840 c/u | La cadera | Pantalón de carga con bolsa de muslo y bota con agujetas |
| Mochila | 640 | La espalda | Bolsa, cierre, tirantes y hebillas |
| ManoDer / ManoIzq | 710 c/u | La muñeca | Antebrazo con manga y mano de primera persona |

Total ~7.6k triángulos. Materiales nuevos en `proplib`: `m_piel` (poro fino, nudillos rojizos
y mugre de andar a oscuras) y `m_cuero` (grano de celdas y raspones en las aristas).

**Las dos manos agarran distinto a propósito.** La mano cierra alrededor de su X local, así que
esa X es el eje de lo que sostiene: en la **derecha** va VERTICAL (la lata o el ladrillo quedan
parados dentro del puño, pulgar arriba) y en la **izquierda** va HACIA ADELANTE, empuñada como
antorcha, porque ahí va la linterna.

**Cómo queda en Unity:**

- `Jugador_Cuerpo` cuelga del Player, en la capa **Jugador**, que la cámara del jugador **no
  ve** (si no, uno vería el interior de su propia cabeza). Sí sale en sombras y en el espejo.
- `Jugador_Manos` cuelga de la cámara, en la capa **ManosFP**, que el espejo no ve (si no,
  aparecerían dos manos flotando dentro del reflejo). No proyectan sombra: tapaban el haz de
  su propia linterna.
- La **linterna se pasó a la mano izquierda** (la derecha lleva los objetos de la barra
  rápida). La luz sale de la cabeza de la linterna, adelante del puño.

#### 5. Verse en el vidrio — `EspejoPlano` + shader `TurnoNocturno/EspejoPlano`

Las sondas horneadas no ven al jugador. Para verse a uno mismo hace falta un reflejo de verdad:
una segunda cámara puesta del otro lado del vidrio que pinta una RenderTexture (910 × 512), y
un shader que la lee **en coordenadas de pantalla**, que es como funciona un reflejo plano.
Lleva tinte, mugre con chorretes y Fresnel, así que parece vidrio sucio de edificio abandonado
y no espejo de baño.

Solo se enciende **cuando el jugador está a menos de 7 m y mirando hacia el vidrio**; el resto
del tiempo la cámara está apagada y no cuesta nada. Va en las puertas de vidrio del vestíbulo
(`Espejo_Vidrio` en Level_01). Captura: `05-arte/exports-unity/espejo-vidrio.png`
(y `espejo-rt.png`, que es lo que ve la cámara espejo).

> Probado en Play: se ven las dos manos con la linterna encendida en la izquierda, la lata en
> el puño derecho, y la silueta del personaje parado en el reflejo del vidrio del vestíbulo.
> Capturas: `personaje-manos.png`, `personaje-linterna.png`, `espejo-vidrio.png`.

**Queda para después**: el personaje es el que viene por omisión; cuando el usuario diseñe el
suyo, se cambian los materiales y las medidas en `10_personaje.py` y se vuelve a hornear. El
escudo dice UTEZ y no el de la imagen de referencia, que es de una universidad inventada de
otro juego. *(Hecho en la ronda 4: ver abajo.)*

### El monstruo y el personaje, tal cual las hojas (2026-09-18, ronda 4)

El usuario rechazó el primer personaje ("muy feo") y pidió el monstruo y el personaje **tal
cual** sus imágenes (`05-arte/referencias/mounstro.jpg` y `personaje_hoja_original.jpg`),
hechos en Blender sin servicios de pago. Los dos se modelaron desde cero por código
(`05-arte/blender/props/11`–`16`, en `TN_UTEZ_Personajes.blend`).

**Cómo se consiguió el parecido** — tres ideas que sirven para cualquier personaje futuro:

1. **Medir la hoja, no inventar.** `silueta.py` separa la figura del fondo; con una rejilla
   encima se sacan las articulaciones y, por cada altura, el ancho (vista de frente) y el
   fondo y el centro (vista de lado, porque el personaje viene encorvado). 1.76 m = 1450 px.
   El torso, la cara y la mochila son secciones medidas e interpoladas (`suavizar_tabla`);
   el pelo se infla hasta tocar el contorno de la hoja (`ajustar_a_silueta`).
2. **Esculpir por código.** Esqueleto con Skin, volúmenes, remesh por vóxeles (como el
   DynaMesh) y golpes: sale una superficie continua, no un maniquí de piezas.
3. **Proyectar la hoja como textura.** La malla alta lleva un material que pinta la imagen
   misma (de frente lo que mira al frente, de lado el resto; lo de atrás, que la hoja no
   enseña, toma la tela del frente o el recuadro de detalle de la mochila) y se hornea a la
   malla de juego. Por eso la sudadera con el escudo ARKHAM, la mugre, la cara y la mochila
   son las de la referencia. Comparación: `05-arte/exports-unity/personaje-vs-hoja.png`.

**Monstruo** (`SM_Monstruo`, 60k tris, 73 huesos): coincide con las siluetas de la hoja de
frente y de perfil; costillas, cráneo con órbitas hundidas, orejas enormes, tentáculos, alas
con membrana, garras. `CriaturaProcedural` lo anima sin clips: paso con IK de dos huesos en
diagonal (se apoya en el piso con rayos), respiración, cola/tentáculos/orejas/alas en onda y
cabeza que busca al jugador cuando lo persigue. Reemplaza lo que se ve de `Enemy_Espectro` en
Level_01/02/03; la IA, el NavMeshAgent y el collider no se tocaron.

**Personaje** (`SM_Personaje`, 31k tris, 20 huesos): sudadera granate con escudo, capucha
caída, mochila con solapa y bolsas, pantalón cargo, botas, pelo revuelto. `CuerpoJugador` ahora
mueve huesos: paso con la rodilla que se dobla, agacharse con las rodillas dobladas (los pies no
se hunden), cabeza que sigue la mirada y el brazo izquierdo con la linterna (en el espejo se ve
una copia de la linterna en el puño, solo cuando está equipada).

**Manos de primera persona** (`manos.py` + `15_manos_fp.py`): mano anatómica (falanges
medidas, nudillos, uñas, tendones, arrugas), piel morena y sucia con el tono medido en la hoja,
manga granate con puño de resorte deshilachado. Los agarres se calculan: la izquierda envuelve
el tubo de la linterna y la derecha el objeto del acceso rápido, y `Dev_SetupPersonajeUTEZ`
coloca cada mano para que su agarre caiga justo ahí (las manos se movieron unos centímetros
respecto de donde estaban). Captura: `manos-primera-persona.png`.

**Cambios respecto de la hoja, a propósito:**

- La **linterna va en la mano izquierda** (en la hoja está en la derecha) porque en el juego la
  derecha lleva los objetos del acceso rápido.
- El escudo decía **ARKHAM UNIVERSITY** como en la imagen; en la ronda 5 se repintó como UTEZ
  (ver abajo).

**Limitaciones conocidas:** muy de cerca la cara tiene detalles de horneado (nariz, línea del
pelo, costados de la cara donde se juntan las dos vistas); desde el espejo (2–3 m) no se nota.
La espalda no está en la hoja: se llenó con la tela del pantalón y el recuadro de la mochila.

> Probado en Play (Level_01, frente al vidrio del vestíbulo): cuerpo con textura en la escena,
> linterna en el puño izquierdo al equiparla, manos nuevas en la vista. Capturas en
> `05-arte/exports-unity/`: `personaje-34.png`, `personaje-espalda.png`, `personaje-cara.png`,
> `manos-primera-persona.png`, `manos-fp-blender.png`, `personaje-vs-hoja.png`, y del monstruo
> `monstruo-camina.png`, `monstruo-cara.png`, `monstruo-34.png`.

### Escudo UTEZ, manos vivas y monstruo con sangre (2026-09-18, ronda 5)

El usuario pidió: el escudo como **UTEZ**; el personaje "muchísimo mejor", sobre todo las manos
("en el juego parecen de madera y están todas estáticas"); el monstruo **pintado** temible y con
sangre como su nueva referencia ("no solo blanco"); y que ni el monstruo ni el personaje se
vean estáticos.

**Escudo UTEZ.** `escudo_texto.ps1` dibuja el texto en arco y `escudo_utez.py` borra el de la
hoja (rellena por difusión, sin tocar cordones ni el escudo) y estampa "UTEZ", "EMILIANO ZAPATA"
y "UNIVERSIDAD" con el mismo desgaste de la tela. `13_personaje.py` proyecta esa hoja
(`ref_personaje_hoja_utez.png`) y `14` hornea y exporta. Captura: `ronda5-cuerpo-utez.png`.

**Por qué las manos parecían de madera** — tres causas, cada una con su arreglo:

1. **Forma.** Cada falange era un tubo parejo: los dedos, salchichas; el dorso, una losa plana
   que la luz pintaba de un solo tono; la muñeca, un cilindro aparte (la mano quedaba montada
   como guante). Ahora (`manos.py`) cada falange es un loft de sección real: cóndilos anchos,
   media caña delgada, cojines por la palma con su pliegue, cama plana de la uña y la uña
   asomando medio milímetro; el dorso va arqueado y la muñeca sale de la palma con su misma
   sección y se dobla hacia el antebrazo (`15_manos_fp.py`, `muneca`).
2. **Luz.** Con URP/Lit la luz cortaba en seco en el borde de la sombra. El shader
   `TurnoNocturno/PielFP` (mismas propiedades que Lit) hace que la luz pase un poco el borde,
   teñida de rojo; a trasluz los dedos brillan rojizos; y un borde suave de vello. Además, a
   oscuras las manos solo tenían el ambiente (el foco de la linterna sale hacia adelante):
   `ReboteLinterna` pasa al shader el punto donde pega el haz como una luz puntual que **solo
   ven las manos** — la pared iluminada les regresa luz, más cuanto más cerca está. Sin ella, a
   oscuras las manos eran una mancha negra (`ronda5-manos-oscuro.png`).
3. **Quietud.** Las manos ahora tienen **17 huesos** cada una (antebrazo, mano, tres falanges
   por dedo y pulgar) y `ManosPrimeraPersona` las mueve cada cuadro: se quedan atrás al girar la
   vista y regresan con resorte (el brazo gira desde el codo), se mecen al paso y con la
   respiración, la muñeca tiembla poco siempre y mucho con el monstruo cerca o persiguiendo; la
   derecha abre los dedos vacía (el anular y el meñique quedan más doblados, como una mano
   suelta) y los cierra al tomar algo; la izquierda aprieta la linterna de vez en cuando y, si la
   linterna se guarda, se suelta y baja; al lanzar la derecha da el latigazo, abre y lo lanzado
   desaparece de la mano hasta que regresa; al usar algo se estira. La linterna (con su luz) y
   el objeto del acceso rápido cuelgan de `AnclaLinterna` y `AnclaMano`, que copian el
   movimiento de su mano: el haz tiembla con el miedo. Eventos nuevos:
   `DistractorThrower.Lanzado` e `Interactor.Interactuo`.

**Monstruo.** Repintado en carne viva (`17_monstruo_pintar.py`, `proplib.materiales_monstruo`):
hebras de músculo con cresta, curvatura que oscurece surcos y aclara crestas, costras, chorros
desde la boca, el pecho, las manos y los pies, hueso manchado en el cráneo. `CriaturaProcedural`
suma espasmos al azar (cabeza, cuello, alas, manos o un estremecimiento de todo el cuerpo),
temblor de cabeza, dedos que se crispan, ojos que brillan y parpadean, y goteo de sangre (boca,
pecho, manos) que deja manchas en el piso por un rato (`ronda5-monstruo-manchas.png`).

**Cuerpo en reposo.** `CuerpoJugador` respira con los hombros, pasa el peso de un pie al otro
(la cadera se va 1.8 cm, las piernas se ladean para que los pies no se muevan y la espalda
compensa) y la cabeza mira un poco alrededor. Se nota frente al espejo.

**Tres trampas nuevas** (detalle en `props/LEEME.md`, 14–17): la previa de Blender con un foco
pegado y vista "Standard" quemaba la piel y el borde del cono parecía un corte en la muñeca (se
revisa la forma con un render de normales); un `Color` de shader se escribe en sRGB (el tinte de
la piel escrito como lineal salía rojo encendido); y las partículas transparentes de URP con
"conservar brillo" hacían un cuadro claro alrededor de cada mancha de sangre (el `.mat` había
quedado en 1: se revisa después del menú).

**Lo que no cambió, a propósito:** la barra rápida sigue equipando **una cosa a la vez** (es
regla del juego): con un lanzable en la derecha, la linterna se guarda. La mano izquierda ya no
se queda como puño vacío: se relaja y baja.

**Limitaciones conocidas:** de muy cerca, el dorso de la mano izquierda (el puño de la
linterna) todavía se ve algo liso; en el juego, a la distancia de la vista, no molesta.

> Probado en Play (Level_01): manos con la piel nueva en el pasillo iluminado
> (`ronda5-manos-linterna.png`, `ronda5-mano-derecha.png`, `ronda5-mano-izquierda.png`), a
> oscuras con el rebote (`ronda5-manos-oscuro.png`), la lata en la derecha con la izquierda
> suelta (`ronda5-lata.png`), el lanzamiento en cámara lenta (`ronda5-lanzar.png`), el cuerpo
> con el escudo UTEZ y las manchas de sangre del monstruo sin cuadros.

### Una sola mano, como la referencia; barra e inventario sencillos (2026-09-18, ronda 6)

El usuario mandó una captura de referencia (una mano derecha sucia empuñando una linterna
oxidada, a la derecha de la vista, y una barra rápida sencilla abajo a la derecha) y pidió:
la mano **así**; que **se oculte cuando no lleve nada** y solo aparezca al llevar algo o al
recoger algo del suelo (un gesto rápido); **solo la mano derecha**; y la barra y el inventario
**sencillos**, la barra en la misma posición que en la imagen.

**La mano.** `15_manos_fp.py` ya solo arma la derecha, en el puño de la linterna. Lo que la
hace parecerse a la referencia:

- **El agarre.** En la referencia se ve la palma: los dedos cerrados sobre el tubo, el pulgar
  hacia la cola (donde va el botón) y la luz saliendo por el lado del meñique. Con el lado del
  índice hacia la luz (como antes) se veía el dorso: un bloque café sin dedos. El Setup coloca
  la mano con el eje del agarre hacia atrás.
- **Dónde va.** El puño a la derecha de la vista, a la altura de los ojos, con el tubo al frente
  un poco girado hacia el centro; el antebrazo baja derecho y la manga sale por abajo.
- **La piel.** Más sucia (pliegues negros, manchones de tierra, polvo seco en el dorso, motas,
  uñas con tierra), arrugas de nudillo más hondas (cinco por articulación y tres sobre cada
  nudillo), venas y tendones en relieve suave (antes eran tubos que parecían varillas) y un tono
  un poco más claro y amarillo.
- **La misma mano para todo.** `15` calcula con `envolver` cuánto se abre cada articulación
  para pasar del tubo de la linterna (2.2 cm de radio) a una lata (3.4 cm): `abrir_objeto`. Con
  un lanzable, `ManosPrimeraPersona` abre los dedos eso y la coloca en el agarre de la lata.

**Mostrar y ocultar.** Con la mano libre (lugar 1 de la barra) no se ve nada. Al sacar la
linterna o un objeto, la mano sube desde abajo; al guardarlo, baja. Al **recoger** algo del
suelo (`ItemPickup.Recogido`), la mano entra rápido a la parte baja de la vista, abierta, cierra
y se va; el objeto espera 0.2 s en el piso a que llegue. Si ya llevaba algo, solo se agacha un
poco. (Lo del piso queda casi siempre fuera del cuadro: si la mano fuera hasta allá, no se vería.)

**El cuerpo del espejo** también lleva la linterna en la **derecha**, como en la hoja:
`13_personaje.py` cierra el puño derecho sobre el tubo y deja la izquierda colgando;
`CuerpoJugador` levanta el brazo derecho al equiparla.

**Barra rápida e inventario** (`InventarioUI`). La barra va abajo a la derecha: cuatro cuadros
oscuros con borde fino, el elegido en blanco, iconos de línea blanca para la mano y la linterna
(`InventarioTexturas.Mano`, `.Linterna`) y el número solo si hay varios; el nombre de lo que se
saca aparece un momento arriba de la barra. El inventario es un panel oscuro con la misma
cuadrícula (6 × 3), el nombre y la descripción de lo que se señala y una línea de ayuda; sin
viñeta ni botón "Listo" (Tab, I o ESC cierran). Arrastrar a la barra, clic derecho y las teclas
2-4 funcionan igual. La mira se esconde con el inventario abierto.

**Tres trampas** (detalle en `props/LEEME.md`, 18–20): el lado del puño por el que sale la luz
decide si se ve la palma o el dorso; la manga mide 34 cm (girar el antebrazo hacia la esquina
deja su final dentro del cuadro); y un relieve fino (vena, tendón) no va como tubo.

> Probado en Play (Level_01): la linterna en la mano derecha en el pasillo
> (`ronda6-mano-linterna.png`, de cerca `ronda6-mano-cerca.png`) y a oscuras con el rebote
> (`ronda6-mano-oscuro.png`); sin nada en la mano no se ve (`ronda6-sin-nada.png`); la lata
> (`ronda6-lata.png`); el gesto de recoger en cámara lenta (`ronda6-recoger.png`); el inventario
> (`ronda6-inventario.png`); el cuerpo con la linterna en la derecha
> (`ronda6-cuerpo-linterna-derecha.png`).

### Sonido en todo el juego (2026-09-18, ronda 7)

El usuario pidió **sonidos en todo el juego, bien puestos y de buenos lugares para cada cosa**
(o dónde buscarlos) y preguntó dónde está toda la documentación. Cubre la **Fase 8** del plan
maestro (8.2–8.4; la 8.1, el Audio Mixer, la hacen los volúmenes del banco).

**De dónde salen.** Con el visto bueno del usuario se bajaron **3 paquetes de Kenney** (CC0,
2.6 MB) y **46 WAV de Mixkit** (licencia gratuita que permite videojuegos, 78 MB), guardados tal
cual en `05-arte/audio/descargas/`. `05-arte/audio/preparar.py` (con el Python de Blender) les
quita el silencio del principio, los corta, los nivela, pasa a mono lo que suena en 3D y vuelve
bucle los ambientes; deja **122 archivos** con nombre en español en
`Assets/_Project/Audio/{Jugador,Mundo,Ambiente,Monstruo,Tension,UI,Impactos}`. En Unity,
`Tools → TurnoNocturno → Sonido → 1 - Banco y lanzables` los importa con sus reglas
(`Dev_AudioImporter`), arma `Resources/Audio/BancoSonidos.asset` (**87 sonidos**), les pone a
los 11 lanzables el golpe de su material y a las grabadoras de los 3 niveles el botón de cinta.
Créditos y licencias, archivo por archivo: `05-arte/audio/CREDITOS.md`.

**Cómo suena.** `SonidosJuego` se crea solo al cargar la primera escena y dura toda la partida;
escucha lo que ya pasaba en el juego (el `NoiseBus` de la IA y unos eventos nuevos):

- **el jugador:** pasos en loseta (nunca el mismo dos veces), linterna, batería, sacar y guardar
  de la barra, recoger, lanzar; el **latido** sube de 66 a 150 por minuto con el miedo (monstruo
  cerca, buscando o persiguiendo) y la **respiración** se agita sin estamina;
- **el edificio:** una cama de ambiente y una capa (viento, aullido o tumba) que no paran;
  **sustos lejanos** cada 22–55 s (crujido, golpes en una puerta, llaves, portazo…) de un lado,
  para voltear; goteo; zumbido de las 6 lámparas más cercanas y del panel; puertas (con llave se
  oye la cerradura; las de aula suenan en el jugador y se cierran detrás), casilleros, portón;
- **el monstruo** (`VozMonstruo`): respira siempre, gruñe mientras ronda, grita al verte, jadea al
  investigar, ruge al atraparte; cada pata que planta suena donde pisa: **se le oye venir antes
  de verlo**; si abre una puerta persiguiéndote, portazo;
- **la tensión:** golpe de susto y música mientras dura la persecución (el ambiente baja); se va
  4 s después de que te pierde; al atraparte, el barrido final; al completar el nivel o escapar,
  una campana grave y el edificio se calla;
- **la interfaz:** clic de los menús (también en pausa), inventario (abrir, casilla, poner y
  quitar de la barra), "no se pudo" y objetivo completado; en el menú principal, el ambiente bajito.

Lo 3D cae a **cero** en su distancia máxima (`Sonido.Caida`): la caída logarítmica de Unity se
queda en `min/max` y la respiración del monstruo se oía desde cualquier punto del edificio.

**Qué se tocó del juego** (una línea cada uno): eventos `EnemyBrain.CambioEstado`,
`CriaturaProcedural.Pisada`, `PlayerHideController.Escondite`, `Door.Desbloqueada`; llamadas
`SonidosJuego.Boton` en los menús, `.Error()` (no cabe, nada que lanzar, linterna llena),
`.Confirmar()` (objetivo) y `.Tick/.Cambiar/.Soltar()` en el inventario. La lógica no cambió.

**Ocho trampas** (detalle en `05-arte/audio/LEEME.md` §6): el "recoger" que sonaba al empezar
cada nivel (`QuickBar.Start` corre después de crear `SonidosJuego`); la caída de Unity que no llega
a cero; el game over y el nivel completo no son pausa (`timeScale` 0 sin `IsPaused`: seguían los
sustos); la música de persecución que pasaba al nivel siguiente; las puertas de aula que mueven
al jugador; la llave tapada por la puerta; lámparas sonando en el menú; y las grabadoras, que se
editan abriendo cada escena.

> Probado en Play (Level_01, con el `EnemyBrain` apagado: a los ~20 s el monstruo te atrapa y
> todo queda congelado): ambiente y capa, 6 lámparas (`LampPanel_*`, sin la luz de la
> grabadora), goteo y la voz en `Enemy_Espectro`; paso, casillero, error; puerta con llave
> (cerradura 0.85, puerta 0.37); portazo con el monstruo persiguiendo junto a la puerta; puerta de
> aula en el jugador; persecución (golpe + inicio + grito, música a 0.70, ambiente a la mitad, se
> va a los 4 s); latido con miedo; nivel completo (campana, ambiente a 0); menú (solo el dron) y
> de vuelta al nivel. Sin errores ni avisos. Guía completa: `05-arte/audio/LEEME.md`.

### La versión de terror (2026-09-19, ronda 8)

Antes de seguir con el Aula y la planta alta, el usuario pidió **el diseño que ya tenemos, pero de
terror**, conservando las cosas normales en otra carpeta, con una referencia del pasillo
(`05-arte/referencias/pasillo_terror_referencia.webp`) y un análisis de la imagen en cuatro
puntos. Todo está en **`02-tecnico/22-tema-terror.md`**. En corto:

- **Dos versiones:**
  - La normal se quedó intacta en sus carpetas de siempre.
  - La de terror vive en `Art/Terror/`: un material por cada normal (el mismo horneado con el
    shader `TurnoNocturno/Deterioro` encima), basura, texturas del deterioro, niebla y
    posproceso.
  - En cada escena del edificio hay un objeto raíz `Terror` (`CapaTerror`).
  - `Tools → TurnoNocturno → Tema → 2 / 3` cambia todo el proyecto entre terror y normal, sin
    perder nada (probado de ida y vuelta).
- **El pasillo como la referencia:**
  - pintura que se cae a placas, chorros y humedad;
  - plafón con manchas de agua, huecos y losetas colgando;
  - 12 de 35 lámparas vivas, algunas parpadeando;
  - basura (plafón caído, papeles, latas, tierra, escamas);
  - niebla volumétrica que recoge la luz de lámparas y linterna;
  - posproceso frío con viñeta y grano; el monstruo queda en silueta contra la niebla.
- **Juego:**
  - HUD mínimo por omisión (Opciones → HUD).
  - Al ver al monstruo: golpe grave, zumbido de oído, el edificio se calla y la linterna
    titubea.
  - La linterna tiene interferencia con el monstruo cerca y tropieza con poca batería.

> Probado en Play (Level_01): `ronda8-terror.png` y `ronda8-normal.png` (la misma vista en las dos
> versiones), `ronda8-comparacion.png` (normal, terror y la referencia). 130–140 fps en el
> editor, sin errores. Respaldo de antes: `GitHub/TurnoNocturnoUTEZ/_respaldos/2026-09-19_antes_del_terror/`.


### Baños de alumnos y ala de Soporte y Sistemas (2026-09-23, ronda 9)

El usuario dejó el rediseño del Aula en pausa y pidió lo que faltaba de la planta baja: **los
baños de los alumnos** (mujeres a la izquierda, hombres a la derecha) y **el mini pasillo del
área de Soporte y Sistemas**, con fotos de la UTEZ y un plano a mano. Del ala describió: a la
derecha al entrar, un centro de cómputo *del tamaño del Lab pero con las computadoras repartidas
de otra manera*; del otro lado, la oficina de soporte técnico; y al fondo cuatro puertas —baño de
mujeres (docentes), dos puertas de la bodega de limpieza y baño de hombres—.

**Dónde quedó cada cosa** (coordenadas de Unity, +X a la derecha del pasillo y +Z hacia el fondo):

| Sala | X | Z | Notas |
| --- | --- | --- | --- |
| Baño de **mujeres** (alumnas) | -9.84 … -1.84 | 13.50 … 17.50 | 4 cubículos y 2 lavabos; hereda la puerta del pasillo (z = 16.5) |
| Baño de **hombres** (alumnos) | -10.16 … -1.98 | 25.75 … 30.00 | 3 cubículos, 3 mingitorios, lavabo; puerta en el muro norte del bloque, junto a la escalera |
| Pasillo del ala | -1.84 … 1.84 | 25.75 … 36.75 | se entra por el cancel de "Soporte y Sistemas" |
| **Centro de cómputo** | 1.98 … 9.84 | 25.75 … 39.75 | 7.86 × 14 m (el Lab mide 8 × 14); 4 islas de mesas corridas con mampara, 32 puestos |
| Oficina de **soporte** | -10.16 … -1.98 | 30.14 … 39.75 | escritorio con impresora en la entrada, 3 puestos y estantes |
| Baño M / bodega / baño H (docentes) | -1.84 … 1.84 | 36.89 … 39.75 | las 4 puertas del fondo; la bodega (2 puertas) es la única que se entra |

**Decisión que cambió algo que ya existía:** el baño de mujeres cae donde estaban los últimos 4 m
del **Aula_103**. El usuario eligió *recortar el aula*, así que `Aula_103` pasó de 14 a 10 m
(ahora y = -13.50 … -3.50 en Blender) y **cedió su puerta del pasillo al baño**. Hasta que se
rediseñe el aula (siguiente ronda) la escena se construye pero no se puede entrar: no hay otra
bahía con puerta libre en el pasillo y abrir una nueva es tocar el kit del pasillo.

**Piezas nuevas** (`05-arte/blender/salas/14_kit_banos.py`, 14 en total): módulo de puerta de
**1.00 m** en dos versiones —`BK_WallPuerta` (hoja abierta contra el muro, se pasa) y
`BK_WallPuertaCerrada` (hoja cerrada, para las que solo se ven)—, `BK_WallAzulejo` (forro de
azulejo de 2 × 1.85 que se pega a la cara del muro), `BK_Lavabo` (cubierta con dos ovalines
empotrados), `BK_Espejo` (sin hornear: lleva un Lit metálico para que el reflection probe lo
refleje), `BK_Inodoro`, `BK_Mingitorio`, `BK_MamparaWC`, `BK_MamparaPuerta`, `BK_MamparaMesa`,
`BK_PC` (monitor, teclado, ratón y gabinete), `BK_Estante`, `BK_Cubeta` y `BK_Secador`.

**Cómo se entra a cada sala.** El ala es **una sola escena** (`Ala_Soporte`) porque el baño de
hombres comparte con el centro de cómputo el muro del pasillo del ala, y dos escenas aditivas no
pueden traer el mismo muro sin pelearse. Para eso `layout_aulas.json` ganó campos nuevos que lee
`Dev_SetupAulasUTEZ`:

- `puerta_eje` (`"x"` para las puertas laterales de las aulas, `"y"` para las de frente),
- `puerta_ancho` (ancho del trigger; antes siempre 2.6),
- `sin_puerta` (Aula_103),
- `puertas_extra` (la del baño de hombres, que entra a la misma escena por otro lado),
- `fondos` (cajas opacas detrás de las fachadas con ventana; el ala da a la calle por tres lados).

**Archivos tocados:** `salas/14_kit_banos.py` y `salas/15_ala_soporte.py` (nuevos),
`salas/02_aulas.py` (el aula acepta `largo`), `salas/04_vestibulo.py` (la puerta del baño en el
muro norte), `salas/07_hornear.py` y `salas/08_exportar_fbx.py`; en Unity,
`Dev_SetupAulasUTEZ.cs` (piezas, colisiones, puertas y fondos) y `Dev_TemaTerror.cs` (presets de
azulejo, loza, mamparas y metal, y las dos escenas nuevas). También hay dos scripts de revisión
que no tocan el .blend: `salas/vista_planta.py` y `salas/vista_camara.py`.

> Probado en Play sobre Level_01 con las tres escenas cargadas: se camina el pasillo del ala, el
> centro de cómputo (entre islas), la oficina, la bodega y los dos baños; las 7 puertas del
> edificio responden (`Bano_Mujeres`, `Ala_Soporte` y `Bano_Hombres` son las nuevas). Capturas:
> `ronda9-ala.png`, `ronda9-puertas-fondo.png`, `ronda9-computo.png`, `ronda9-bano-hombres.png`,
> `ronda9-bano-mujeres.png`, `ronda9-cruce.png`.


### Puertas de verdad, paso libre y rendimiento (2026-09-23, ronda 10)

El usuario pidió tres cosas: que el juego no se trabe, que el vestíbulo y el ala de soporte se
crucen **sin pulsar nada** (y sin que se vea negro desde el pasillo), y que en aulas y baños la
puerta **se abra y se entre caminando**, no teletransportándose.

#### 1. De teletransporte a puertas y streaming

Hasta ahora cada sala era una escena aditiva que se cargaba al pulsar E en su puerta, y el juego
movía al jugador dentro. Por eso el final del pasillo se veía negro (la escena del vestíbulo no
estaba cargada) y por eso había que pulsar E hasta para pasos que son simples vanos.

| Antes | Ahora |
| --- | --- |
| `AulaDoor` teletransportaba y cargaba la escena | `PuertaSala` gira la hoja; se cruza andando |
| La puerta del pasillo era un **dibujo en relieve** sobre el muro | La bahía tiene un **hueco de verdad** de 1.00 × 2.15 y una hoja suelta |
| El vestíbulo y el ala pedían E | Son paso libre: el cancel del ala va con las hojas abiertas |
| Las escenas se cargaban solo al cruzar | `CargadorSalas` las carga al acercarte y las descarga al alejarte |
| Se subía a la planta alta por un trigger | Se sube por la escalera; la planta alta se carga sola |

- **`Scripts/World/PuertaSala.cs`**: la hoja gira 95° sobre su bisagra en 0.55 s, suena
  (`door_open` / `door_close` por `NoiseBus`, así que el monstruo lo oye igual) y su collider
  estorba cerrada y deja pasar abierta. Si la sala de detrás no está cargada, la pide y espera
  hasta 3 s antes de abrir: nunca se abre a un agujero negro.
- **`Scripts/Systems/CargadorSalas.cs`**: lista de salas con su puerta, su caja y dos radios. Se
  mide la distancia **a la puerta** (medirla a la caja cargaba las cuatro aulas a la vez, porque
  el pasillo va pegado a ellas); la caja solo sirve para no descargarte la sala donde estás.
  Carga en segundo plano (`LoadSceneAsync` con `backgroundLoadingPriority = Low`) y de una en
  una. También apaga el tope invisible del final del pasillo cuando el vestíbulo ya está cargado.
- **El hueco de la bahía**: el kit del pasillo ya no tiene script (solo queda el .blend), así que
  `salas/16_puertas.py` **recorta el FBX que usa Unity**: lo importa, parte el muro por los cuatro
  lados de la puerta, borra lo de dentro, cose el derrame a mano y lo vuelve a exportar con el
  mismo nombre y las mismas UV (el horneado que ya existía sigue valiendo). El original está en
  `salas/_fuentes/SM_WallBayDoor_original.fbx`.
  Dos cosas que costaron: sin **partir** antes las caras del muro (cuadriláteros de 6.5 m) el
  borrado solo se llevaba el relieve de la puerta pintada; y `bmesh.ops.bridge_loops` cosía una
  telaraña de caras cruzando el hueco, así que el derrame son tres cuadros puestos a mano.
- Piezas nuevas: **`BK_HojaPuerta`** (la hoja, con el origen en la bisagra) y **`BK_WallVano`**
  (el módulo de 1.00 m con hueco y marco, sin hoja) para la puerta del baño de hombres.

#### 2. Rendimiento

Lo que se encontró midiendo en Play (`UnityEditor.UnityStats`) y lo que se hizo:

| Problema | Arreglo |
| --- | --- |
| **7 lámparas con sombras suaves** solo en Level_01 = 42 mapas de sombra por frame (URP avisaba de que no cabían en el atlas) | `Scripts/Systems/GestorSombras.cs`: solo las **2 más cercanas** proyectan sombra; las lejanas se apagan enteras |
| Distancia de sombra **50 m** y 4 cascadas en un edificio donde no se ve a más de 20 | 22 m y 2 cascadas |
| SSAO a resolución completa | a media, con desenfoque medio |
| `RequireOpaqueTexture` encendido sin que ningún shader lo use | apagado (una copia de pantalla menos por frame) |
| **70 texturas de 2048** residentes (~600 MB de VRAM) | **streaming de mipmaps** con presupuesto de 384 MB (192 en Mobile): se carga solo el nivel que se ve |
| Todas las salas cargadas a la vez o ninguna | streaming por cercanía (arriba) |

Medido en el mismo sitio del pasillo, con la misma ventana de Game:

```
                     antes      después
shadowCasters         1043         213
luces con sombra         7           1-2
draw calls (1 escena)  893         687
```

`GestorSombras` tuvo una trampa: `LamparaTerror` escribe `luz.enabled` en **cada frame** para el
parpadeo, así que apagar la luz no servía de nada (se volvía a prender sola). Las lejanas se
desactivan por GameObject.

Menú nuevo **`Tools → TurnoNocturno → Rendimiento`**: 1 ajustes de render, 2 streaming de
mipmaps, 3 gestor de sombras en Level_01, 4 hornear occlusion culling, 5 informe.

> Probado en Play: se camina el pasillo y se ve el vestíbulo y las 4 puertas del ala al fondo,
> sin cartel de "pulsa E" y sin negro; la puerta del baño de mujeres se abre con E y se entra
> andando (el jugador pasa de x = -0.85 a x = -3.75 sin teletransporte); el cancel del ala se
> cruza por cualquiera de sus dos hojas. Capturas: `ronda10-pasillo.png`,
> `ronda10-puerta-abierta.png`, `ronda10-cruce.png`.


### Planta alta con salas (2026-11-21)

`Pasillo_P2` ya tenía sus cuatro bahías con puerta, en el mismo sitio que abajo, pero detrás no
había nada. No hay fotos de las salas de arriba (solo de la escalera), así que, por indicación
del usuario, **se repiten las de abajo**, cada una encima de la suya:

| Abajo | Arriba | Puerta (Unity) |
| --- | --- | --- |
| Aula_101 | **Aula_201** | (−1.77, 3.54, −2.50) |
| Aula_102 | **Aula_202** | (1.77, 3.54, −2.50) |
| Lab_Computo | **Lab_Computo_P2** ("Laboratorio de cómputo 2") | (1.77, 3.54, 16.50) |
| Bano_Mujeres | **Bano_Mujeres_P2** | (−1.77, 3.54, 16.50) |

Aula_103 no se repite: abajo no tiene puerta y arriba tampoco tendría.

**Cómo se hace, sin pasar por Blender:** `Dev_SetupAulasUTEZ.SalasPlantaAlta` copia la sala del
`layout_aulas.json` y le suma 3.50 a las instancias, a las losas y a la base de las gradas
(`desde`). Cada sala lleva un `baseZ` (0 o 3.5) que ahora usan la puerta, la caja del cargador, el
fondo exterior y las colisiones. Antes esos sitios tenían fija la altura de la planta baja.

```
Tools → TurnoNocturno → Aulas UTEZ → 5 - Salas de la planta alta   (solo las de arriba; no toca las de abajo)
Tools → TurnoNocturno → Aulas UTEZ → 3 - Puertas y carga por cercania (Level_01)
```

Si el proyecto está en terror, el 5 deja cada sala con sus materiales y su capa de terror
**prendida** (`Dev_TemaTerror.PrepararEscenaNueva`). Las escenas nuevas también están en las
listas de `Dev_TemaTerror` y `Dev_Optimizacion`.

**Tres cosas que se corrigieron por el camino:**

1. **La planta alta se descargaba bajo los pies.** Estaba registrada en el cargador con una caja de
   2 × 2 × 2 m en lo alto de la escalera, con radio de descarga 20. A mitad del pasillo de arriba
   ya estabas a más de 20 m y fuera de la cajita, así que la escena se descargaba. Ahora la caja
   es todo el piso de arriba (y de 3.35 a 6.85 de alto), y con los pies en la planta baja nunca
   se está dentro.
2. **Las dos plantas se cargaban a la vez.** La puerta de arriba está 3.50 m sobre la de abajo y
   la distancia era en 3D. Cada sala del cargador trae ahora `alturaMin` / `alturaMax`: las de
   arriba cuentan con los pies a 2 m o más, y las de abajo hasta 3.3. El vestíbulo, de doble
   altura, no tiene límite.
3. **Las losas reescribían materiales de la versión normal** con el shader de terror
   (`SinMapasHorneados` copiaba la loseta del pasillo, que en terror ya es de terror). Ahora copia
   siempre de la versión normal.

> Probado en Play: se sube por el descanso, se recorre el pasillo de arriba de punta a punta sin
> que se descargue, cada puerta de arriba abre y se cruza caminando (el CharacterController
> empujado a través del hueco, igual que las de abajo), hay piso en las cuatro salas (3.54) y al
> bajar se descarga todo lo de arriba. Las salas de arriba se ven como las de abajo con terror:
> el Aula 201 tiene 8 lámparas vivas, las mismas que el Aula 101.

### Planta alta: el juego (2026-11-21, segunda parte)

**Decisión del usuario:** la planta alta es parte del **nivel 1** y la **llave está arriba**. Hay
que subir, y el monstruo te puede seguir. El nivel 2 no cambia.

```
Tools → TurnoNocturno → Planta alta → 1 - Juego de la planta alta (Level_01)
Tools → TurnoNocturno → Aulas UTEZ → 6 - Ventana al fondo de la planta alta
```

| Qué | Cómo |
| --- | --- |
| **Llave** | `Pickup_Key_Aula`, al laboratorio de arriba: el mismo sitio, sobre la grada 2, 3.50 m más arriba: (7.20, 3.74, 8.60) |
| **Casilleros** | Zona nueva `PlantaAlta` con 5 `Locker_HideSpot`, en el mismo sitio que los de abajo. El director sella 1, como abajo |
| **Objetos** | Batería, lata y piedra, copias de las de abajo en su mismo sitio |
| **Patrulla** | 4 puntos más (`WP_P2_*`): tras el EXIT de abajo, el monstruo vuelve, sube, recorre arriba y baja |
| **NavMesh** | Se hornea con el vestíbulo y la planta alta abiertos (`Dev_PlantaAltaJuego.ConPlantaAltaAbierta`). Hay camino completo de abajo hasta el laboratorio de arriba (28 m) |
| **Textos** | "Nivel 1 — Docencia 4". Pasos: sube a la planta alta / consigue la llave en el laboratorio de arriba / baja y sal por el EXIT |
| **Fondo del pasillo de arriba** | Ya no hay puerta EXIT, sino una **ventana**. La fachada lateral lo muestra: sobre la puerta de abajo hay ventana. Se quitó el letrero y se puso un antepecho de 1.20 m (la pieza `Wall`) delante del vidrio |

Lo de juego vive en Level_01, bajo `PlantaAlta_Gameplay`, **fuera de `Pasillo_Gameplay`**. Si
estuviera dentro, 'Pasillo UTEZ' y 'Props UTEZ' bajarían los casilleros al pasillo de abajo. Las
salas son escenas que se descargan, y lo que viviera en ellas reaparecería.

**Lo que se corrigió para que dos pisos funcionen:**

| Problema | Arreglo |
| --- | --- |
| El monstruo atrapaba por distancia **horizontal**: justo debajo de ti, a través del techo | además, `MismoPiso` (menos de 1.75 m de diferencia de altura) |
| Al perderte, revisaba los casilleros más cercanos **en 3D**, y los del otro piso se colaban | solo los de su piso |
| `TryCatchHiddenIn` te sacaba del casillero sin comprobar que estuviera junto a él | mismo piso y a menos de 2.5 m |
| Las lámparas del techo de abajo parpadeaban con el monstruo arriba (le quedan a menos de un metro) | solo si está en el piso de la lámpara |
| Al continuar una partida guardada arriba, el piso de arriba llegaba 0.3 s tarde y se caía | `SaveSystem` llama a `CargadorSalas.RevisarYa()` al poner al jugador |
| Dos repasos inmediatos en el mismo frame cargaban **dos veces** la misma escena (el vestíbulo al continuar; el ala de Soporte tiene dos puertas) | `CargadorSalas._llegando` |
| Cualquier menú que re-horneaba el NavMesh lo hacía solo con Level_01 y borraba la planta alta | `HornearNavMesh` ahora siempre abre el vestíbulo y la planta alta |

> Probado en Play:
> - Con el monstruo justo debajo del jugador, no lo atrapa. Lo persigue por el pasillo de
>   abajo, sube la escalera, lo ve arriba y lo atrapa (46 s).
> - Al perderlo arriba, revisa solo los casilleros de arriba (`Locker_P2_03`, `_02`).
> - Sella uno por zona (`Locker_Lab_03`, `Locker_P2_05`).
> - La llave se recoge arriba y el objetivo se marca.
> - Guardar arriba y continuar: aparece de pie en el pasillo de arriba, sin escenas duplicadas.

**Queda así (a propósito o para después):**
- El monstruo no entra a las salas, ni abajo ni arriba: su radio (0.5) no cabe por la puerta de
  1.00 m. Las salas siguen siendo refugio, que es la decisión abierta de siempre.
- Lo "cerca" que no es atrapar ni buscar (los latidos, la música de persecución, la linterna que
  falla con `Avistamiento`) sigue siendo en 3D. Con el monstruo en el piso de abajo se siente a
  través del techo. Se puede ver como pista o limitar al piso.
- Al continuar una partida, los objetos del nivel reaparecen. Ya pasaba: la partida guarda el
  inventario, no lo que se recogió del mundo.
- Occlusion culling re-horneado (`Rendimiento → 4`) con las 13 escenas, incluidas la planta alta
  y sus salas. Frente a la puerta del Aula 202 hay 637 draw calls, en lugar de ~3 200 en el
  pasillo.

---

## Fase 7.7 — El exterior se conecta

Recién aquí se exporta a Unity lo que ya está modelado del exterior.

| # | Tarea |
| --- | --- |
| 7.7.1 | Hornear + exportar `TN_UTEZ_Docencia4_Exterior.blend` (mismo pipeline) |
| 7.7.2 | **Cuadrar el pasillo dentro del volumen del edificio** — un solo origen para interior y exterior. *Exterior ya crecido en Blender (2026-09-16); falta mover el interior al origen común en Unity* |
| 7.7.3 | Puerta principal ↔ vestíbulo: que la de fuera y la de dentro sean la misma |
| 7.7.4 | Level_03: vestíbulo → andador → estacionamiento → portón → victoria |
| 7.7.5 | Cielo nocturno, farolas rojas de globo, niebla |

**Ojo con 7.7.2:** ~~el pasillo mide 35.5 m en Y y el edificio 35.0 m — cuadran por diseño~~.
**Ya no cuadran**: desde el refactor del bloque central (2026-09-16) el interior tiene 20 m de
fondo y el bloque de acceso va en la fachada larga, a un lado del ala. Ver los dos caminos en
"Refactor del bloque central". La puerta lateral de cristal que ya está modelada en el exterior
**es** la puerta del fondo del pasillo (la del letrero EXIT).

---

## Fase 7.8 — Detalle de entorno (lo que se pospone)

Jardín delantero terminado, vialidad extendida, más vegetación, **Docencia 3 con su desnivel**
(`01-fachada/02-fachada-larga-letrero.jpeg`), muros de piedra volcánica.

Se retoma **después** de 7.7, cuando la huella del edificio ya no se vaya a mover.

---

## Fase 7.9 — Resto del campus

Edificio por edificio, cuando llegue la foto de distribución del campus. **No es requisito de
rúbrica** — es contenido extra.

---

## Medición pendiente (bloquea 7.5 y 7.7)

**¿Qué tan hondo es Docencia 4 de verdad?**

El exterior está modelado con 14 m. Si el pasillo es central, salen aulas de ~4.7 m de fondo, y
el lab de `08-laboratorio-computo-filas.jpeg` se ve bastante más profundo. Hay que resolverlo
antes de modelar aulas, porque determina si el edificio crece.

Formas de medirlo, de más barata a más cara:

1. **Foto aérea + regla conocida.** El largo del edificio son 35.5 m (medido con los pilares
   cada 7 m). Con eso de escala se mide el fondo en la vista satelital.
2. **Contar losetas** en las fotos de interior. La loseta del piso es de ~0.45–0.50 m.
3. **Pasos en sitio**: cruzar un aula contando pasos (~0.75 m cada uno).

Con cualquiera de las tres basta. **Si el edificio resulta más hondo, crece el edificio — el
pasillo no se toca** (regla dura del kit).

---

## Lo que las fotos de interior enseñan y al kit actual le falta

> Corrección (2026-09-09): al ver el pasillo ya montado en Unity, **la banda de vidrio alta sí
> existe** en el kit — está horneada en la pieza `WallBay` y se ve perfectamente sobre el paño
> beige. Aquí decía lo contrario; era un error de lectura de los renders de Blender.

Revisando `08-interior/` contra el kit ya montado, esto es lo que falta de verdad:

1. **Rejillas de clima en el plafón.** En las fotos, entre las luminarias hay cuadros oscuros
   con lamas. Hay `CeilingTile`, `CeilingGrid` y dos tipos de lámpara, pero ninguna rejilla.
   Rompen la repetición del techo, que ahora mismo es muy regular.
2. **Props de pasillo**: botes de basura, señalización de salida verde, tableros de avisos,
   letreros de "Aula 3" en las puertas. Son planos con textura, casi cero polígonos — y le dan
   al pasillo el aire de edificio usado que tienen las fotos.
3. ~~**Un prop de escondite creíble** que sustituya a las cajas grises (ver 7.4).~~ Hecho: los
   dos casilleros de "Objetos del juego" (2026-09-17).

Todo esto entra en la 7.5, para hornear el plafón una sola vez y que sirva a pasillo y aulas.

---

## Orden corto, para tener a la mano

```
7.4  Pasillo jugable        HECHA (2026-09-09)
7.5  Aulas + labs           HECHA (2026-09-09)
7.6  Vestibulo + escaleras + planta alta   HECHA (2026-09-09)
7.7  Exterior conectado + Level_03         <- SIGUIENTE
7.8  Detalle de entorno + Docencia 3   (pospuesto a proposito)
7.9  Resto del campus                  (extra, no rubrica)
```

Arrastres abiertos: hoja de puerta como pieza aparte, `EndCap` que cierre la seccion, 2 aulas
mas para las otras 2 puertas y decidir si el enemigo entra a las aulas. Ya salieron de la lista
las sondas de reflejo (26 horneadas en 7 escenas), el fusible, la terminal de guardado (ahora es
la grabadora de carrete), la llave del laboratorio y los escondites, que ya son casilleros.
El panel electrico y el porton se rehacen en la ENTRADA PRINCIPAL, no en Docencia.

Regla que nos ha funcionado y se mantiene: **cada fase termina con algo que se puede jugar o
mirar**, no con un asset a medias.
