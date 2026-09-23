# Catálogo de objetos — Turno Nocturno: UTEZ

Para pedir cosas sin describirlas: **usa el nombre de la columna "Nombre"**. Por ejemplo
*"pon un Ladrillo junto a la puerta del Aula 102"* o *"quita la SillaOficina del rincón del lab"*.

Las medidas van en metros y en ejes de Unity: **ancho × alto × fondo**. Las miniaturas se
generan con `Tools → TurnoNocturno → Props UTEZ` (paso de catálogo) y viven en `catalogo/`.

Dónde está cada cosa:

| Qué | Dónde |
| --- | --- |
| Modelado (Blender) | `05-arte/blender/props/` (objetos) y `05-arte/blender/salas/` (salas y kit) |
| Mallas y texturas | `Assets/_Project/Art/{Models,Textures}/{Props,AulasUTEZ,PasilloUTEZ}` |
| Prefabs visuales | `Assets/_Project/Art/Prefabs/{Props,AulasUTEZ,PasilloUTEZ}` |
| Objetos de juego | `Assets/_Project/Prefabs/Props` (lanzables) y `Prefabs/Interactables` (casillero) |
| Fichas de inventario | `Assets/_Project/ScriptableObjects/Items/Item_*.asset` |
| Herramientas | `Scripts/Editor/Dev_SetupPropsUTEZ.cs`, `Dev_SetupAulasUTEZ.cs`, `Dev_SetupPasilloUTEZ.cs`, `Dev_SetupPersonajeUTEZ.cs` |

---

## 1. Lo que el jugador carga

Estos tienen **ficha de inventario** (icono, nombre y descripción). El `id` es lo que guarda
la partida; las puertas y el panel eléctrico también buscan por `id`.

| | Nombre | id del ítem | Qué es y cómo se usa | Medidas |
| --- | --- | --- | --- | --- |
| <img src="catalogo/Props_Linterna.png" width="90"> | **Linterna** | `linterna` | Latón y acero, mica estrellada. F la saca y la prende; gasta batería. Se ve en la mano. | 0.07 × 0.12 × 0.30 |
| <img src="catalogo/Props_Bateria.png" width="90"> | **Batería** | `battery_small` | Lata "TERROR-D 9V" oxidada. Recarga la linterna al recogerla; si ya está llena, se guarda. | 0.10 × 0.04 × 0.05 |
| <img src="catalogo/Props_LlaveAula.png" width="90"> | **Llave de aula** | `key_aula` | Llave de latón con verdín y ficha "A3". Abre las aulas. Está en el laboratorio. | 0.13 × 0.01 × 0.05 |
| <img src="catalogo/Props_Fusible.png" width="90"> | **Fusible industrial** | `fuse_industrial` | Cerámico de 600 V / 100 A con cinta negra deshilachada. Va al panel eléctrico. | 0.17 × 0.05 × 0.07 |

## 2. Lanzables (clic derecho)

Todos son ítems apilables (hasta 5) con su propio proyectil. El ruido que hacen al caer es
lo que mueve a la IA: el vidrio y el metal se oyen más lejos que la piedra.

| | Nombre | id del ítem | Ruido | Peso | Medidas |
| --- | --- | --- | --- | --- | --- |
| <img src="catalogo/Props_Libro.png" width="90"> | **Libro** | `lanzable_libro` | 13 m | 1.30 kg | 0.19 × 0.06 × 0.25 |
| <img src="catalogo/Props_Matraz.png" width="90"> | **Matraz** | `lanzable_matraz` | 16 m | 0.30 kg | 0.09 × 0.14 × 0.09 |
| <img src="catalogo/Props_Grapadora.png" width="90"> | **Grapadora** | `lanzable_grapadora` | 14 m | 0.70 kg | 0.18 × 0.05 × 0.04 |
| <img src="catalogo/Props_Teclado.png" width="90"> | **Teclado** | `lanzable_teclado` | 14 m | 0.90 kg | 0.41 × 0.04 × 0.20 |
| <img src="catalogo/Props_Taza.png" width="90"> | **Taza** | `lanzable_taza` | 15 m | 0.35 kg | 0.12 × 0.10 × 0.08 |
| <img src="catalogo/Props_Lata.png" width="90"> | **Lata aplastada** | `lanzable_lata` | 15 m | 0.05 kg | 0.07 × 0.08 × 0.07 |
| <img src="catalogo/Props_Ladrillo.png" width="90"> | **Ladrillo** | `lanzable_ladrillo` | 16 m | 2.20 kg | 0.22 × 0.07 × 0.11 |
| <img src="catalogo/Props_LlaveInglesa.png" width="90"> | **Llave inglesa** | `lanzable_llaveinglesa` | 16 m | 0.45 kg | 0.22 × 0.01 × 0.06 |
| <img src="catalogo/Props_Engrane.png" width="90"> | **Engrane** | `lanzable_engrane` | 15 m | 0.60 kg | 0.10 × 0.02 × 0.10 |
| <img src="catalogo/Props_Piedra.png" width="90"> | **Piedra** | `lanzable_piedra` | 13 m | 0.50 kg | 0.10 × 0.07 × 0.09 |

