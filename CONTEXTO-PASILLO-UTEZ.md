# Contexto — Pasillo modular UTEZ (Fase 7 arte)

> Escrito el 2026-09-06 al terminar el pipeline Blender → Unity. Léelo antes de tocar el kit
> del pasillo. La doc larga está en `Documentacion juego/02-tecnico/19-fase7-arte-blender.md`.
>
> **Actualización 2026-09-09 — la 7.4 ya está hecha.** `Level_01` se juega **dentro del pasillo
> real**, no en el blockout gris. Todo se rehace con un menú:
> `Tools → TurnoNocturno → Pasillo UTEZ → 4 - Convertir Level_01 al pasillo (7.4)`
> (`Scripts/Editor/Dev_SetupPasilloLevel01.cs`). El blockout está **desactivado, no borrado**.
>
> **Ojo si tocas el builder:** se corrigió un bug de rotación que afectaba a TODAS las piezas
> rotadas (el letrero se leía `TIX3` y las puertas caían en el pilar equivocado). Ver
> "Conversión de ejes" más abajo. No lo revientes.
>
> Plan del interior y qué sigue (7.5, aulas y labs):
> `Documentacion juego/02-tecnico/20-fase7-interior-docencia4.md`.

## Qué se hizo

Se modeló y horneó en Blender un kit modular de un pasillo real de la UTEZ (Emiliano Zapata,
Morelos) para **Turno Nocturno: UTEZ**, y se importó a Unity ya armado y verificado.

Estilo: **lowpoly / PSX-lite jugable**, no realismo AAA. El pasillo completo son ~17 000
polígonos y 1360 objetos.

Fuente Blender: `Documentacion juego/05-arte/blender/TN_UTEZ_KitModular_Claude.blend`
(tiene dos juegos de materiales: los procedurales para renders, y los horneados para Unity).

## Reglas duras del kit — NO cambiar sin avisar

| Regla | Valor |
| --- | --- |
| Unidades | metros, escala 1:1 |
| Loseta de piso y techo | **0.50 m** |
| Centros de pilares | **7.0 m = 14 losetas** |
| Pilares rojos | sobresalen **14 cm** de la cara del muro beige |
| Pasillo | 35.5 m largo × 3.401 m ancho libre × 3.05 m alto |
| Props | exactamente 3 bancas y 2 extintores (según foto de referencia) |
| Letrero del fondo | dice **EXIT**, tiene que ser legible desde el arranque |

El pitch estaba mal (13 losetas) y se corrigió alargando el pasillo de 32.5 a 35.5 m — nunca
se acorta. La retícula de losetas existente no se movió.

## Dónde está cada cosa

```
Assets/_Project/Art/
  Models/PasilloUTEZ/      15 SM_*.fbx + layout.json
  Textures/PasilloUTEZ/    66 PNG horneados
  Materials/PasilloUTEZ/   15 Mat_UTEZ_*.mat (URP Lit)
  Prefabs/PasilloUTEZ/     15 prefabs del kit
Assets/_Project/Scripts/Editor/
  Dev_PasilloUTEZ_Importer.cs    AssetPostprocessor
  Dev_SetupPasilloUTEZ.cs        menú Tools/TurnoNocturno/Pasillo UTEZ/ (pasos 0–3)
  Dev_SetupPasilloLevel01.cs     paso 4: convierte Level_01 (Fase 7.4)
Assets/_Project/Scripts/World/
  AulaDoor.cs              interacción de las 4 puertas de aula
Assets/_Project/Scenes/
  Level_01.unity           **el nivel de verdad: pasillo + lógica**
  Aula_101/102/103.unity   aulas, se cargan aditivamente desde sus puertas
  Lab_Computo.unity        laboratorio de cómputo con gradas
  Vestibulo.unity          BLOQUE CENTRAL: lobby + cruce + escalera + planta alta
  Bano_Mujeres.unity       baño de alumnas (los últimos 4 m del Aula_103)
  Ala_Soporte.unity        ALA NORTE: pasillo, centro de cómputo, soporte, bodega,
                           baños de docentes y el baño de alumnos
  Pasillo_P2.unity         el pasillo de arriba (mismo kit, subido 3.50 m)
  Pasillo_UTEZ_Art.unity   banco de pruebas del kit
```

