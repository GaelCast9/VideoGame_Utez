# Tema de terror: la versión abandonada del edificio (ronda 8)

*2026-09-19.* El usuario pidió hacer **el diseño que ya tenemos, pero de terror**, conservando
las cosas normales (sin terror) en otra carpeta, y mandó una referencia de cómo quiere el
pasillo (`05-arte/referencias/pasillo_terror_referencia.webp`): pintura que se cae, plafón roto,
basura, casi todas las lámparas fundidas, niebla, y el monstruo al fondo. También pidió un
análisis de la imagen en cuatro puntos (abajo, §6).

![normal, terror y la referencia](../05-arte/exports-unity/ronda8-comparacion.png)

*De izquierda a derecha: versión normal, versión de terror y la referencia.* Capturas:
`05-arte/exports-unity/ronda8-normal.png` y `ronda8-terror.png`.

---

## 1. Las dos versiones: qué es de cuál

| | Dónde vive | Quién la escribe |
| --- | --- | --- |
| **Normal** (como las fotos de la UTEZ) | `Art/{Materials,Textures,Models,Prefabs}/{PasilloUTEZ,AulasUTEZ,Props}` — **sin cambios** | Los scripts de Blender y los menús del kit, como siempre |
| **Terror** | `Art/Terror/` | `Tools → TurnoNocturno → Tema` y los scripts de `05-arte/blender/terror/` |

Lo normal **no se movió**: once herramientas y los scripts de exportación de Blender escriben en
esas rutas. Moverlo habría roto la regeneración del kit.

`Art/Terror/`:

```
TemaTerror.asset          los 57 pares material normal ↔ material de terror, y cuál está puesta
Volumen_Terror.asset      posproceso y niebla de terror (se afina en su inspector)
Materials/{PasilloUTEZ,AulasUTEZ,Props}/   un material por cada normal: MISMO nombre y MISMO
                          horneado, con el shader Deterioro encima
Materials/Basura/, Mat_Terror_Losa.mat
Textures/T_Terror_Descascarado.png, T_Terror_Mugre.png   (el deterioro; datos, sin sRGB)
Textures/Basura/, Models/Basura/, Prefabs/Basura/        16 piezas de basura
Shaders/Deterioro.shader + DeterioroInput.hlsl, NieblaVolumetrica.shader
```

En cada escena del edificio (`Level_01`, `Aula_101/102/103`, `Lab_Computo`, `Vestibulo`,
`Pasillo_P2`, y desde la ronda 9 `Bano_Mujeres` y `Ala_Soporte`) hay un objeto raíz **`Terror`** (componente `CapaTerror`) con todo lo que solo
existe en terror: sus luces, el plafón que cuelga, la basura y el volumen de posproceso.
`Level_02` y `Level_03` (niveles de bloqueo) no se tocaron.

**Respaldo** de antes del cambio (escenas, prefabs y ajustes de render):
`GitHub/TurnoNocturnoUTEZ/_respaldos/2026-09-19_antes_del_terror/`.

---

## 2. Cambiar de una a otra

Menú `Tools → TurnoNocturno → Tema`:

| # | Menú | Qué hace |
| --- | --- | --- |
| 1 | Crear materiales de terror | Un material de terror por cada normal, con el deterioro según qué es (muro, piso, plafón, metal, vidrio…). **Rehace** los ajustes de deterioro desde los presets del código |
| 2 | Poner TERROR (todo el proyecto) | Prefabs y escenas pasan a los materiales de terror; cada escena prende su capa `Terror` (la arma si no la tiene); la cámara del jugador prende el posproceso y la linterna se vuelve cálida. Guarda |
| 3 | Poner NORMAL (todo el proyecto) | Lo contrario. Lo de terror **no se borra**: la capa queda apagada |
| 4 | Rehacer la capa de terror de la escena abierta | Luces, plafón, basura y volumen, desde cero |
| 5 | Rehacer las capas de todas las escenas | Lo mismo en las 7 escenas |
| 6 | Basura: materiales y prefabs | De lo que exporta `basura.py` |

