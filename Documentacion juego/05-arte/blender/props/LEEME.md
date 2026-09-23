# Objetos del juego (props)

Construyen `TN_UTEZ_Props.blend`: los dos casilleros del escondite, la linterna, la batería,
la llave de aula y los cinco lanzables. Cada pieza sale **sola, en el origen, con un solo
material horneado**, como el kit de aulas.

Se corren con Blender **en segundo plano**, no por BlenderMCP. Así el archivo de las salas
(abierto con el addon) no se toca:

```
"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b TN_UTEZ_Props.blend --python props/01_casilleros.py
```

(desde `05-arte/blender/`). `02`–`05` igual. `abrir()` crea el `.blend` si no existe.

## Orden

| # | Script | Qué hace |
| --- | --- | --- |
| 01 | `01_casilleros.py` | `BK_LockerNormal` (el que el monstruo **sí** revisa: lámina gris azulada, rejillas, jaladera, placa "27") y `BK_LockerSellado` (el que **no** puede abrir: verde olivo oxidado, remaches, "LOCKER 114" en esténcil, pasador con candado y un trapo en la rejilla). Los dos: 0.72 × 2.20, puerta al frente y rejilla de visión con lamas reales a 1.24–1.50 m |
| 02 | `02_linterna.py` | `BK_Linterna` (bisel de acero con tornillos, moleteado de latón, interruptor rojo, pilas AA y cinta) y `BK_LinternaLente` (la mica, aparte porque lleva emisión) |
| 03 | `03_bateria.py` | `BK_Bateria`: lata oxidada "TERROR-D 9V" con etiqueta rota |
| 04 | `04_llave.py` | `BK_LlaveAula`: llave de latón con verdín, argolla y ficha "A3 / D-4" |
| 05 | `05_lanzables.py` | `BK_Libro`, `BK_Matraz` + `BK_MatrazLiquido`, `BK_MatrazRoto`, `BK_Grapadora`, `BK_Teclado`, `BK_Taza`, `BK_TazaRota` |
| 06 | `06_lanzables_extra.py` | `BK_Lata` (aplastada), `BK_Ladrillo`, `BK_LlaveInglesa`, `BK_Engrane`, `BK_Piedra` |
| 07 | `07_fusible_grabadora.py` | `BK_Fusible` (cerámico con cinta) y el punto de guardado: `BK_Grabadora` + `BK_GrabadoraLuz` (vúmetros, con emisión) + `BK_Carrete` (gira aparte) + `BK_Mesita` + `BK_Papeles` |
| 10 | `10_personaje.py` | *Primer intento, reemplazado por 13–16.* El personaje por piezas: `BK_Cuerpo`, `BK_BrazoDer/Izq`, `BK_PiernaDer/Izq`, `BK_Mochila` y `BK_ManoDer/Izq`. El origen de cada pieza es su **articulación** |
| 11 | `11_monstruo.py` | El monstruo de la hoja `referencias/mounstro.jpg`, en `TN_UTEZ_Personajes.blend`: esqueleto con Skin, costillas, cráneo esculpido, orejas, tentáculos, alas; todo fundido por vóxeles, fibras de músculo, `BK_MonstruoAlto` (~825k tris, para hornear), `BK_Monstruo` (60k, de juego) y `Arm_Monstruo` (73 huesos) con pesos y UV |
| 12 | `12_monstruo_exportar.py` | Hornea el monstruo (alta → baja, 2048) y exporta `SM_Monstruo.fbx` con su armadura. `-- sin-hornear` solo exporta |
| 13 | `13_personaje.py` | El personaje del jugador desde `referencias/personaje_hoja_original.jpg`: medidas sacadas de las siluetas de la hoja (frente y lado), la **hoja misma proyectada como textura**, manos de `manos.py` (la derecha empuña la linterna, como en la hoja y en primera persona). `BK_PersonajeAlto` (~1M tris), `BK_Personaje` (31k) y `Arm_Personaje` (20 huesos) con pesos y UV |
| 14 | `14_personaje_exportar.py` | Hornea el personaje por grupos (cuerpo y manos / cabeza, para que no se pinten entre sí) y exporta `SM_Personaje.fbx` con su armadura |
| 15 | `15_manos_fp.py` | La mano de primera persona (ronda 6: **solo la derecha**, `BK_ManoFP_Der` + `…Alto` y `Arm_ManoFP_Der`, **17 huesos**: antebrazo, mano, tres falanges por dedo y pulgar), empuñando la linterna como en la referencia del usuario: mano anatómica de `manos.py` (arrugas marcadas en los nudillos, venas y tendones en relieve, uñas con tierra), muñeca que sale de la palma y se dobla hacia el antebrazo (`muneca`), manga granate con puño de resorte y hebras sueltas; piel sucia con dorso/palma distintos y curvatura (`dorso`, `curv_f`, `curv_g`). Deja en `TN_UTEZ_PropsBake/manos_fp_agarre.json` el agarre de la linterna, el de un objeto (una lata) y cuánto abre cada articulación para pasar de uno a otro (`abrir_objeto`) |
| 16 | `16_manos_fp_exportar.py` | Hornea la mano (2048) y exporta `SM_ManoFP_Der.fbx` **con su armadura** (la mueve `ManosPrimeraPersona`) |
| 17 | `17_monstruo_pintar.py` | Repinta el monstruo "con sangre" (ronda 5): hebras con cresta sobre la carne una sola vez (`fibras(crestas=True)`), curvatura, y los materiales de `proplib.materiales_monstruo()` (carne en carne viva, costras, chorros desde boca, pecho, manos y pies; hueso manchado en el cráneo). Después, `12` para hornear y exportar |
| – | `escudo_texto.ps1` | Dibuja con Windows el texto del escudo en arco (Rockwell Extra Bold): `escudo_utez_texto.png` |
| – | `escudo_utez.py` | Borra el texto viejo del escudo de la hoja (rellena por difusión, respeta cordones y escudo) y estampa "UTEZ" / "EMILIANO ZAPATA" / "UNIVERSIDAD" con el desgaste de la tela: `ref_personaje_hoja_utez.png`. `13` la usa sola si existe |
| 08 | `08_hornear.py` | Hornea todo a `~/Downloads/TN_UTEZ_PropsBake` (Cycles CPU, 16 muestras, ~3 min). Solo algunas: `-- BK_Taza,BK_Libro` |
| 09 | `09_exportar.py` | Un FBX por pieza (`SM_*.fbx`) a `~/Downloads/TN_UTEZ_PropsFBX` |
| – | `previa.py` | Render de revisión: `-- <carpeta> <pieza,pieza> <azimut> <elevación> <tamaño>` |
| – | `previa_guardado.py` | Render del punto de guardado armado (mesita + grabadora + carretes + papeles) |
| – | `previa_personaje.py` | Render del personaje armado de pie: `-- <carpeta> [azimut] [elevación] [zoom] [altura a la que apunta]` |
| – | `previa_manos.py` | Vista de primera persona: las manos como las ve el jugador, con la linterna en la izquierda: `-- <carpeta> [objeto]` |
| – | `previa_monstruo.py` | El monstruo junto a su hoja, de frente y de perfil a la misma escala, con la silueta encimada en rojo: `-- <carpeta> [pieza] [muestras] [horneado]` |
| – | `previa_pose.py` | Pone huesos del monstruo en pose y renderiza (para revisar los pesos) |
| – | `previa_hoja_personaje.py` | Igual para el personaje (frente y lado contra la hoja, más 3/4, espalda y cara): `-- <carpeta> [pieza] [arcilla\|material\|horneado] [muestras]` |
| – | `previa_manos_fp.py` | Las manos de primera persona de cerca (dorso, lado, frente, palma): `-- <carpeta> [material\|arcilla\|horneado]` (luz ancha y AgX: ver trampa 14) |
| – | `previa_monstruo_cerca.py` | Acercamientos dramáticos del monstruo (torso, cabeza, cuerpo) para revisar la pintura: `-- <carpeta> [horneado]` |
| – | `previa_fp.py` | La vista del jugador como en el juego (FOV 80, linterna del juego, las manos donde las pone Unity): `-- <carpeta> [material\|horneado]` |