**Cómo se recorre el edificio (desde la ronda 10, 2026-09-23):** todo se anda, **nada
teletransporta**. `Level_01` (pasillo de planta baja) tiene 4 puertas laterales con HOJA que se
abre con E (`Aula_101`, `Aula_102`, `Lab_Computo` y `Bano_Mujeres`); el final del pasillo da al
`Vestibulo` por un vano abierto, sin pulsar nada; del cruce salen al norte el cancel de
**Soporte y Sistemas** (con las hojas abiertas, `Ala_Soporte`) y, junto a la escalera, la puerta
del **baño de hombres**; y por la escalera se sube a `Pasillo_P2`. `Aula_103` se recortó a 10 m y
cedió su puerta al baño de mujeres: hoy no tiene entrada propia (pendiente de su rediseño).

Las escenas se cargan y descargan **por cercanía** (`Scripts/Systems/CargadorSalas.cs`, en
Level_01): al acercarte a una puerta su sala entra en segundo plano y al alejarte se va. Por eso
ya no se ve negro por la boca del vestíbulo. Las hojas (`Scripts/World/PuertaSala.cs`) viven en
Level_01, que siempre está cargada. Lo pone todo
`Tools → TurnoNocturno → Aulas UTEZ → 3 - Puertas y carga por cercania`.

**Planta real (desde 2026-09-16):** el `Vestibulo` es el bloque central del edificio y ocupa
todo el fondo (20 m): el **acceso** está en la fachada larga, del mismo lado que las ventanas
del Lab (+X de Unity); el **pasillo de aulas** entra al cruce por -Z; la **escalera** está al
fondo (-X), subiendo hacia un vidrio de doble altura y girando a la izquierda; el ala norte
(+Z) **ya no es un cancel ciego**: lleva al pasillo de Soporte y Sistemas (`Ala_Soporte`). Desde el lobby mirando al fondo, el pasillo sale a la izquierda,
como en `04-acceso-vestibulo-interior.jpeg`.
Todo son cargas aditivas y todo está modelado **en las mismas coordenadas de mundo**, así que
las escenas encajan solas. Altura de piso a piso: **3.50 m**.

**Desde 2026-09-16:**
- **Pilares:** el prefab `PillarRed` del pasillo usa el modelo `SM_PilarVino` del kit de aulas
  (`Dev_SetupPasilloUTEZ.Sustitutos`, menú `Pasillo UTEZ/5 - Pilares vino`). Lleva un desfase de
  −1.55: el pilar del pasillo tiene el origen al centro y el de aulas en la base.
- **Luces de las escenas de aulas:** van justo bajo la lámpara (bounds del renderer). Antes
  quedaban 12 cm bajo el piso.
- **`layout_aulas.json` trae `escala`** por instancia (muros del cruce en módulos).
- Aulas, lab y vestíbulo usan los **acabados del pasillo** (loseta, plafón, muro, zoclo).
- **2026-09-16 (3a parte): piso, plafón y lámparas de aulas, lab y vestíbulo se arman con los
  PREFABS del pasillo** (`FloorTile`, `FloorGrout`, `CeilingTile`, `CeilingGrid`,
  `CeilingLampOn/Off`) desde `Scripts/Editor/Dev_LosasPasilloUTEZ.cs`, a partir de las `losas`
  de `layout_aulas.json`. Si tocas esas piezas del kit, regenera también las aulas
  (`Aulas UTEZ/2, 3, 4`). Las mallas juntas quedan en `Art/Models/AulasUTEZ/Generados/`. El piso
  de las salas ya está a 0.04, como el del pasillo, y el lab tiene gradas con nariz diagonal
  (paso de 1.08 m tras las sillas), gradas hasta el muro del fondo, **dos pasos transversales**
  entre las alas en diagonal y el tramo recto (A 1.25 m, B 1.15 m; 2026-09-17) y la TV con el
  escritorio del profesor frente al paso A (fuera del pilar de y = −10.5); el locker-mueble está
  frente al paso B. La llave de Level_01 está en el piso de la grada 2 (x = 7.20).

**Objetos del juego (2026-09-17):**
```
Art/{Models,Textures,Materials,Prefabs}/Props/   25 piezas horneadas (Mat_Prop_*, prefabs visuales)
Art/Textures/UI/                                 marco, panel, vineta, mano e iconos del inventario
Prefabs/Props/Proj_*.prefab, Roto_*.prefab       10 lanzables y sus pedazos
Prefabs/Interactables/Locker_HideSpot.prefab     con Visual_Normal / Visual_Sellado
ScriptableObjects/Items/Item_*.asset             15 fichas (icono, modelo en mano, proyectil)
Scripts/Inventory/{Inventory,QuickBar,ItemPickup,ItemDefinition}.cs   inventario y barra rapida
Scripts/UI/{InventarioUI,InventarioTexturas}.cs  pantalla de inventario + barra (OnGUI)
Scripts/Editor/Dev_SetupPropsUTEZ.cs             menú Tools/TurnoNocturno/Props UTEZ/ (1–9, Todo)
```