**Pedazos** (aparecen solos al romperse; no se recogen):

| | Nombre | Qué es |
| --- | --- | --- |
| <img src="catalogo/Props_MatrazRoto.png" width="90"> | **MatrazRoto** | El fondo astillado y 6 esquirlas del matraz. |
| <img src="catalogo/Props_TazaRota.png" width="90"> | **TazaRota** | El fondo, tres pedazos de pared y el asa. |

**Montón** (el pickup que da tres cosas de golpe):

| | Nombre | Qué es |
| --- | --- | --- |
| <img src="catalogo/Props_Lanzables.png" width="90"> | **Lanzables** | Libro con la grapadora encima y una taza al lado. Es el pickup de distractores. |

## 3. Escondites

| | Nombre | Qué es | Medidas |
| --- | --- | --- | --- |
| <img src="catalogo/Props_LockerNormal.png" width="90"> | **LockerNormal** | Casillero gris azulado con rejillas, jaladera y placa "27". **El monstruo lo revisa.** | 0.74 × 2.20 × 0.66 |
| <img src="catalogo/Props_LockerSellado.png" width="90"> | **LockerSellado** | Verde olivo oxidado, "LOCKER 114", candado y un trapo en la rejilla. **El monstruo no lo abre** (1 de cada 5, al azar). | 0.76 × 2.20 × 0.68 |

## 4. Punto de guardado

| | Nombre | Qué es | Medidas |
| --- | --- | --- | --- |
| <img src="catalogo/Props_PuntoGuardado.png" width="90"> | **PuntoGuardado** | La composición completa: mesita + grabadora con sus carretes + papeles + luz cálida. Es lo que se pone en el nivel. | 0.86 × 1.18 × 0.57 |
| <img src="catalogo/Props_Grabadora.png" width="90"> | **Grabadora** | Grabadora de carrete "SONORAMA 707" con cinta de ducto y vúmetros encendidos. Al grabar giran los carretes. | 0.36 × 0.44 × 0.18 |
| <img src="catalogo/Props_Carrete.png" width="90"> | **Carrete** | Carrete de 7" con su cinta. Va en pieza aparte porque gira. | 0.13 × 0.13 × 0.02 |
| <img src="catalogo/Props_Mesita.png" width="90"> | **Mesita** | Mesa de madera vieja con cajón. Sirve para cualquier rincón, no solo para el guardado. | 0.72 × 0.74 × 0.46 |
| <img src="catalogo/Props_Papeles.png" width="90"> | **Papeles** | Tres hojas (una es el reporte de mantenimiento) y una libreta "BITÁCORA". | 0.43 × 0.01 × 0.47 |

## 5. Mobiliario de aulas y laboratorio

Decoración: no se recoge. Los coloca `Dev_SetupAulasUTEZ` desde `layout_aulas.json`.