`proplib.py` es la biblioteca: primitivas (`lathe`, `toro`, `tubo`, `texto`, `envolver_z`…),
recetas de material (`m_pintura`, `m_metal`, `m_laton`, `m_vidrio`, `m_piel`, `m_cuero`,
`m_carne`, `m_garra`…), `publicar`, `hornear` y `exportar`.

Para lo orgánico hay tres más:

- **`criatura.py`** — modelado "como en ZBrush, pero por código": esqueleto con Skin
  (`Esqueleto`), primitivas (`esfera`, `musculo`, `loft_z`, `loft_asim` con frente y espalda
  distintos, `tubo_elip`, `cinta` para tirantes, `membrana`, `cono`), `fundir` (remesh por
  vóxeles + suavizado), `golpes` (esculpir), `fibras` (músculo o pliegues de tela según el
  estiramiento del ruido), `ajustar_a_silueta` (infla la malla hasta el contorno de una hoja),
  `suavizar_tabla` (Catmull-Rom sobre secciones medidas), `pesos` por procedencia y
  `uv_por_huesos` (cilíndricas por hueso, con costura atrás, tapas planas y capas separadas).
- **`manos.py`** — manos humanas: palma por secciones, falanges medidas con nudillos, yemas y
  uñas, tendones, venas y arrugas; los agarres se **resuelven** (`envolver`: cada falange se
  dobla hasta tocar el cilindro que sujeta). Poses `POSE_RELAJADA`, `POSE_LATA`, `POSE_LINTERNA`.
  Ronda 5: cada falange es un loft de sección de verdad (`falange` / `perfil_falange`: más ancha
  en los cóndilos, delgada a media caña, cojín por la palma entre pliegue y pliegue, cama plana
  de la uña) en vez de un tubo parejo ("salchichas"); la uña asoma medio milímetro; el dorso
  va arqueado (`PALMA` con n distinto de dorso y palma); `carpo=False` para las manos que traen
  su propia muñeca.