**Sonido, reflejos y personaje (2026-09-17, 3a parte):**
```
Audio/SFX/                                       24 WAV sintetizados (impactos y grabadora)
Scripts/Audio/Sonido.cs                          fuente 3D temporal, tono al azar, volumen por golpe
Art/Textures/Reflejos/<escena>/Sonda_*.exr       26 cubemaps horneados en 7 escenas
Scripts/Editor/{Dev_ReflejosUTEZ,Dev_Estaticos}.cs   menú Tools/TurnoNocturno/Reflejos/
Art/{Models,Textures}/Props/SM_Cuerpo|Mano*|Brazo*|Pierna*|Mochila   el personaje (8 piezas)
Art/Materials/Personaje/Mat_Pj_*.mat             sus materiales horneados
Art/Prefabs/Personaje/Jugador_{Cuerpo,Manos}.prefab
Scripts/Player/CuerpoJugador.cs                  paso, respiración y agachado (con huesos desde la ronda 4)
Scripts/World/EspejoPlano.cs + Art/Shaders/EspejoPlano.shader   reflejo real en el vidrio
Scripts/Editor/Dev_SetupPersonajeUTEZ.cs         menú Tools/TurnoNocturno/Personaje/ (1–3, Todo)
```
**Sonidos:** en la 3a parte se generaron con `Documentacion juego/05-arte/audio/sintetizar.py`
(Python puro, sin librerías). **Desde la ronda 7** (abajo) hay sonido en todo el juego con
descargas de Kenney y Mixkit; de los sintetizados quedan los de la grabadora.

**Capas nuevas:** `Jugador` (8) para el cuerpo, que la cámara del jugador **no** ve pero sí sale
en sombras y en el espejo, y `ManosFP` (9) para las manos y la linterna, que el espejo no ve.
La linterna va en la mano **izquierda**; la derecha lleva lo de la barra rápida.
**Catálogo de objetos:** `Documentacion juego/05-arte/CATALOGO-OBJETOS.md` (miniatura, nombre,
medidas y uso de los 74 objetos). Para pedir algo, se usa el nombre de ese catálogo.

**Inventario y barra rápida:** Tab o I abren el inventario (8 × 2, con descripción); la barra
tiene 4 lugares (mano + 3 objetos), teclas 1-4 o rueda. La linterna es un objeto de la barra:
F la saca y la prende, y al guardarla se apaga. Clic derecho lanza lo que traes o el primer
lanzable de la barra. El guardado ya conserva **cantidades**.

**Punto de guardado:** `Checkpoint_PC` es ahora una grabadora de carrete sobre una mesita con
luz cálida (`Art/Prefabs/Props/PuntoGuardado.prefab`). En Level_01 va contra el muro -X a
z = 12.90; el sitio anterior se encimaba con la banca.
Fuente: `Documentacion juego/05-arte/blender/TN_UTEZ_Props.blend` y `props/` (ver su `LEEME.md`).
Los pickups de Level_01/02/03 tienen el **pivote en el piso** y collider trigger: si
`Pasillo UTEZ/4` los vuelve a mover, lo hace a la altura del piso (0.04 en el pasillo, 0.24 en
la grada 2). Los 5 casilleros de Level_01 se reparten con `Pasillo UTEZ/5 - Recolocar lockers`
(x = ±1.37, esquivando pilares, vanos, bancas, extintores, terminal y pickups).

### Kit de aulas (Fase 7.5)

```
Art/{Models,Textures,Materials,Prefabs}/AulasUTEZ/    18 piezas horneadas
Scripts/Editor/Dev_SetupAulasUTEZ.cs                  menú Tools/TurnoNocturno/Aulas UTEZ/
```

Medidas duras: el edificio tiene **20 m de fondo**, así que cada aula es de **7.80 m de fondo ×
10.40 m de ancho × 3.05 m de alto**. Módulo de 2.60 m; **loseta de 0.52 m** (2.60 / 5) — tiene
que ser submúltiplo del módulo o los paneles horneados no casan entre sí.

Las aulas están modeladas **en las mismas coordenadas de mundo que el pasillo**, pegadas a él.
Por eso al cargarlas aditivamente encajan solas y no hay que reposicionar nada. Si alguien mueve
el root de una escena de aula, se despega del pasillo.