| | Nombre | Qué es | Medidas |
| --- | --- | --- | --- |
| <img src="catalogo/AulasUTEZ_Mesa.png" width="90"> | **Mesa** | Mesa de alumno (2 puestos). Escalada hace de escritorio del profesor. | 1.60 × 0.75 × 0.70 |
| <img src="catalogo/AulasUTEZ_Equipo.png" width="90"> | **Equipo** | Monitor, teclado y gabinete de un puesto de cómputo. | 0.75 × 0.38 × 0.43 |
| <img src="catalogo/AulasUTEZ_SillaOficina.png" width="90"> | **SillaOficina** | Silla de rodajas del laboratorio. | 0.59 × 0.95 × 0.58 |
| <img src="catalogo/AulasUTEZ_SillaPaleta.png" width="90"> | **SillaPaleta** | Silla de paleta de las aulas. | 0.42 × 0.88 × 0.40 |
| <img src="catalogo/AulasUTEZ_Pizarron.png" width="90"> | **Pizarron** | Pizarrón blanco con marco. | 3.66 × 1.29 × 0.11 |
| <img src="catalogo/AulasUTEZ_TV.png" width="90"> | **TV** | Pantalla del laboratorio, en el muro. | 1.58 × 0.95 × 0.09 |
| <img src="catalogo/AulasUTEZ_Proyector.png" width="90"> | **Proyector** | Proyector colgado del plafón. | 0.34 × 0.28 × 0.33 |
| <img src="catalogo/AulasUTEZ_Clima.png" width="90"> | **Clima** | Rejilla de aire acondicionado del plafón. | 0.64 × 0.07 × 0.64 |
| <img src="catalogo/AulasUTEZ_Bote.png" width="90"> | **Bote** | Bote de basura. | 0.41 × 0.63 × 0.42 |
| <img src="catalogo/AulasUTEZ_Locker.png" width="90"> | **Locker** (mueble) | Armario de dos puertas. **No es escondite**: es mueble (lab y vestíbulo). | 0.55 × 1.80 × 0.92 |
| <img src="catalogo/AulasUTEZ_Mostrador.png" width="90"> | **Mostrador** | Mostrador del vestíbulo. | 1.92 × 1.09 × 0.70 |
| <img src="catalogo/AulasUTEZ_Grada.png" width="90"> | **Grada** | Peralte de grada de aula. | 1.32 × 0.22 × 2.60 |
| <img src="catalogo/AulasUTEZ_GradasLab.png" width="90"> | **GradasLab** | Los tres peraltes del laboratorio, con nariz en diagonal. | 2.60 × 0.40 × 14.00 |
| <img src="catalogo/AulasUTEZ_Claraboya.png" width="90"> | **Claraboya** | Tragaluz del plafón (entra luna). | 1.10 × 0.53 × 1.10 |
| <img src="catalogo/AulasUTEZ_EscaleraU.png" width="90"> | **EscaleraU** | Escalera en U completa, con barandales. | 5.16 × 4.47 × 5.29 |
| <img src="catalogo/AulasUTEZ_Barandal.png" width="90"> | **Barandal** | Tramo de barandal de planta alta. | 1.30 × 0.96 × 0.12 |
| <img src="catalogo/AulasUTEZ_BarandalHueco.png" width="90"> | **BarandalHueco** | Barandal en L del hueco de escalera. | 6.17 × 2.72 × 5.62 |
| <img src="catalogo/AulasUTEZ_Cancel.png" width="90"> | **Cancel** / **CancelVano** / **CancelPuerta** | Cancel del lobby: ciego, con vano y con puerta (el vidrio va aparte). | 2.00 de módulo |
| <img src="catalogo/AulasUTEZ_MuroCortina.png" width="90"> | **MuroCortina** | Muro cortina de la escalera. | 0.14 × 3.05 × 2.00 |
| <img src="catalogo/AulasUTEZ_AccesoPrincipal.png" width="90"> | **AccesoPrincipal** | Acceso del vestíbulo (4 m). | 0.16 × 3.05 × 4.00 |
| <img src="catalogo/AulasUTEZ_Wall.png" width="90"> | **Wall** / **WallVino** / **WallWin** / **WallDoor** | Muros de aula: liso, vino, con ventana alta y con puerta. | 2.00–2.60 de módulo |
| <img src="catalogo/AulasUTEZ_PilarVino.png" width="90"> | **PilarVino** | Pilar vino (el mismo del pasillo). | 0.52 × 3.10 × 0.52 |
| <img src="catalogo/AulasUTEZ_Faja.png" width="90"> | **Faja** | Canto de losa entre plantas. | 0.14 × 0.45 × 2.00 |
| <img src="catalogo/AulasUTEZ_MuroPasillo.png" width="90"> | **MuroPasillo** | Muro de 20 m que cierra el pasillo en el vestíbulo. | 20.28 × 3.05 × 0.14 |

*(`Floor`, `Ceil`, `LampOn` y `LampOff` de aulas ya no se usan en Unity: el piso y el plafón
se arman con las piezas del pasillo.)*

## 6. Kit del pasillo (Docencia 4)

| | Nombre | Qué es | Medidas |
| --- | --- | --- | --- |
| <img src="catalogo/PasilloUTEZ_FloorTile.png" width="90"> | **FloorTile** + **FloorGrout** | Loseta del piso y su junta. | 0.49 × 0.04 × 0.49 |
| <img src="catalogo/PasilloUTEZ_CeilingTile.png" width="90"> | **CeilingTile** + **CeilingGrid** | Placa del plafón y su rejilla. | 0.49 × 0.03 × 0.49 |
| <img src="catalogo/PasilloUTEZ_CeilingLampOn.png" width="90"> | **CeilingLampOn** / **CeilingLampOff** | Luminaria del plafón, prendida y fundida. | 0.48 × 0.06 × 0.48 |
| <img src="catalogo/PasilloUTEZ_PillarRed.png" width="90"> | **PillarRed** | Pilar vino del pasillo (cada 7 m). | 0.52 × 3.10 × 0.52 |
| <img src="catalogo/PasilloUTEZ_WallBay.png" width="90"> | **WallBay** / **WallBayDoor** | Bahía de muro de 6.50 m, lisa o con puerta de aula. | 0.15 × 3.05 × 6.50 |
| <img src="catalogo/PasilloUTEZ_EndCap.png" width="90"> | **EndCap** | Remate del pasillo. | 4.55 × 3.08 × 0.18 |
| <img src="catalogo/PasilloUTEZ_DoorGlass.png" width="90"> | **DoorGlass** | Hoja de puerta de cristal del EXIT. | 1.00 × 2.35 × 0.09 |
| <img src="catalogo/PasilloUTEZ_ExitSign.png" width="90"> | **ExitSign** + **ExitText** | Letrero de salida y su texto emisivo. | 1.05 × 0.40 × 0.06 |
| <img src="catalogo/PasilloUTEZ_Bench.png" width="90"> | **Bench** | Banca del pasillo. | 1.55 × 0.46 × 0.46 |
| <img src="catalogo/PasilloUTEZ_Extinguisher.png" width="90"> | **Extinguisher** | Extintor con su soporte. | 0.18 × 0.60 × 0.18 |

