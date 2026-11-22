# Opciones de gráficos (2026-11-21)

**El problema:** el juego no corre en las PCs del equipo.
**Lo que se hizo:** lo de antes queda como **Ultra**, sin tocar. Hay cuatro niveles más abajo y
un menú `Opciones → Gráficos` (en el menú principal y en la pausa) para cambiar cada cosa
suelta. La primera vez que se abre el juego, se mira la tarjeta de video y se elige un nivel solo.

> Antes se probó cambiar todo a estilo PSX (ronda 11, 2026-10-02). Ese trabajo está guardado en
> `git stash` ("experimento-psx-baja-calidad") y **no** está aplicado. Esta guía no lo necesita.

---

## Cómo dejarlo listo (una sola vez, en el editor)

1. Abrir el proyecto y esperar a que compile.
2. `Tools → TurnoNocturno → Gráficos → 1 - Crear niveles de calidad (Muy bajo a Ultra)`.
   Crea `Assets/Settings/PC_RPAsset_{MuyBajo,Bajo,Medio,Alto}.asset`,
   `Assets/Settings/PC_Renderer_Ligero.asset` y los 5 niveles de `Project Settings → Quality`.
3. `Gráficos → 2 - Informe` muestra en la consola qué trae cada nivel y qué nivel sugiere la
   detección en esa PC.
4. Hacer commit de lo que salió en `Assets/Settings/` y `ProjectSettings/QualitySettings.asset`.

**Si alguien cambia `PC_RPAsset` (Ultra)**, hay que volver a correr el paso 2. Los otros niveles
son copias de Ultra con sus cambios encima, y al volver a correrlo conservan su GUID.

---

## Qué trae cada nivel

Lo que más pesa en este juego, de más a menos:

1. **La niebla volumétrica.** Por cada píxel avanza N pasos, y en cada paso suma todas las
   lámparas cercanas con su sombra.
2. **La resolución interna.**
3. **Las sombras.** La linterna, y hasta 2 lámparas con sombra suave. Cada lámpara de punto son
   6 mapas de sombra.
4. **El SSAO y el bloom.**
5. **Las texturas.** Unas 70 de 2048 px, que suman ~600 MB de memoria de video.

| | Muy bajo | Bajo | Medio | Alto | **Ultra** (lo de antes) |
|---|---|---|---|---|---|
| Resolución interna | 50 % (bilineal) | 70 % (FSR) | 85 % (FSR) | 100 % | 100 % |
| Niebla volumétrica | Baja: ¼ res, 10 pasos | Baja | Media: 0.35 res, 16 pasos | Alta: ½ res, 22 pasos | ½ res, 28 pasos |
| Sombras | Apagadas | Solo linterna, dura | Linterna + 1 lámpara | Linterna + 2 lámparas, suaves | igual que Alto |
| Atlas de sombras / distancia | 512 / 12 m | 1024 / 14 m | 1024 / 18 m | 2048 / 22 m | 2048 / 22 m |
| SSAO | No | No | No | Sí | Sí |
| Texturas | ¼ | ½ | ½ | Completa | Completa |
| Antialiasing | No | FXAA | FXAA | SMAA | SMAA alto |
| Efectos (bloom, grano, aberración) | Bajos: sin bloom, grano ni aberración | Medios: bloom a ¼ | Medios | Altos | Altos |
| Lámparas de terror prendidas hasta | 18 m | 18 m | 23 m | 28 m | 28 m |
| Reflejo del espejo del baño | 256 | 256 | 384 | 512 | 512 |
| Presupuesto de texturas (streaming) | 128 MB | 192 MB | 256 MB | 384 MB | 384 MB |

Los valores viven en **un solo archivo**: `Scripts/Systems/Graficos/NivelesGraficos.cs`. Para
afinar un nivel se cambia ahí. Si lo que se cambió está en `Bases` (lo del URP asset), hay que
volver a correr `Gráficos → 1`.

**Detección de la PC** (`ConfigGraficos.Detectar`):

| Tarjeta | Nivel |
|---|---|
| Sin tarjeta de video (dibuja el procesador) | Muy bajo |
| Intel HD / UHD | Muy bajo |
| Intel Iris | Bajo |
| AMD integrada | Bajo |
| GeForce MX / GT | Bajo |
| Dedicada, por memoria de video | < 1.8 GB: Bajo · < 3.5 GB: Medio · < 7 GB: Alto · más: Ultra |

Con menos de 6 GB de RAM o un procesador de 2 núcleos, el tope es Bajo. Es solo un punto de
partida: cada quien ajusta después.

---

## Cómo lo usa el equipo

1. Abrir el juego. La primera vez ya elige un nivel según la PC.
2. `Opciones → Gráficos → Mostrar FPS en pantalla: Sí`. El número sale arriba a la derecha:
   verde a 50 o más, amarillo a 28 o más, rojo abajo de eso.
3. Si va lento, bajar en este orden: **Niebla → Sombras → Resolución interna**. Luego Calidad
   general completa.
4. El botón **"Usar el sugerido"** regresa al nivel que detectó para esa PC.

Todo se aplica en el momento y se guarda solo, en PlayerPrefs, con la clave `tn_graficos`.
`Gráficos → 3 - Olvidar lo guardado` borra esa clave para volver a probar la detección.

En el **editor**, la resolución y el modo de ventana no cambian: manda la ventana de Game.
Al **salir de Play** se devuelve todo como estaba: nivel de calidad, escala, texturas y VSync.
Así, probar en "Muy bajo" no deja el proyecto en "Muy bajo".