Fuente Blender: `Documentacion juego/05-arte/blender/TN_UTEZ_Aulas.blend`
Pipeline reutilizable: `05-arte/blender/tnlib.py` y `bakelib.py` (las trampas del horneado están
documentadas al principio de `bakelib.py`).
Los scripts que arman cada sala están en `05-arte/blender/salas/` — ver su `LEEME.md` para el
orden y las dos trampas (`commit()` deja huérfanas las instancias; los muros de linde van
dentro de su propia sala).

Las 15 piezas: `FloorTile` `CeilingTile` `PillarRed` `WallBay` `WallBayDoor` `EndCap` `Bench`
`Extinguisher` `DoorGlass` `CeilingLampOn` `CeilingLampOff` `ExitSign` `ExitText` `FloorGrout`
`CeilingGrid`.

**`WallBayDoor`** es la bahía de muro con puerta de aula; `WallBay` es la versión lisa. El
pasillo usa **4 con puerta y 6 lisas**. La puerta va **pegada al pilar** (vano en y 1.95..3.05
local, deja 0.20 m hasta el pilar), hoja crema lisa de 0.98 × 2.12 m retranqueada en su marco,
tal como se ve en `referencias-utez/03-pasillos/utez-pasillo-02.jpeg`. El conjunto es
**simétrico en X**, por eso la misma pieza sirve en muro izquierdo y derecho sin rotar.

### Dónde van las 4 puertas (esto es dato del edificio real, no decisión de diseño)

| Pilar (y) | Puerta |
| --- | --- |
| −17.5 (queda detrás del arranque) | **sí**, izq + der |
| −10.5 | no |
| −3.5 | no |
| **+3.5** | **sí**, izq + der |
| +10.5 | no |
| +17.5 | no |

Los pilares sin puerta son a propósito: **las aulas abarcan esos tramos**. La bahía centrada
en y = −14 lleva la puerta en su extremo −Y, así que va **rotada 180° en Z** (la pieza trae la
puerta en el extremo +Y). La bahía centrada en y = 0 va sin rotar.

Cada pieza es **una malla con un solo material**: el muro traía 4 materiales y el extintor 5,
y se colapsaron al hornear → 1 draw call por pieza.

## Cómo regenerar

Menú `Tools → TurnoNocturno → Pasillo UTEZ`:

0. **Reimportar FBX** — ajustes de importación explícitos
1. **Crear materiales y prefabs**
2. **Construir en la escena abierta** — lee `layout.json`, arma 1360 piezas + colisiones + luces
3. **Borrar pasillo de la escena**
4. **Convertir Level_01 al pasillo (7.4)** — construye el pasillo si falta, tapa el extremo
   cercano, apaga el blockout, recoloca el gameplay, cablea las 4 puertas, afina luces y hornea
   el NavMesh. **Guarda la escena.** Es re-ejecutable: no duplica ni acumula.

Los pasos 0–3 construyen bajo un root `Pasillo_UTEZ` en la escena **abierta** y no guardan
solos. El paso 4 sí guarda, porque su trabajo es dejar `Level_01` listo.

## Decisiones que hay que respetar (y por qué)

**Conversión de ejes: se mide, no se asume.** El FBX de Blender guarda los vértices en
coordenadas de Blender (Z arriba) y mete la rotación correctora en el *root* del objeto
importado. Por eso:
- El prefab **anida** el objeto importado bajo un root propio en vez de pisarle la rotación.
  Si alguien vuelve a hacer `SetPositionAndRotation(zero, identity)` sobre ese root, todas
  las piezas quedan acostadas.
- `DetectarEjes()` mide el **bounds en mundo del prefab instanciado**, no `mesh.bounds`.
- Resultado medido en este proyecto: `unity = (-bx, bz, -by)`.
- Al final `VerificarDimensiones()` exige 4.50 × 3.10 × 35.50 y grita en rojo si no cuadra.

**La rotación de cada pieza se CONJUGA, no se reconstruye.** (Bug corregido el 2026-09-09.)
`Rot()` construía la rotación con `LookRotation` apuntando a dónde va el +Y de Blender. Eso
dejaba **180° colados en toda pieza rotada**: el letrero del fondo se leía `TIX3` y las bahías
con puerta caían junto al pilar equivocado. El mapeo de ejes tiene determinante −1 (invierte la
quiralidad) y la malla importada ya lo trae dentro, así que lo correcto es
`R_unity = Map · R_blender · Map⁻¹`, que es lo que hace ahora usando `MapInv()`.
Sirve de prueba rápida: **si el letrero del fondo no dice EXIT al derecho, este bug volvió.**