---

## 7. El personaje del jugador

Se ve en la sombra, en el reflejo del vidrio y, las manos, todo el tiempo. Es el personaje de
la hoja del usuario (`05-arte/referencias/personaje_hoja_original.jpg`), modelado con sus
medidas y con la hoja misma como textura. Lleva **huesos** y `CuerpoJugador` los mueve (paso,
agacharse, cabeza, brazo de la linterna, y quieto respira, pasa el peso de un pie al otro y
mira alrededor). La mano derecha empuña la linterna o lleva lo de la barra rápida (desde la
ronda 6, en primera persona solo se ve esa mano, y solo cuando lleva algo).

| | Nombre | Qué es | Medidas |
| --- | --- | --- | --- |
| <img src="catalogo/Personaje_Jugador_Cuerpo.png" width="90"> | **Jugador_Cuerpo** | Sudadera granate con el escudo **UTEZ** (repintado sobre la hoja: "UTEZ", "EMILIANO ZAPATA", "UNIVERSIDAD"), capucha caída, mochila de lona con solapa y bolsas, pantalón cargo con parches, botas, pelo revuelto. `SM_Personaje`: 31k triángulos, 20 huesos. | 1.76 m de estatura |
| <img src="catalogo/Personaje_Jugador_Manos.png" width="90"> | **Jugador_Manos** | La mano derecha de primera persona (`SM_ManoFP_Der`), como la referencia del usuario: empuña la linterna con la palma a la vista, sucia, con arrugas en los nudillos, venas y uñas con tierra; manga granate con puño de resorte deshilachado. **17 huesos**: `ManosPrimeraPersona` la mueve (sube al sacar algo y baja al guardarlo, entra rápido a recoger, se queda atrás al mirar, se mece al paso, tiembla con el miedo, abre los dedos para un objeto, latigazo al lanzar). No se ve si no lleva nada. Piel con el shader `TurnoNocturno/PielFP` y el rebote de la linterna. | 15k triángulos |
| <img src="catalogo/Personajes_Monstruo.png" width="90"> | **Monstruo** | El espectro de la hoja `mounstro.jpg`, pintado en carne viva con sangre (costras, chorros, hueso manchado): costillas, orejas enormes, tentáculos, alas con membrana y garras; camina con IK, tiene espasmos, ojos que brillan y gotea sangre que mancha el piso (`CriaturaProcedural`). Es lo que se ve de cada `EnemyBrain`. | 60k triángulos, 73 huesos |

Para cambiar algo: los scripts `13`–`16` (personaje y manos), `11`, `12` y `17` (monstruo) de
`05-arte/blender/props/` (ver su `LEEME.md`); en Unity `Tools → TurnoNocturno → Personaje →
1 y 2` y `Monstruo → Todo`.

---

## Cómo se pide y cómo se agrega

- **Para colocar algo:** dime el **Nombre** y el sitio ("en el paso B del lab", "junto a la
  puerta del Aula 102", "en la mesa del profesor"). Si es un objeto que se recoge, lo pongo
  como `Pickup_*`; si es decoración, va al `layout` de la sala o al nivel.
- **Para un objeto nuevo:** se modela en `05-arte/blender/props/` (ver su `LEEME.md`), se
  hornea y se exporta, y en Unity `Props UTEZ/1` le hace material y prefab visual. Si se lanza,
  entra en la lista `Lanzables` del paso 3; si se recoge, `Props UTEZ/6` le hace su ficha con
  icono.
- **Todavía son provisionales** (cubos o cilindros de colores): el **panel eléctrico**, el
  **portón de salida** y los **triggers** de fin de nivel. Los dos primeros **no van en
  Docencia 4**: se rehacen en la entrada principal de la universidad.