---

## Cómo está hecho (y las trampas que se evitaron)

| Opción | Dónde se aplica |
|---|---|
| Calidad general | `QualitySettings.SetQualityLevel`: cada nivel tiene su URP asset (sombras suaves o duras, atlas, distancia) |
| Resolución interna | `renderScale` y `upscalingFilter` del URP asset activo |
| Texturas | `QualitySettings.globalTextureMipmapLimit` |
| Niebla | estáticos `NieblaVolumetrica.Activa / ResolucionMax / PasosMax` (topes: nunca suben lo del perfil) |
| Sombras | `FlashlightController.SombraGlobal` y `GestorSombras.LimiteGlobal / TipoGlobal` |
| Distancia de lámparas | `GestorSombras.DistanciaApagadoGlobal` (tope) |
| SSAO | la cámara usa `PC_Renderer` (índice 0) o `PC_Renderer_Ligero` (sin SSAO) con `SetRenderer` |
| Antialiasing | `UniversalAdditionalCameraData.antialiasing` de cada cámara base |
| Efectos | volumen global en memoria (prioridad 1000) en `AplicadorGraficos` |
| Espejo | `EspejoPlano.ResolucionGlobal`; su cámara usa además el renderer ligero |

**Por qué existe `PC_Renderer_Ligero` en vez de apagar el SSAO:** URP quita del build las
variantes de shader que ningún renderer usa. Si todos los renderers llevan SSAO, desaparece la
variante "sin SSAO" y apagarlo en el `.exe` deja los shaders mal. Con un renderer sin SSAO en la
lista, el build conserva las dos. Por eso también cada nivel tiene su **propio URP asset**: así
el build trae las variantes de sombras duras y suaves.

**Por qué "Efectos medios" no quita el "alta calidad" del bloom:** por la misma razón. La
variante de bloom de baja calidad no está en el build, porque ningún perfil la usa. En su lugar,
el bloom empieza a ¼ de resolución y hace menos pasadas. Esos dos ajustes no son variantes de
shader.

**Por qué los sistemas usan estáticos:** la niebla es un renderer feature, y el renderer es un
asset. Escribirlo en Play lo deja cambiado en el proyecto. Los estáticos no tocan ningún archivo.
Como el proyecto tiene desactivada la recarga de dominio al dar Play, se limpian en
`SubsystemRegistration` y al volver al editor.

**Lo que sí se escribe en un asset:** la escala de render, el filtro de reescalado, el límite de
mipmaps y el VSync. URP no los tiene por cámara. En el `.exe` eso vive solo en memoria. En el
editor, `ConfigGraficos` guarda lo de antes y lo devuelve al salir de Play.

**El menú de pausa:** sus botones se manejan por dos caminos. Uno propio, al apretar el clic,
y el `GUI.Button`, al soltar. Al cambiar de panel con el primero, el botón que quedaba debajo
del ratón en el panel nuevo recibía el segundo. Por eso "Opciones" a veces regresaba solo al
panel de arriba, porque "Volver" estaba justo debajo. Ahora no hay nada clicable debajo de
"Opciones", y la ventana de Gráficos funciona solo con `GUI.Button`.

---

## Probado en el editor (2026-11-21, RX 9070 XT)

`Gráficos → 1` creó los 5 niveles sin errores. En Play, en Level_01, se cambió de nivel con
`ConfigGraficos.PonerNivel` y se midió en el mismo sitio del pasillo de inicio:

```
                   Ultra   Alto   Medio   Bajo   Muy bajo
draw calls          2894   2900    1459   1430       1298
objetos con sombra   839    841     636    469          0
triángulos          632k   631k    333k   266k       202k
lámparas con sombra    2      2       1      0          0
```

- La consola quedó limpia en los 5 niveles. Las capturas no tienen materiales rosas ni cian, y
  la niebla, las lámparas y la linterna se ven en todos.
- El espejo (`Espejo_Vidrio`, la puerta EXIT) baja su reflejo de 910×512 a 455×256, y su
  cámara usa el renderer ligero.
- La ventana de Gráficos funciona en la pausa y en el menú principal. Al cambiar una opción
  suelta dice "Personalizado (de …)".
- Al salir de Play todo vuelve a Ultra: nivel, escala, mipmaps, VSync y estáticos. Ningún asset
  queda modificado.
- Los FPS casi no cambian en esa PC (150-180 en todos los niveles). La tarjeta va sobrada y el
  límite es el editor. Lo que hay que medir es el `.exe` en las PCs del equipo.

**Error que ya existía y se corrigió (GestorSombras):** el gestor elegía las lámparas más
cercanas para darles sombra contando también las de la versión normal, que con el tema de
terror están bajo `Pasillo_UTEZ/Luces` apagado. La más cercana, `LampPanel_02`, se quedaba con
un cupo sin verse. Ahora solo cuentan las lámparas visibles y las de terror que el propio gestor
apagó. En el pasillo de inicio, Ultra pasó de 1 a 2 lámparas con sombra (lo que pedía
`maxSombras`) y Medio de 0 a 1.

## Pendiente

- [x] Probar en Play cada nivel en Level_01 y el espejo (ver arriba).
- [ ] Hacer un build `.exe` y probarlo en las PCs del equipo. Anotar la tarjeta de cada quien
      y qué nivel le funcionó, para afinar `Detectar`.
- [ ] Si Muy bajo todavía no alcanza en alguna PC: el siguiente paso sería un shader más simple
      para los materiales (el experimento PSX iba por ahí).