**Las piezas horneadas son una sola malla.** La hoja de la puerta de aula está dentro de la
malla del muro, así que **no puede girar**: por eso las 4 puertas usan `World/AulaDoor.cs`
(trigger + prompt + ruido + carga aditiva del aula) y no `Door.cs`. Si se quiere una hoja que
gire, hay que exportarla aparte desde Blender.

**Una pieza = UN material.** Cada material de Blender genera una submalla en el FBX, y asignar
el material horneado con `sharedMaterial` solo llena la ranura 0: las demás se quedan vacías y
la pieza se ve de colores raros (nos salió todo amarillo). El export **colapsa cada pieza a un
solo material** antes de escribir el FBX. Si alguien vuelve a exportar sin colapsar, esto
reaparece — y además son 2–5 draw calls por objeto en vez de 1.

**El `EndCap` deja ver el skybox de lado** (hueco entre el marco de las puertas y el muro, en
los dos extremos). Tapado en Unity con cajas oscuras `Pasillo_UTEZ/Fondos`, sin collider. El
arreglo bueno es ensanchar la malla en Blender.

**Emisión.** Los PNG `_Emission` guardan solo el color; la intensidad va en el color HDR del
material: `CeilingLampOn` ×11, `ExitText` ×12, `ExitSign` ×1.7.

**`_MetallicSmoothness`** viene empaquetado a formato Unity: RGB = metallic, A = smoothness.
El importer lo pone en `Alpha Source: Input Texture Alpha` y sin sRGB. No lo toques.

**Vidrio horneado opaco** en su aspecto nocturno (casi negro, smoothness 0.93). Es como se ve
en el render de Blender y cuesta cero overdraw. Existe `_Opacity` (1 = opaco, 0 = vidrio) por
si algún día se quiere transparencia real.

**Colisiones**: piso y techo son **dos cajas**, no 1278 colliders de loseta. Solo muros,
pilares, bancas, puertas y `EndCap` llevan `BoxCollider` propio.

**El AssetPostprocessor está acotado** a las carpetas `PasilloUTEZ`, `AulasUTEZ` y `Props` de
`Art/Textures` y `Art/Models`. No debe tocar el resto del proyecto. En `Props` no genera UV de
lightmap: los FBX vienen a escala 1/100 y el desenvuelto vaciaba la malla de la llave.

## Pendientes reales

1. ~~Las aulas.~~ **Hechas las 4** (`Aula_101`, `Aula_102`, `Aula_103`, `Lab_Computo`) más el
   **vestíbulo con escalera** y la **planta alta** del pasillo. Todas son escenas aditivas.
   Menú: `Tools → TurnoNocturno → Aulas UTEZ → 1, 2, 3` y `4` para la planta alta.
   **El enemigo todavía no puede entrar a las aulas ni subir** (no hay NavMesh en esas escenas
   ni hueco físico en las puertas): es una decisión de diseño pendiente, no un bug.
2. ~~El extremo cercano es un vacío negro.~~ **Resuelto**, y ya no con el apaño: el
   `EndCap_Cercano` reflejado (remate + puertas de cristal) **se quitó el 2026-09-10**. El
   pasillo real solo lleva puerta en el extremo del EXIT; por el otro es la boca abierta al
   vestíbulo, que la cierra con su `BK_MuroPasillo` (vano de 4.50 m). Quedan dos cosas de las
   que depende: la `PlayerCamera` limpia a **negro** (antes al azul del template, que se colaba
   por cualquier hueco) y hay un `Tope_Cercano` invisible en z = 17.86 para no caerse por la
   boca mientras el vestíbulo no está cargado. El tope va **detrás** del trigger de la puerta,
   o el rayo del `Interactor` pegaría en él y no habría prompt.
3. **Las luces llevan un solo pase.** 35 Point lights a intensidad 0.85 / rango 6 y ambiente a
   noche. Falta decidir **realtime vs baked** y afinar. No apagues luces sueltas: los tramos
   oscuros ya vienen de la geometría (14 de 48 lámparas están apagadas) y la lámpara emisiva
   quedaría brillando sin luz.
4. **Se perdió la variación pieza a pieza.** En Blender cada loseta tenía tinte propio y la
   veta del piso era continua a lo largo de los 35 m; al hornear una sola loseta las 639
   quedan idénticas. Recuperar con `MaterialPropertyBlock` por instancia o color por vértice.
5. **1278 losetas son objetos sueltos.** Van marcadas como *Static* para el batching; falta
   **medir FPS**; si pesa, combinarlas por tramo.