Hoy el proyecto quedó en **TERROR**. Probado: 3 → exactamente lo de antes (0 materiales de
terror, las luces y el ambiente originales), y 2 → otra vez terror.

**Ojo al regenerar el kit** (menús `Pasillo UTEZ`, `Aulas UTEZ`, `Props UTEZ`): escriben
materiales normales en los prefabs. Lo seguro: **3** (normal) → regenerar → **2** (terror) → **5**
si cambió la geometría (las capas guardan referencias a losetas y lámparas).

Una capa también se puede prender o apagar a mano en la jerarquía: al apagarla devuelve las
luces normales, las losetas y el ambiente de la escena.

---

## 3. Cómo está hecho

### 3.1 El deterioro: `TurnoNocturno/Deterioro`

Mismas cuentas de luz que URP/Lit sobre el horneado de siempre; encima, en **coordenadas de
mundo** (triplanar), para que cada tramo del pasillo sea distinto aunque las piezas sean
idénticas (horneado en Blender, la misma mancha saldría en las 10 bahías):

- **pintura vieja** que se destiñe a gris verdoso y **se cae a placas**, con el aplanado claro
  debajo, la sombra bajo el borde de cada escama, el borde en relieve (por derivadas de pantalla)
  y craquelado; más caída cerca del piso,
- **mugre** en nube, **chorros** de agua que bajan por el muro, **manchas de humedad** con aureola
  (plafón y piso), **humedad al pie** del muro con su línea de marea,
- **óxido** en el metal, **polvo** en lo que mira hacia arriba; la mugre apaga la emisión de las
  lámparas.

Vidrio y metal pulido (suavidad o metal altos en el horneado) no se pelan. Las propiedades
base se llaman como las de URP/Lit, y las del deterioro van en el mismo bloque de material que
las de URP: el shader sigue en el **SRP Batcher** (lo usan ~3000 piezas). Las texturas del
deterioro salen de `05-arte/blender/terror/texturas_deterioro.py` (ruido filtrado en frecuencia
y celdas de Voronoi que dan la vuelta).

Presets por tipo (en `Dev_TemaTerror.PresetDe`): muros (pelado 0.2, chorros 0.6, humedad 0.55 m),
pilares vino (pelado 0.16, escamas chicas), piso (mugre 0.5, polvo), plafón (manchas de agua
0.3), retícula y barandales (óxido), lámparas (sucias, emisión al 30 % y amarillenta), vidrios
(mugre y chorros), casilleros (óxido 0.55), muebles y aparatos (polvo, plástico amarillento).
Lo que se recoge o se lanza **se queda limpio**: en la oscuridad tiene que distinguirse.

**Ronda 9 (2026-09-23).** Con los baños y el ala de soporte entraron cuatro presets más en
`Dev_TemaTerror.PresetDe`, y van **antes** de la regla de muros porque `Mat_Aula_WallAzulejo`
también contiene `Aula_Wall`:

| Material | Qué le pasa |
| --- | --- |
| `WallAzulejo` | no se descarapela (0.05): se ensucia, chorrea y se mancha de agua |
| `Inodoro`, `Mingitorio`, `Lavabo` | loza con chorretes, agua, algo de óxido y grietas |
| `Mampara*` (WC y divisorias del cómputo) | laminado despintado, mugre y óxido bajo (0.12: con 0.30 parecían manchas de sangre) |
| `Estante`, `Secador` | metal oxidado |

`Mat_Aula_Espejo` **no** tiene versión de terror a propósito: es un Lit metálico liso para
que el reflection probe le ponga el reflejo, y con el deterioro encima dejaba de reflejar.

---

### 3.2 La capa de cada escena: `CapaTerror`

Al prenderse:

- apaga el grupo de luces normales (`…/Luces`) y deja las de terror (`Terror/Luces`);
- oculta las losetas de plafón que faltan con `Renderer.forceRenderingOff`, y apaga la luz de las
  lámparas fundidas con `MaterialPropertyBlock`: ninguno de los dos se guarda en la escena, así
  que la versión normal queda intacta;
