# Sonido — qué suena, de dónde sale y cómo se cambia

*Ronda 7, 2026-09-18.* Todo el juego tiene sonido: el jugador, el edificio, el monstruo, la
persecución, los menús y el inventario. Los archivos son de **Kenney** (CC0) y **Mixkit**
(licencia gratuita para videojuegos); créditos, licencias y la lista de cada archivo en
[`CREDITOS.md`](CREDITOS.md).

---

## 1. Dónde está cada cosa

| Dónde | Qué |
| --- | --- |
| `05-arte/audio/descargas/kenney/` | Los 3 paquetes de Kenney (zip + carpeta con su `License.txt`) |
| `05-arte/audio/descargas/mixkit/` | Los 46 WAV de Mixkit tal cual se bajaron: `<número>_<nombre>.wav` |
| `05-arte/audio/preparar.py` | Recorta, nivela y deja los sonidos en Unity con nombre en español |
| `05-arte/audio/analizar.py` | Duración, canales, pico y volumen promedio de una carpeta de WAV |
| `05-arte/audio/sintetizar.py` | Los 24 WAV sintetizados de la 3a parte (grabadora, golpes de reserva) |
| `05-arte/audio/sintetizar_susto.py` | Los dos del susto de ver al monstruo (ronda 8): `Tension/Avistamiento_Golpe` y `Avistamiento_Zumbido` |
| `Assets/_Project/Audio/{Jugador,Mundo,Ambiente,Monstruo,Tension,UI,Impactos}/` | Los 122 archivos preparados |
| `Assets/_Project/Audio/SFX/` | Los sintetizados |
| `Assets/_Project/Resources/Audio/BancoSonidos.asset` | **El banco**: qué clip va en cada cosa y los volúmenes |
| `Scripts/Audio/SonidosJuego.cs` | El que pone el sonido de todo (se crea solo al empezar) |
| `Scripts/Audio/VozMonstruo.cs` | La voz y los pasos del monstruo (se la pone SonidosJuego) |
| `Scripts/Audio/Sonido.cs` | Sonido 3D de una vez y la caída con la distancia |
| `Scripts/Editor/Dev_SetupSonidos.cs` | Menú `Tools → TurnoNocturno → Sonido → 1 - Banco y lanzables` |
| `Scripts/Editor/Dev_AudioImporter.cs` | Reglas de importación (mono/estéreo, en memoria o en streaming) |

`SonidosJuego` **escucha** lo que ya pasa en el juego; casi no hubo que tocar los scripts de
juego:

- el `NoiseBus` (el mismo aviso de ruido que oye la IA),
- eventos nuevos de una línea: `EnemyBrain.CambioEstado`, `CriaturaProcedural.Pisada`,
  `PlayerHideController.Escondite`, `ItemPickup.Recogido`, `DistractorThrower.Lanzado`,
  `Door.Desbloqueada`,
- llamadas de una línea donde el juego ya avisaba algo: `SonidosJuego.Boton` (menús),
  `.Error()`, `.Confirmar()`, `.Tick()`, `.Cambiar()`, `.Soltar()`.

---

## 2. Qué suena y cuándo

**El jugador** (se oye "adentro": 2D)

| Cuándo | Sonido | Detalle |
| --- | --- | --- |
| Caminar / correr / agachado | `Paso_Loseta_1–5` | Nunca el mismo dos veces seguidas; agachado casi no se oye |
| Prender o apagar la linterna | `Linterna_Clic_1/2` | |
| Poner batería | `Bateria_Clic` | |
| Sacar o guardar algo de la barra (1–4, rueda) | `Recoger_*` / `Guardar` | Roce de ropa; con el inventario abierto hablan los sonidos de interfaz |
| Recoger algo del piso | `Recoger_*` | A la vez que la mano va por él |
| Lanzar | `Lanzar_1/2` | Y al caer, el golpe de su material (abajo) |
| Miedo (monstruo a menos de 14 m, buscando o persiguiendo) | `Latido_1/2`, `Latido_Fuerte` | De 66 a 150 latidos por minuto; el fuerte con mucho miedo |
| Estamina abajo del 45 % (o mucho miedo) | `Respiracion_Agitada` | Sube y baja poco a poco |

**El edificio** (3D: se oye de dónde viene)