6. ~~Falta decidir cómo se integra a `Level_01`.~~ **Resuelto**: se construye dentro de
   `Level_01`. `Pasillo_UTEZ_Art.unity` queda como banco de pruebas del kit.
7. ~~**Provisionales de la 7.4**: los 5 lockers son cajas grises y la llave está tirada en el
   pasillo.~~ Resuelto: la llave está en el lab (7.5) y los escondites son los casilleros de
   Blender (2026-09-17). Ya tienen modelo el **fusible** y la
   ~~**terminal** `Checkpoint_PC`~~ (ya es la grabadora de carrete). Siguen provisionales el
   **panel eléctrico** y el **portón de salida**.
8. ~~**Metales sin reflejos.**~~ **Resuelto (2026-09-17)**: 26 sondas horneadas en 7 escenas
   (`Tools → TurnoNocturno → Reflejos`), una cada 7 m del pasillo y una por sala, más el
   cubemap de ambiente. Los objetos se siguen horneando con el metal recortado a 0.5
   (`proplib.METAL_MAX`): subirlo es una prueba pendiente, ahora que ya hay con qué reflejar.
9. **El panel eléctrico y el portón van en la ENTRADA PRINCIPAL de la universidad**, no en
   Docencia 4 (dicho por el usuario el 2026-09-17). Los objetos grises de la Fase 5 siguen
   apagados en Level_01 como referencia y se rehacen cuando se arme esa área (7.7).
10. ~~**El personaje es el de omisión.**~~ **Rehecho (2026-09-18)**: el usuario pidió el
   personaje y el monstruo **tal cual** sus hojas de referencia. Los dos se modelaron desde
   cero en Blender (`props/11`–`16`): medidas sacadas de la hoja y la hoja proyectada como
   textura. Las manos de primera persona también son nuevas (`manos.py`). Ver `20-fase7` →
   "ronda 4". **Ronda 5 (2026-09-18):** escudo repintado como **UTEZ**; manos con 17 huesos que
   se mueven (`ManosPrimeraPersona`), anatomía rehecha (falanges de sección real, muñeca) y piel
   `TurnoNocturno/PielFP` con el rebote de la linterna; el monstruo pintado con sangre, con
   espasmos, ojos y goteo; el cuerpo quieto pasa el peso de un pie al otro. Ver "ronda 5".
   **Ronda 6 (2026-09-18):** según una captura de referencia del usuario, **una sola mano, la
   derecha**, empuña la linterna con la palma a la vista (pulgar a la cola), no se ve si no lleva
   nada y entra rápido al recoger algo del suelo; el cuerpo del espejo también lleva la linterna
   en la derecha; barra rápida (abajo a la derecha) e inventario sencillos. Ver "ronda 6".
   **Ronda 7 (2026-09-18):** **sonido en todo el juego** (Fase 8): Kenney (CC0) y Mixkit
   (licencia gratuita para videojuegos), preparados con `05-arte/audio/preparar.py`; el
   jugador, el edificio, el monstruo (se le oye venir), la persecución, el final, los menús y el
   inventario. Guía: `Documentacion juego/05-arte/audio/LEEME.md`; créditos: `CREDITOS.md`.
   **Ronda 8 (2026-09-19):** **versión de terror** del edificio como la referencia del usuario
   (pintura que se cae, plafón roto, basura, lámparas fundidas, niebla volumétrica, posproceso),
   con la **normal conservada** y un menú para cambiar entre las dos (`Tools → TurnoNocturno →
   Tema`); HUD mínimo; el susto de ver al monstruo. Guía: `02-tecnico/22-tema-terror.md`.

**Monstruo y personaje desde las hojas (2026-09-18, ronda 4):**
```
Art/Models/Personajes/SM_Monstruo.fbx, SM_Personaje.fbx   con armadura (Generic, sin optimizar)
Art/Textures/Personajes/BK_{Monstruo,Personaje}_*.png      horneadas de la malla alta
Art/Materials/Personajes/Mat_{Monstruo,Personaje}.mat
Art/Prefabs/Personajes/Monstruo.prefab                     + CriaturaProcedural (IK, sin clips)
Art/{Models,Textures}/Props/SM_ManoDer|Izq, BK_ManoDer|Izq_*   manos fijas (solo si faltan las ManoFP)
Scripts/Enemy/CriaturaProcedural.cs                        paso con IK, cabeza que mira, ondas
Scripts/Player/CuerpoJugador.cs                            ahora mueve huesos del personaje
Scripts/Editor/Dev_SetupMonstruo.cs                        menú Tools/TurnoNocturno/Monstruo/
```