- **`silueta.py`** — separa la figura del fondo de una hoja de referencia y tapa los huecos
  (`mascara`, `rellenar_huecos`, `tramos`): de ahí salen las medidas y el ajuste del pelo.

**Siempre 08 y luego 09.** El horneado vuelve a desplegar las UV de cada pieza: un FBX
exportado antes del horneado no casa con las texturas nuevas.

## A Unity

1. Copiar `TN_UTEZ_PropsFBX/*.fbx` a `Assets/_Project/Art/Models/Props/` y
   `TN_UTEZ_PropsBake/*.png` a `Assets/_Project/Art/Textures/Props/`.
2. `Tools → TurnoNocturno → Props UTEZ → Todo (1 a 7)`. Con escenas sin guardar no corre.
   El paso 8 (miniaturas del catálogo) se corre aparte, cuando haga falta.

| Menú | Qué hace |
| --- | --- |
| 1 | Materiales `Mat_Prop_*` (vidrio y líquido transparentes, mica con emisión) y prefabs visuales en `Art/Prefabs/Props` |
| 2 | `Locker_HideSpot` con `Visual_Normal` y `Visual_Sellado` (las cajas grises quedan solo como colisión). Limpia los lockers de los 3 niveles y en Level_01 los recoloca (`Pasillo UTEZ/5`) y hornea el NavMesh |
| 3 | `Prefabs/Props/Proj_*` (Rigidbody + caja + `DistractorProjectile`) y `Roto_*`. El Player los lanza al azar |
| 4 | La linterna en la mano del Player; la luz sale de la mica |
| 5 | Los pickups de Level_01/02/03 con modelo (batería, llave, fusible y un lanzable de cada tipo). Pivote en el piso y trigger |
| 6 | Fichas de inventario (`Item_*.asset`) con icono renderizado, modelo en la mano y proyectil; texturas de la interfaz; barra rápida e inventario en el Player; catálogo de objetos en los 3 niveles |
| 7 | El punto de guardado: prefab `PuntoGuardado` y los `CheckpointTerminal` de los 3 niveles (carretes que giran, luz cálida) |
| 8 | Miniaturas de todos los objetos para `05-arte/CATALOGO-OBJETOS.md` |
| 9 | Importa los 24 WAV de `05-arte/audio/sintetizar.py` y le pone su golpe a cada lanzable; rehace el punto de guardado con sus fuentes de audio. Al final corre `Sonido → 1 - Banco y lanzables` si ya están los sonidos de Kenney y Mixkit (ronda 7): esos golpes reemplazan a los sintetizados. Ver `05-arte/audio/LEEME.md` |

El personaje va por su cuenta, en `Tools → TurnoNocturno → Personaje`:

| Menú | Qué hace |
| --- | --- |
| 1 | Materiales `Mat_Pj_*` y los prefabs `Jugador_Cuerpo` y `Jugador_Manos` en `Art/Prefabs/Personaje` |
| 2 | Los mete al Player: el cuerpo en la capa **Jugador** (que la cámara no ve), la mano en **ManosFP** (que el espejo no ve), con la linterna en la derecha (el cuerpo lleva una copia en su puño derecho, para el espejo). Crea `AnclaMano` (de ahí cuelga lo del acceso rápido: `QuickBar.handAnchor`) y `AnclaLinterna` (la linterna y su luz), que copian el movimiento de su mano, y le pone `ReboteLinterna` a la luz |
| 3 | El espejo del vidrio del vestíbulo en la escena abierta |

Y los reflejos del edificio, en `Tools → TurnoNocturno → Reflejos`:

| Menú | Qué hace |
| --- | --- |
| 0 | Propaga los flags estáticos a los hijos con malla (ver trampa 8) |
| 1 | Pone las sondas de la escena abierta (una cada 7 m del pasillo, una por sala) |
| 2 | Las hornea a `Art/Textures/Reflejos/<escena>` y pone el reflejo de ambiente |
| Todo | Lo mismo en las 9 escenas de interior |

## Cómo se usan en el juego

- **Casillero sellado:** `SealedLockerDirector` elige 1 de cada 5 al empezar y
  `HideSpot.SetSealedFromEnemy` cambia `Visual_Normal` por `Visual_Sellado`. Si el prefab no
  tuviera el modelo sellado, se vuelve al tinte rojo y la esfera de antes.
- **Linterna:** `FlashlightController` prende y apaga la emisión de la mica con la luz.
  Mientras el jugador está escondido guarda el modelo y mete la luz al casillero, al 10 % y
  apuntando un poco al piso (con la puerta a 25 cm, a intensidad completa la quemaba).
- **Lanzables:** el libro, la grapadora, el teclado, la lata, el ladrillo, la llave inglesa,
  el engrane y la piedra se quedan en el piso. El matraz y la taza se cambian por sus pedazos
  (`Roto_*`), que también se quedan. El vidrio, el ladrillo y el metal suenan a 16 m; la
  cerámica y la lata a 15; el libro y la piedra a 13.
- **Fusible:** es el ítem del panel eléctrico; su modelo también se ve en la mano.
- **Punto de guardado:** `CheckpointTerminal` gira los carretes 2.5 s al grabar y hace latir
  la luz cálida y los vúmetros (emisión por `MaterialPropertyBlock`).
- **Inventario:** cada ítem trae icono (render del propio modelo), descripción y pose en la
  mano. La barra rápida tiene 4 lugares: mano, y tres objetos.
- **Golpes:** `DistractorProjectile` toca un clip de su familia con el tono movido al azar y el
  volumen según la velocidad del choque (`Sonido.Reproducir`).
- **Personaje:** `CuerpoJugador` mueve los huesos: paso según la velocidad (rodilla que se
  dobla), el brazo izquierdo en alto si trae la linterna, agachado baja la cadera y dobla las
  rodillas lo mismo (los pies no se hunden), la cabeza sigue la mirada. Quieto respira con los
  hombros, pasa el peso de un pie al otro y la cabeza mira un poco alrededor.
- **Manos de primera persona:** `ManosPrimeraPersona` (ver abajo).
- **Monstruo:** `CriaturaProcedural` además del paso: espasmos (cabeza, cuello, alas, manos o
  todo el cuerpo), temblor de cabeza, dedos que se crispan, ojos que brillan y parpadean, y
  gotas de sangre (boca, pecho, manos) que dejan manchas en el piso.

**Monstruo y personaje** (`TN_UTEZ_Personajes.blend`, scripts 11–17):

1. `SM_Monstruo.fbx`, `SM_Personaje.fbx` y `SM_ManoFP_Der.fbx` a
   `Assets/_Project/Art/Models/Personajes/`; sus `BK_Monstruo_*`, `BK_Personaje_*` y
   `BK_ManoFP_Der_*` a `Art/Textures/Personajes/`. (`SM_ManoFP_Izq` ya no se usa desde la
   ronda 6; los `SM_ManoDer/Izq` de los props son las manos fijas del primer intento: solo se
   usan si falta la `ManoFP`.)
2. `Tools → TurnoNocturno → Monstruo → Todo (1 y 2)`: material, prefab con `CriaturaProcedural`
   (paso con IK, cabeza que mira al jugador, espasmos, ojos, goteo de sangre) y el modelo como
   lo que se ve de cada `EnemyBrain`.