- pone el ambiente oscuro y frío, y los reflejos al 15 %.

Al apagarse devuelve el ambiente original, que guardó al armarse. Funciona también en el editor.

**Lámparas** (`LamparaTerror`): de las 35 del pasillo quedan vivas 12, amarillentas y de más
alcance. Están **a mano en `Level_01`**, como la referencia:

- una adelante a la derecha del arranque y otra más allá;
- una a media distancia, para que el monstruo quede en silueta;
- una junto al EXIT;
- algunas **Parpadea** (tubo que falla, a ráfagas) o **Muriendo** (casi siempre apagada; el
  arrancador intenta con destellos y chasquido eléctrico).

Si el monstruo pasa a menos de 7 m de una lámpara, la lámpara parpadea sola. En las demás salas
las lámparas se reparten al azar, siempre igual.

**Plafón**: faltan losetas (a veces dos o tres juntas) y una de cada cuatro cuelga de un lado.
En `Level_01` hay además un hueco doble, otro más adelante y dos colgando a la vista desde el
arranque. Arriba va una **losa** de concreto sucio, para que el hueco no sea un negro plano.

**Basura** (`05-arte/blender/terror/basura.py`, 16 piezas horneadas):

- **Qué hay:** pedazos del plafón y media loseta, hojas con renglones, bolas de papel, latas de
  refresco, tierra, escombro, escamas de pintura y cartón.
- **Cómo se reparte:**
  - bajo cada hueco, la loseta que cayó y sus pedazos;
  - junto a los muros, escamas y escombro;
  - en el piso, sobre todo papeles.
  - Busca el piso con rayos (no se sube a mesas ni queda dentro de un muro) y deja libres los
    objetos que se recogen, los casilleros, las puertas, la grabadora y el arranque.
  - No lleva colliders: no estorba ni al jugador ni al monstruo.
- **Cuánta quedó:** 105 piezas en el pasillo; 30–50 por sala.

### 3.3 Niebla volumétrica: `NieblaVolumetrica` + `NieblaTerror`

URP no trae niebla volumétrica. Esta es un *renderer feature* del `PC_Renderer` con dos pasadas
antes del posproceso:

1. **Rayos a media resolución.** De la cámara a lo que hay enfrente, en 28 pasos con desfase por
   píxel:
   - en cada paso suma la luz que la niebla le quita a cada luz del clúster de Forward+
     (lámparas y linterna, **con sus sombras**), según el ángulo;
   - le suma la luz del ambiente y se come lo que queda detrás;
   - es más espesa junto al piso y tiene jirones que se mueven.
2. **Mezcla a resolución completa.** Pesa las muestras vecinas por parecido de profundidad, así
   no hay halos alrededor de lo que está enfrente y la silueta del monstruo queda limpia.

Los ajustes están en el componente **Niebla de terror** de `Volumen_Terror.asset`. Sin ese
componente (versión normal) no hace nada. El polvo pegado a la cámara no brilla; sin eso, la
linterna hacía una pared de luz enfrente.

### 3.4 Posproceso (`Volumen_Terror.asset`, dentro de la capa)

| Efecto | Valor |
| --- | --- |
| Tonemapping | ACES |
| Exposición | +0.9 |
| Contraste | +16 |
| Saturación | −38 |
| Balance | frío y verdoso |
| Split toning | sombras verde azulado, luces cálidas |
| Viñeta | 0.42 |
| Grano de película | 0.4 |
| Aberración cromática | 0.12 |
| Bloom | halo de las lámparas |

En terror la cámara del jugador lleva **SMAA**, y la linterna tiene luz de foco viejo
(1.0, 0.84, 0.64). Los menús ya no pisan el perfil: se afina en su inspector.

### 3.5 Rendimiento

En el editor, con todo prendido: **130–140 fps** en el arranque de `Level_01` (sin niebla eran
~187). La niebla va a media resolución y sin sombras suaves dentro de ella.

---

## 4. Lo que se tocó del juego (poco, y todo reversible)