**Ronda 5 (2026-09-18): manos vivas, escudo UTEZ, monstruo con sangre:**
```
Art/Models/Personajes/SM_ManoFP_Der.fbx                    la mano con 17 huesos (props/15–16; Izq ya no se usa)
Art/Textures/Personajes/BK_ManoFP_*.png, Gota_Sangre, Mancha_Sangre
Art/Materials/Personajes/Mat_ManoFP_Der|Izq.mat            shader TurnoNocturno/PielFP
Art/Materials/Personajes/Mat_Mon_{Gota,Mancha,OjoBrillo}.mat   sangre y ojos del monstruo
Art/Shaders/PielFP.shader                                  piel: luz que pasa el borde, trasluz, rebote
Scripts/Player/ManosPrimeraPersona.cs                      una mano: mostrar/ocultar, recoger, linterna u objeto, mirar, paso, miedo, lanzar
Scripts/Inventory/ItemPickup.cs                            evento Recogido (la mano va por él; el objeto espera 0.2 s)
Scripts/UI/InventarioUI.cs, InventarioTexturas.cs          barra abajo a la derecha e inventario sencillos, iconos de línea
Scripts/Flashlight/ReboteLinterna.cs                       la pared iluminada alumbra las manos
Scripts/World/DistractorThrower.cs, Interaction/Interactor.cs   eventos Lanzado / Interactuo
Player.prefab: PlayerCamera/{AnclaMano, AnclaLinterna}     QuickBar.handAnchor = AnclaMano
```

**Ronda 7 (2026-09-18): sonido en todo el juego:**
```
Audio/{Jugador,Mundo,Ambiente,Monstruo,Tension,UI,Impactos}/   122 archivos (Kenney .ogg, Mixkit .wav)
Resources/Audio/BancoSonidos.asset                         el banco: 87 sonidos y un volumen por familia
Scripts/Audio/SonidosJuego.cs                              pone el sonido de todo (se crea solo, DontDestroyOnLoad)
Scripts/Audio/VozMonstruo.cs                               respiración, gruñidos, grito y pasos del monstruo
Scripts/Audio/BancoSonidos.cs, Sonido.cs                   el banco; sonido 3D de una vez y caída que llega a cero
Scripts/Editor/Dev_SetupSonidos.cs                         menú Tools/TurnoNocturno/Sonido/1 - Banco y lanzables
Scripts/Editor/Dev_AudioImporter.cs                        reglas de importación (mono 3D, streaming lo largo)
Eventos nuevos: EnemyBrain.CambioEstado, CriaturaProcedural.Pisada, PlayerHideController.Escondite, Door.Desbloqueada
Llamadas de una línea: SonidosJuego.Boton (menús), .Error, .Confirmar, .Tick/.Cambiar/.Soltar (inventario)
```
Los originales y el script que los prepara viven fuera del proyecto:
`Documentacion juego/05-arte/audio/` (`descargas/`, `preparar.py`, `LEEME.md`, `CREDITOS.md`).
**Ojo:** la licencia de Mixkit no deja redistribuir sus sonidos "con archivos fuente": si este
proyecto se sube a un repositorio público, que sea privado o que los `.wav` de Mixkit queden
fuera de git (se regeneran con `preparar.py`).

**Ronda 8 (2026-09-19): la versión de terror (y la normal se conserva):**
```
Art/Terror/TemaTerror.asset                  pares material normal ↔ terror (57) y cuál está puesta
Art/Terror/Volumen_Terror.asset              posproceso + niebla de terror
Art/Terror/Materials/{PasilloUTEZ,AulasUTEZ,Props,Basura}/   mismos nombres, shader Deterioro
Art/Terror/Shaders/Deterioro.shader + DeterioroInput.hlsl     deterioro en coordenadas de mundo (SRP Batcher)
Art/Terror/Shaders/NieblaVolumetrica.shader  + Scripts/Terror/NieblaVolumetrica.cs (renderer feature del PC_Renderer)
Art/Terror/{Textures,Models,Prefabs}/Basura/ 16 piezas (Blender: 05-arte/blender/terror/basura.py)
Scripts/Terror/{TemaTerror,CapaTerror,LamparaTerror,NieblaTerror,Avistamiento}.cs
Scripts/UI/HudMinimo.cs                      HUD solo cuando hace falta (Opciones → HUD)
Scripts/Editor/Dev_TemaTerror.cs             menú Tools/TurnoNocturno/Tema/ (1–6)
Cada escena del edificio: objeto raíz "Terror" (CapaTerror): luces, plafón, basura, volumen
```
El proyecto quedó en **TERROR**. Lo normal no se movió de sus carpetas. **Antes de regenerar el
kit** con los menús `Pasillo/Aulas/Props UTEZ`: `Tema/3` (normal) → regenerar → `Tema/2` (terror)
→ `Tema/5` si cambió la geometría. Guía: `Documentacion juego/02-tecnico/22-tema-terror.md`.
Respaldo de antes del cambio: `_respaldos/2026-09-19_antes_del_terror/` (junto a esta carpeta).