3. `Tools → TurnoNocturno → Personaje → 1` y `2`: `Jugador_Cuerpo` (el modelo con huesos que
   mueve `CuerpoJugador`) y `Jugador_Manos` (con huesos, piel `TurnoNocturno/PielFP` y
   `ManosPrimeraPersona`), que se colocan donde su agarre cae justo en la linterna y en el
   objeto del acceso rápido.

- **La mano de primera persona** (ronda 6, la referencia del usuario): una sola, la
  **derecha**. Empuña la linterna a la derecha de la vista, a la altura de los ojos, con el
  pulgar hacia la cola y la luz saliendo por el lado del meñique (así se ve la palma con los
  dedos cerrados sobre el tubo, como en la referencia); o lleva lo del acceso rápido. **Si no
  lleva nada no se ve**; al recoger algo del suelo entra rápido a la parte baja de la vista,
  abre, cierra y se va (el objeto espera 0.2 s en el piso a que llegue: `ItemPickup.Recogido`).
- **Cómo se mueve** (`ManosPrimeraPersona`, cada cuadro desde la pose de reposo): sube desde
  abajo al sacar algo y baja al guardarlo; pasa con suavidad entre la colocación de la
  linterna y la de un objeto (abriendo los dedos lo que dice `abrir_objeto`); se queda atrás al
  girar la vista y regresa con resorte (el brazo gira desde el codo); se mece al paso y con la
  respiración; la muñeca tiembla poco siempre y mucho con el monstruo cerca o persiguiendo;
  aprieta la linterna de vez en cuando; al lanzar da el latigazo, abre y lo lanzado desaparece
  de la mano; al usar algo se estira. La linterna y el objeto cuelgan de sus anclas, así siguen
  al puño (y el haz tiembla con el miedo).
- **Barra rápida e inventario** (`InventarioUI`, ronda 6): como la referencia, sencillos. La
  barra, abajo a la derecha: cuatro cuadros oscuros con borde fino, el elegido en blanco, iconos
  de línea blanca para la mano y la linterna, y el número solo si hay varios. El inventario: un
  panel oscuro con la misma cuadrícula (6 × 3), el nombre y la descripción de lo que se señala y
  una línea de ayuda.
- **Piel** (`TurnoNocturno/PielFP`, mismas propiedades que URP/Lit): la luz pasa un poco el
  borde de la sombra teñida de rojo, a trasluz los dedos brillan rojizos y hay un borde suave de
  vello. **Rebote de la linterna** (`ReboteLinterna`): donde pega el haz se vuelve una luz
  puntual sin sombra que solo ven las manos (más fuerte cuanto más cerca la pared): a oscuras,
  sin él las manos eran una mancha negra.

- **Agarres:** con un objeto, la mano agarra con el eje VERTICAL (la lata y el ladrillo van
  parados en el puño); con la linterna, el tubo va AL FRENTE (ver trampa 18). El punto y el eje
  de cada agarre y `abrir_objeto` salen de `15_manos_fp.py` y están copiados en
  `Dev_SetupPersonajeUTEZ` (`AgarreLinternaDer`, `AgarreObjetoDer`, `AbrirObjeto`): si se cambia
  la pose, se copian otra vez.
- **Espejo:** `EspejoPlano` enciende una cámara reflejada solo si el jugador está a menos de 7 m
  y mirando al vidrio. El shader `TurnoNocturno/EspejoPlano` lee esa textura en coordenadas de
  pantalla, con tinte, mugre y Fresnel.

## Trampas

1. **Los FBX vienen a escala 1/100** (el nodo lleva ×100). "Generate Lightmap UVs" de Unity
   dejaba la llave **sin un solo triángulo**, por eso el importer no lo activa en esta carpeta.
2. **Metal horneado en negro** (corregido en `bakelib`, trampa 4): el pase de color de Cycles
   da negro donde hay metal, y el mapa metálico salía vacío cuando el metal viene de nodos.
3. **Sin reflejos de entorno, un metal puro se ve negro en Unity** (Level_01 los apaga a
   propósito). Por eso `proplib.METAL_MAX = 0.5` recorta el mapa metálico de los objetos.
4. **Lo plano se quedaba parado de canto** con una caja de collider. El libro y el teclado
   llevan una caja con los costados en punta (`Prefabs/Props/Col_*.asset`, la genera el menú 3).
5. **`commit()` borra las UV** de la pieza: después de cambiar un script, hornear antes de exportar.
6. **Calcas (textos, etiquetas):** su orientación se arregla por componente abierto
   (`orientar_calcas`) con una dirección explícita. Nunca por el centroide de la pieza.