- `FlashlightController.Titubeo`: un multiplicador de intensidad (0–1) que mueve
  `Avistamiento`; no apaga la linterna ni gasta batería.
- `HudMinimo` (nuevo) + `GameplayHud`, `InventarioUI`, `CrosshairHUD`: el HUD aparece solo cuando
  hace falta (ver §6.1); `PauseMenuController`: el interruptor en Opciones (tecla 2).
- `SonidosJuego.Avistamiento()` y `.Chispazo()`: los sonidos de §6.4.
- `Dev_PasilloUTEZ_Importer`: importa también `Terror/{Textures,Models}/Basura`.

---

## 5. Trampas (lo que salió mal y por qué)

1. **Abrir una escena en modo Single descarga los assets que nadie usa**, y la referencia a
   `TemaTerror` quedaba muerta a medio cambio. Se vuelve a cargar después de cada `OpenScene`.
2. **Los huecos del plafón "no se veían"** (y parecía que `forceRenderingOff` no servía con el
   GPU Resident Drawer). Sí servía: una loseta **colgando** giraba hacia **arriba** del plafón y
   tapaba el hueco por encima. El ángulo de la bisagra va negativo. Además, en la penumbra un hueco
   oscuro no se distingue: se revisa con una cámara y una luz de prueba justo abajo.
3. **Las texturas de la basura entraron como textura común** (el normal sin marcar): Unity las
   importó antes de compilar la regla nueva del importador. Tras cambiar un `AssetPostprocessor`,
   reimportar la carpeta.
4. **`publicar()` de proplib quiere NOMBRES de material**, no objetos.
5. **Mucha niebla = sopa**: con densidad 0.07 y la linterna al 1/d² junto a la lente, la pantalla
   era una pared beige. Densidad 0.04, tope de 1.2 a la caída y nada de brillo a menos de ~1 m.
6. **Muro "piel de vaca"**: con la zona grande pesando 0.56 salían manchones. Con más peso a las
   placas, la pintura se cae en escamas sueltas alrededor de las zonas malas.
7. **Mixed ≠ horneado**: las luces del pasillo son *Mixed*, pero no hay lightmaps; por eso se
   pueden apagar sin dejar rastro de rebote.

---

## 6. La referencia, en cuatro puntos (lo que se pidió analizar)

### 6.1 Composición sin HUD

La pantalla no tiene nada que no sea el mundo: la mano con la linterna abajo a la derecha (lo
único "tuyo") y el pasillo, cuyas líneas (piso, plafón, muros) convergen justo donde está el
monstruo. El ojo va de la mano al punto de fuga sin tropezar con barras ni números.

Sin HUD el jugador no **lee** su estado, lo **siente**. No sabe cuánta batería le queda hasta que
la linterna titubea; no ve la estamina, oye su respiración. Esa incertidumbre es vulnerabilidad,
y la linterna se vuelve el único indicador: si falla, estás en problemas. Sin marco de interfaz,
la pantalla deja de ser un juego y se vuelve una ventana; la viñeta hace el resto.

**Hecho:** HUD mínimo por omisión.
- La barra rápida aparece al cambiar de objeto o recoger algo.
- La estamina, mientras se gasta.
- La batería, al prender, apagar o recargar, y siempre si queda poca, latiendo.
- La mira es un punto casi invisible y solo aparece si hay algo con qué interactuar o se lleva
  algo para lanzar.
- Con poca batería la linterna **tropieza** y con cansancio se oye la respiración (ya existía):
  el estado se siente sin mirar nada.

Se cambia en **Pausa → Opciones → HUD**.

### 6.2 Tensión visual y siluetas

La imagen tiene tres planos de luz:
- el primero, iluminado (la lámpara del techo y la mano);
- el medio, oscuro;
- el fondo, con niebla iluminada.