| Cuándo | Sonido | Detalle |
| --- | --- | --- |
| Abrir / cerrar una puerta | `Puerta_Abre_1–3` / `Puerta_Cierra_1–4` | Hasta 22 m |
| Puerta cerrada (forcejeo) | `Puerta_Cerrada_1/2` | |
| Abrir con la llave | `Puerta_Llave` | La puerta suena más bajo para que se oiga la cerradura |
| El monstruo abre una puerta **persiguiéndote** | `Puerta_Portazo` | |
| Puerta de un aula (cambias de escena) | `Puerta_Abre_*` y luego `Puerta_Cierra_*` | En el jugador (2D): la cierras detrás de ti |
| Meterte a un casillero / salir | `Casillero_Abre` + `Casillero_Cierra` / `Casillero_Pestillo` + `Casillero_Abre` | |
| Panel eléctrico | `Panel_Negado`, `Panel_Interruptor` + `Panel_Encendido`, `Panel_Zumbido` (siempre, 9 m) | |
| Portón | `Porton_Abre`, `Porton_Cerrado` | |
| Grabadora (punto de guardado) | `Grabadora_Boton` al grabar, motor y paro (SFX) | |
| Lámparas encendidas | `Lamparas_Zumbido` | En las 6 más cercanas, se oye a 7 m |
| Siempre | `Ambiente_Terror` + una capa al azar (`Viento_Interior`, `Aullido_Interior` o `Ambiente_Tumba`) | Estéreo; en persecución baja a la mitad |
| Cada 22–55 s | Un susto lejos (7–15 m): crujido, golpes en una puerta, herramienta, llaves, portazo o rechinido | Nunca en el game over |
| Cada 1–2 min | `Goteo` en algún lugar a 6–12 m | |

**El monstruo** (`VozMonstruo`, 3D; a más de 32 m ya no se oye)

| Cuándo | Sonido |
| --- | --- |
| Siempre | Respira (`Respira_1–3`, con pausas; persiguiendo, más fuerte y sin pausa) |
| Cada 7–16 s mientras ronda o busca | Gruñe (`Grune_1–4`) |
| Empieza a perseguirte | Grita (`Grito_1/2`) |
| Oye algo y va a ver | Jadea (`Jadeo`) |
| Te atrapa | Ruge (`Atrapa`) |
| Cada pata que planta (`CriaturaProcedural.Pisada`) | `Paso_1/2` (pesado) o `Paso_Carne_1–3` (las manos) ahí donde pisa, hasta 24 m |

**La tensión y el final** (2D)

| Cuándo | Sonido |
| --- | --- |
| Empieza una persecución | `Golpe_Susto` + `Inicio_Persecucion`, y `Cama_Persecucion` mientras dure |
| Te pierde | La música se va 4 s después |
| Te atrapa | `Fin_Partida` (y el latido se calma) |
| Nivel completo o escapar | `Fin_Nivel` (campana grave) y el edificio se va callando |
| **Lo ves** (ronda 8, `Avistamiento`: en pantalla, sin nada enfrente y con luz; no más de una vez cada 12 s) | `Avistamiento_Golpe` (subgrave) + `Avistamiento_Zumbido` (pitido de oído); el ambiente **se calla** 2.5 s y vuelve despacio; el corazón da un salto |
| Una lámpara de terror que parpadea vuelve a prender | El chasquido del arrancador (`Panel_Interruptor` agudo y bajito, en la lámpara) |

**La interfaz** (2D; los clics se oyen aun en pausa)

| Cuándo | Sonido |
| --- | --- |
| Botones de los menús | `Clic_1–3` |
| Abrir / cerrar el inventario | `Abrir` / `Cerrar` |
| Elegir otra casilla | `Tick` |
| Poner algo en la barra / quitarlo | `Cambiar_1–3` / `Soltar` |
| No se pudo (no cabe, nada que lanzar, linterna llena) | `Error` |
| Objetivo completado | `Confirmar` |
| Menú principal | La cama de ambiente, bajita |
| Pausa (ESC) | Se congela todo lo demás (`AudioListener.pause`) |

**Los lanzables** suenan al chocar con el golpe de su material, con el volumen según la
velocidad del choque: matraz → vidrio, taza → cerámica, grapadora → metal ligero, llave inglesa
y engrane → metal, lata → lata, teclado → plástico, piedra → piedra, ladrillo → ladrillo,
libro → libro.

---

## 3. Cambiar o agregar un sonido