**Opciones de gráficos (2026-11-21): que corra en las PCs del equipo.** Lo de antes quedó como
**Ultra**, sin tocar. Abajo hay cuatro niveles más (Muy bajo, Bajo, Medio, Alto) y un menú
`Opciones → Gráficos` (menú principal y pausa) con cada opción suelta. La primera vez que se
abre el juego, se mira la tarjeta de video y se elige un nivel solo.
```
Scripts/Systems/Graficos/NivelesGraficos.cs   los valores de cada nivel (lo único que hay que tocar para afinar)
Scripts/Systems/Graficos/ConfigGraficos.cs    lo guardado (PlayerPrefs "tn_graficos"), detectar la PC, aplicar
Scripts/Systems/Graficos/AplicadorGraficos.cs por escena: antialiasing, SSAO, volumen de efectos, contador de FPS
Scripts/UI/PanelGraficos.cs                   la ventana del menú (OnGUI)
Scripts/Editor/Dev_Graficos.cs                menú Tools/TurnoNocturno/Gráficos/ (1 crear niveles, 2 informe, 3 olvidar)
Settings/PC_RPAsset_{MuyBajo,Bajo,Medio,Alto}.asset + PC_Renderer_Ligero.asset (sin SSAO)
Estáticos nuevos: NieblaVolumetrica.Activa/ResolucionMax/PasosMax, EspejoPlano.ResolucionGlobal,
                  GestorSombras.LimiteGlobal/TipoGlobal/DistanciaApagadoGlobal, FlashlightController.SombraGlobal
```
**Si se cambia PC_RPAsset** (Ultra), hay que volver a correr `Gráficos → 1` para que los otros
niveles partan de lo nuevo. Guía: `Documentacion juego/02-tecnico/23-opciones-graficos.md`.
El experimento PSX (ronda 11) sigue aparte en `git stash` ("experimento-psx-baja-calidad"), no
está aplicado.

**Planta alta con salas (2026-11-21).** Detrás de las 4 bahías de `Pasillo_P2` están ahora
`Aula_201`, `Aula_202`, `Lab_Computo_P2` y `Bano_Mujeres_P2`: las de abajo, una encima de la suya,
3.50 m más arriba. Se construyen con `Aulas UTEZ → 5` (solo las de arriba) y después
`Aulas UTEZ → 3`. Las copias no pasan por Blender: salen de `layout_aulas.json` con la altura
sumada (`SalasPlantaAlta`, `baseZ`). El cargador ahora cuenta la distancia a cada puerta solo
desde su piso (`alturaMin` / `alturaMax`). La planta alta ya no se descarga a mitad del pasillo,
porque su caja cubre todo el piso. Detalle: `20-fase7-interior-docencia4.md` → "Planta alta con
salas".

**El juego de la planta alta (2026-11-21).** El usuario decidió que la llave está arriba, en el
laboratorio de la planta alta, y que el monstruo te sigue por la escalera. El menú es
`Planta alta → 1`. Lo de arriba vive en Level_01, bajo `PlantaAlta_Gameplay`, **fuera de
`Pasillo_Gameplay`**: casilleros (zona `PlantaAlta`), batería, dos lanzables y 4 puntos de
patrulla. El NavMesh se hornea siempre con el vestíbulo y la planta alta abiertos
(`HornearNavMesh` → `Dev_PlantaAltaJuego.ConPlantaAltaAbierta`). `EnemyBrain` ya no atrapa ni busca
casilleros a través del piso (`MismoPiso`). El fondo del pasillo de arriba es una ventana
(`Aulas UTEZ → 6`). Detalle: `20-fase7-interior-docencia4.md` → "Planta alta: el juego".

## Convenciones del proyecto que se siguieron

- Arte en `Assets/_Project/Art/{Models,Textures,Materials,Prefabs}`
- Herramientas de editor: `Dev_*.cs` en `Assets/_Project/Scripts/Editor`, con `[MenuItem]`
  bajo `Tools/TurnoNocturno/`
- Materiales `Mat_*`
- Los `.blend` NO viven dentro de `Assets/` (ensucian el proyecto)