El monstruo está entre el plano oscuro y la niebla clara, así que se lee **por silueta**: oscuro
contra claro, sin detalle. Lo que no se ve completo asusta más, porque la imaginación lo completa.
La silueta es vertical, delgada, con extremidades largas y abiertas, y rompe las líneas rectas
del pasillo (todo ahí son rectángulos): por eso salta a la vista. La **viñeta** oscurece las
esquinas, encierra la vista y la empuja al centro. La **niebla** da profundidad (lo lejano pierde
contraste) y es el telón contra el que se recorta la figura; también hace visibles los haces de
luz.

**Hecho:**
- Niebla volumétrica con luz y sombras (§3.3).
- Una lámpara viva a media distancia y otra junto al EXIT, que iluminan la niebla detrás de donde
  pasa el monstruo.
- Tramos oscuros entre lámparas fundidas.
- Viñeta y grano.

Para diseñar niveles: poner una lámpara viva **detrás** de los puntos por donde patrulla el
monstruo, y así aparece en silueta.

### 6.3 Contraste de iluminación

La luz cálida (la linterna, la lámpara vieja) es el color del fuego y de la casa: es la zona
segura, y es **pequeña y débil**, porque no llega al fondo. Todo lo demás es frío (gris verdoso,
azulado): hostil y desconocido. El jugador queda aislado en una burbuja cálida dentro de un
edificio frío, y el monstruo vive en lo frío. La temperatura también separa los planos: cálido
cerca, frío lejos, más profundidad.

**Hecho:**
- La linterna es de foco viejo, cálida, y las lámparas que quedan, amarillentas.
- El ambiente es oscuro y frío, y la niebla toma del ambiente un tono frío.
- En el posproceso: balance frío y verdoso, sombras verde azulado, luces cálidas y poca
  saturación.

### 6.4 Sonido y linterna al ver a la criatura

**Hecho** (`Avistamiento.cs`):
- **El momento de verla.** Cuenta como "verla" si está en pantalla, sin nada enfrente, y además:
  - la linterna le da,
  - o está junto a una lámpara viva,
  - o está a menos de 7 m.
- Si no se le veía en un rato:
  - **golpe grave** (subgrave que cae) y **zumbido de oído**, dos sonidos sintetizados por
    nosotros;
  - el edificio **se calla** 2.5 s: el silencio antes del susto;
  - el **corazón da un salto**;
  - la linterna **titubea fuerte** 1.3 s, como si la mano temblara y el foco fallara.
- **Antes de verla:** a menos de 12 m la linterna tiene **interferencia**, más fuerte cuanto más
  cerca. Avisa que está ahí sin mostrarla.
- **Las lámparas junto a ella** se vuelven locas y truenan (la criatura "chupa" la corriente).

**Sugerencias** (son decisiones de diseño, por eso no se hicieron solas):
- **Que la luz le importe:** al alumbrarla se congela un instante, o grita y corre. Así el
  jugador decide: ¿la alumbro para verla o apago la linterna y me escondo?
- **Esconderse con la linterna apagada:** hoy el sigilo es por ruido; podría serlo también por
  luz. Con la linterna prendida, te ve de más lejos.
- **Silencio que delata:** sus pasos se detienen cuando la miras de frente (te está viendo).
- **Respiración en el oído** (sonido 2D) cuando está detrás del jugador y cerca.
- **El parpadeo que la acerca** (con moderación): cuando la linterna vuelve a prender, ya está
  más cerca.
- **El falso alivio:** la luz vuelve y ya no está.

---

## 7. Pendiente / ideas

- **Aula y planta alta:** ya tienen su capa (lámparas al azar, basura, posproceso). Cuando se
  diseñen a fondo, conviene elegir a mano sus lámparas vivas (`EstadoLampara`) como en el pasillo.
- **Reflejos:** las sondas se hornearon con la luz normal y en terror se atenúan al 15 %. Se
  pueden hornear otras en terror.
- **Más realismo:** texturas escaneadas CC0 (Poly Haven, ambientCG) para la pintura
  descascarada. Hay que pedir permiso para bajarlas (tamaño y licencia).
- **Monstruo:** en la referencia está de pie con los brazos arriba; aquí tiene la pose de caminar
  de `CriaturaProcedural`.
- `Level_02` y `Level_03` siguen sin tema.