7. **Un material se crea una sola vez** por corrida: `nuevo_mat` con un nombre repetido se lo
   quita a las piezas que ya lo usan.
8. **`SetStaticEditorFlags` no baja a los hijos** (en el Inspector Unity pregunta; por código
   no). Como la malla vive en un hijo del prefab, el horneado de reflejos veía la escena vacía
   y los cubemaps salían negros. Las herramientas usan `Dev_Estaticos.Marcar` (recursivo).
9. **Las manos de primera persona no deben proyectar sombra**: tapaban el haz de su propia
   linterna. La sombra de verdad la da el cuerpo, que la cámara no ve pero sí proyecta.
10. **`pack_islands` corrige por la proporción de la imagen del material activo.** Con la hoja
    del personaje (2816 × 1536) en el material, las islas salían estiradas casi 4 a 1 y la cara
    quedaba borrosa. `uv_por_huesos` empaca con los huecos de material vacíos.
11. **El remesh por vóxeles copia las facetas grandes.** Un tubo de 20 lados de 3 cm de radio
    sale como prisma aunque el vóxel sea de 1 mm. Las primitivas orgánicas van con 24–56 lados.
12. **Capas que se tapan comparten textura** en un desplegado cilíndrico (el cuello dentro de
    la capucha, la frente bajo el fleco): una salía pintada con la otra. `uv_por_huesos(capas=…)`
    manda la de adentro a su propia isla; y el horneado va por grupos (`bakelib.bake_por_grupos`)
    para que la papada no reciba rayos de la capucha.
13. **Los personajes se importan con reglas propias** (`Art/Models/Personajes`: Generic, sin
    optimizar, tangentes Mikk). Si el FBX llega en la misma pasada en que cambió el importador,
    se importa con las de fábrica: `Dev_SetupMonstruo` y `Dev_SetupPersonajeUTEZ` reimportan la
    carpeta antes de armar nada (si no, el normal map entra como sRGB y oscurece islas).
14. **La luz de la previa engaña.** Con un foco pegado, de cono angosto, y la vista "Standard",
    la piel se quemaba a blanco y el borde del cono parecía un corte en la muñeca. Las previas
    de manos usan un foco ancho y suave con AgX; para la forma, el render de normales (un color
    parejo = una losa plana: así se encontró el dorso plano de la mano).
15. **Un `Color` de shader se escribe en sRGB**: Unity lo pasa a lineal. El tinte de la piel
    escrito como lineal (0.95, 0.30, 0.18) llegaba como (0.89, 0.07, 0.03) y las manos parecían
    encendidas; va como (0.95, 0.65, 0.54).
16. **Partículas transparentes de URP con "conservar brillo"** guardan el reflejo aunque el
    píxel sea transparente: cada mancha de sangre era un cuadro claro sobre el piso. Va
    `_BlendModePreserveSpecular = 0` y luego `BaseShaderGUI.SetupMaterialBlendMode`; después de
    correr el menú, revisar el `.mat` (una corrida con el código viejo lo dejó en 1).
17. **No hay `python` en la consola de Windows** (el alias de la tienda se queda esperando): lo
    que necesite Python va por Blender.
18. **Hacia dónde apunta la linterna en el puño.** El eje del agarre del modelo apunta al lado
    del índice. Con ese lado hacia la luz, desde la cámara se veía el dorso: un bloque café sin
    dedos. La referencia enseña la palma: pulgar hacia la cola, luz por el lado del meñique
    (`Dev_SetupPersonajeUTEZ` coloca la mano con el eje hacia ATRÁS).
19. **La manga mide 34 cm.** Si el antebrazo se gira hacia la esquina de la pantalla, su final
    queda dentro del cuadro; baja derecho y sale por abajo.
20. **Un relieve fino no va como tubo**: venas y tendones de tubo salían como varillas pegadas
    (el vóxel y el suavizado los dejan con el mismo grosor). Son golpes alargados en fila sobre
    la piel ya fundida (`manos.crestas`).

Capturas de revisión: `../../exports-unity/TN_UTEZ_Props_*.png`, `personaje-manos.png`, `personaje-linterna.png`, `espejo-vidrio.png`, `reflejos-antes.png`, `reflejos-despues.png` y las de las rondas 5 y 6 (`ronda5-*.png`, `ronda6-*.png`).