1. **Bajarlo** a `descargas/` (con licencia clara) y anotarlo en `CREDITOS.md`.
2. **Darle su renglón** en `preparar.py`:
   - WAV de Mixkit (o cualquier WAV) → `MIXKIT_A_UNITY`: `(número, grupo, nombre, modo, opciones)`.
     Modos: `golpe` (quita el silencio del principio, corta en `dur` segundos y normaliza),
     `recorte` (saca de `desde` a `hasta`), `bucle` (funde el final con el principio y nivela
     a `rms` dB). `mono=False` para lo que no es 3D (ambientes, música, cosas del jugador).
   - OGG de Kenney → `KENNEY_A_UNITY`: `(paquete, archivo, grupo, nombre)`; se copia tal cual.
   - **Variantes:** `Nombre_1`, `Nombre_2`… Unity toma todas las que haya (hasta 12) y elige una
     al azar cada vez. Para tener más pasos basta con agregar `Paso_Loseta_6`.
3. **Correrlo** con el Python de Blender (en la consola de Windows no hay Python):
   ```
   "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --python preparar.py
   ```
4. **En Unity** (fuera de Play y con las escenas guardadas):
   `Tools → TurnoNocturno → Sonido → 1 - Banco y lanzables`. Reimporta con sus reglas, arma el
   banco, pone los golpes a los lanzables y el botón a la grabadora de los 3 niveles.
   (`Props UTEZ → 9 - Sonidos` también lo corre al final.)
5. **Si es un sonido nuevo** (no otra variante): un campo en `BancoSonidos.cs`, una línea en
   `Dev_SetupSonidos.Armar()` y dónde tocarlo en `SonidosJuego` o `VozMonstruo`.

Para cambiar **solo el volumen**, no hace falta nada de eso: se abre `BancoSonidos.asset` y se
mueven los deslizadores (abajo).

---

## 4. Volumen y distancia

`BancoSonidos.asset` tiene un volumen por familia; es lo que haría un Audio Mixer (Fase 8.1)
sin tener que armarlo:

| Deslizador | Valor | Qué mueve |
| --- | --- | --- |
| `volPasos` | 0.45 | Pasos del jugador |
| `volMundo` | 0.85 | Puertas, casilleros, panel, portón, lámparas |
| `volAmbiente` | 0.35 | Las camas de ambiente (y el dron del menú, a 60 %) |
| `volSustos` | 0.55 | Sustos lejanos y goteo |
| `volMonstruo` | 1.00 | Voz y pasos del monstruo |
| `volTension` | 0.70 | Golpe de susto, persecución, fin de partida, campana |
| `volCuerpo` | 0.60 | Latido, respiración, linterna, recoger, lanzar |
| `volInterfaz` | 0.50 | Menús e inventario |

El **volumen maestro** es el deslizador de los menús (principal y pausa; `AudioListener.volume`).

**Distancia.** Lo 3D usa `Sonido.Caida(fuente, min, max)`: completo hasta `min` metros, a la
mitad al doble de distancia (como la caída logarítmica de Unity) y **cero** en `max`. La de
Unity, pasando `max`, se queda en `min/max`: la respiración del monstruo se oía bajito desde
cualquier punto del edificio.

| Sonido | min → max |
| --- | --- |
| Voz del monstruo | 2.5 → 32 m |
| Pasos del monstruo | 1.5 → 24 m |
| Puertas | 1.5 → 22 m |
| Portón / panel encendido | 2 → 35 m / 2 → 30 m |
| Sustos lejanos | 2 → 30 m |
| Goteo | 1 → 14 m |
| Zumbido del panel / lámparas | 0.6 → 9 m / 0.8 → 7 m |
| Golpes de los lanzables | 1.5 → 25 m |

**Reglas de importación** (`Dev_AudioImporter`, se aplican solas a lo que entra a
`Audio/<grupo>/`): mono todo lo que suena en 3D; estéreo las camas de ambiente, `Tension/`, la
respiración y el latido del jugador y `UI/`. Lo largo (ambientes, persecución, zumbidos, goteo)
se lee en *streaming*; lo corto se descomprime al cargar para que suene sin retraso.

---

## 5. Cómo probarlo

Con audífonos, en `Level_01` y en Play:

1. Quieto: ambiente, alguna lámpara zumbando cerca, el goteo lejos; a los 12–25 s el primer
   susto lejano (hay que voltear: viene de un lado).
2. Caminar, correr (más fuerte) y agacharse (casi nada). Correr hasta cansarse: respiración.
3. F: clic de la linterna. Tab: inventario (abrir, elegir casilla, arrastrar a la barra, clic
   derecho en la barra para quitar). 2–4 y la rueda: roce al sacar o guardar.
4. Meterse a un casillero y salir.
5. Acercarse al monstruo: se le oye respirar y pisar antes de verlo; el latido sube. Si te ve:
   grito, golpe de susto y música; escapar y esconderse: a los 4 s se va la música.
6. Dejarse atrapar: rugido y el barrido final; el latido se calma.

> Para probar sin que el monstruo te atrape (a los ~20 s te alcanza y todo queda congelado),
> se apaga el componente `EnemyBrain` del `Enemy_Espectro` en el Inspector durante el Play.

---

## 6. Trampas (lo que salió mal y por qué)

1. **Sonaba "recoger" al empezar cada nivel.** `SonidosJuego` se crea con
   `RuntimeInitializeOnLoadMethod(AfterSceneLoad)`, que corre **antes** de los `Start`; luego
   `QuickBar.Start` saca la linterna y eso parecía un cambio. Arreglo: los primeros 3 cuadros y
   0.75 s después de cargar no suena nada de eso (por cuadros también, porque el primer cuadro de
   una escena pesada puede tardar más que la ventana).
2. **La caída logarítmica de Unity nunca llega a cero** (ver 4). Todo lo 3D usa `Sonido.Caida`.
3. **El game over y el nivel completo no son pausa:** ponen `timeScale` en 0 sin `IsPaused`, y lo
   que usa tiempo sin escala seguía: sustos y latido sobre la pantalla de game over. Ahora con el
   juego congelado no hay sustos y el latido se calma.
4. **Terminar el nivel perseguido** dejaba la música de persecución para el nivel siguiente (el
   monstruo se queda en `Chase` para siempre). Al cargar, la persecución sigue solo si alguien
   persigue de verdad en lo cargado; entrar a un aula (carga aditiva) no la corta.
5. **Las puertas de aula** cargan el aula aparte y mueven al jugador: el sonido 3D se quedaba en
   el pasillo y se cortaba. Suenan en el jugador.
6. **La llave se perdía** bajo la puerta (la cerradura va 13 dB más bajo que la puerta al abrir):
   la puerta abierta con llave va al 55 %.
7. **Las lámparas y el goteo seguían en el menú**, en los lugares del nivel anterior. Sin
   jugador se detienen.
8. **Las grabadoras viven en cada nivel** (no en un prefab) y las escenas se guardan en binario:
   el botón de cinta se pone abriendo cada escena (`Dev_SetupSonidos.Grabadoras`).

---

## 7. Dónde buscar más sonidos

Antes de bajar algo: **revisar la licencia de ese sonido** y anotarlo en `CREDITOS.md`.

| Sitio | Licencia | Bueno para | Ojo |
| --- | --- | --- | --- |
| [Kenney](https://kenney.nl/assets) (categoría *Audio*) | CC0 (dominio público) | Interfaz, golpes, pasos por superficie | Sin cuenta; lo más fácil |
| [Mixkit](https://mixkit.co/free-sound-effects/horror/) | Mixkit Free License | Terror, monstruos, ambientes, puertas | Sin cuenta; no subir los WAV sueltos ni en un repositorio público (ver `CREDITOS.md`) |
| [Freesound](https://freesound.org) | Cada sonido la suya: CC0, CC-BY (dar crédito) o CC-BY-NC (no comercial) | Grabaciones reales de todo: pasillos, lámparas, casilleros | Cuenta gratis; filtrar por licencia (mejor CC0) |
| [Sonniss — GDC Game Audio Bundle](https://sonniss.com/gameaudiogdc) | Libre de regalías, uso comercial, sin crédito | Calidad profesional, gigas de sonidos | Descargas enormes (decenas de GB) |
| [Pixabay](https://pixabay.com/sound-effects/) | Pixabay Content License (gratis, sin crédito) | Ambientes y efectos variados | No venderlos sueltos |
| [OpenGameArt](https://opengameart.org) | Varía (CC0, CC-BY, GPL…) | Paquetes hechos para juegos | Revisar cada uno |
| [BBC Sound Effects](https://sound-effects.bbcrewind.co.uk) | RemArc: solo personal, educativo o de investigación | Grabaciones de archivo excelentes | **No** sirve si el juego se publica |
| Grabar en la UTEZ | Nuestros | Puertas, casilleros, pasillo, lámparas de **ese** edificio | Con el celular basta; grabar en silencio, de cerca |

Palabras que funcionan en los buscadores (en inglés): *fluorescent hum*, *locker open*,
*metal door creak*, *footsteps tile*, *horror ambience*, *drone*, *monster breathing*,
*heartbeat*, *stinger*, *keys drop*, *switch click*.
