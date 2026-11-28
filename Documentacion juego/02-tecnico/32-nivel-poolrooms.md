# Nivel Poolrooms UTEZ y Jefe Araña Gigante (2026-11-24)

> (2026-11-28) Las Poolrooms son uno de los cuatro edificios de la explanada (`34-explanada-lobby.md`): su puerta **POOLROOMS** está en la malla del este y se abre con 2 edificios evacuados. Se sale con las 3 válvulas (ya no pide el fusible: con el inventario de la campaña traes el del nivel 2) y vuelves frente a la puerta. El nivel tiene NavMesh para su plano.

Nuevo nivel explorable no lineal ([`Assets/_Project/Scenes/Level_Poolrooms.unity`](../../TurnoNocturnoUTEZ/Assets/_Project/Scenes/Level_Poolrooms.unity)) inspirado en las *Poolrooms* de *Escape the Backrooms* y en la estructura de progresión por zonas del campus de la UTEZ.

---

## Cómo se juega

1. **Complejo subterráneo no lineal de 6 alas (`68 × 76 m`, 17 × 19 celdas de 4 × 4 m):**
   - **Vestíbulo Sur de Recepción (Zona Seca):** Punto de arranque (`(0, 0.55, -34)`) con terminal de guardado (`Checkpoint_PC`), casillero y acceso hacia el agua.
   - **Gran Rotonda Central:** Salón inundado con una **isla central seca**, **puentes elevados en cruz** (`PoolBridge`) sobre las albercas, columnas circulares de azulejo cian (`PoolPillarRound`) y arcos monumentales (`PoolWallArch`).
   - **Ala Oeste — Laberinto de Arcos:** Corredores inundados con muros con ventanas internas (`PoolWallWindow`), arcos laterales, casillero y la plataforma seca de la **Válvula Hidráulica #1** (`(28, 0.45, 16)`).
   - **Ala Este — Cisterna de Pasarelas:** Pasarelas y puentes sobre fosas inundadas, casillero y la plataforma seca de la **Válvula Hidráulica #2** (`(-28, 0.45, 16)`).
   - **Santuario Hundido Norte:** Sala de columnas cuadradas (`PoolPillar`), tragaluces circulares (`PoolSkylight`), escalerillas cromadas (`PoolLadder`), casillero y la terraza seca de la **Válvula Hidráulica #3** (`(16, 0.45, 28)`).
   - **Cámara de Esclusa Norte (Salida):** Al fondo del Santuario Norte (`(0, 0.45, 34.5)`), donde el **Fusible Industrial** está resguardado dentro de una jaula láser (`Esclusa_Fusible`) que se desbloquea automáticamente al activar las **3 válvulas**.
2. **Escalones sumergidos perimetrales (`PoolStepEdge`):**
   - Toda frontera entre una celda de agua (`z = 0.0 m`) y una plataforma o puente seco (`z = 0.45 m`) genera automáticamente un escalón sumergido de azulejo (`z = 0.23 m`), además de **8 escalerillas cromadas (`PoolLadder`)** ancladas en los bordes de la Isla Central y las terrazas Sur/Norte. Así el `CharacterController` del jugador puede salir del agua hacia cualquier plataforma seca sin atorarse jamás.
3. **El Jefe: Araña Gigante (`PoolSpiderBoss.cs`):**
   - **Jamás entra ni pisa el agua:** Valida la grilla de 121 celdas secas (`celda.seco == true`) y lanza un raycast vertical (`y >= 0.28 m`). Si el jugador salta al agua, la araña se frena en seco en la orilla.
   - **Deambulación libre por 3 superficies (Suelo Seco ↔ Paredes/Columnas ↔ Techo):**
     - Patrulla boca abajo por el **techo (`y = 4.08 m`)** viajando entre las 6 alas (eligiendo destinos a más de 16 m de distancia).
     - Al llegar a un ala, desciende verticalmente por una **pared o columna** hacia la plataforma seca (`y = 0.46 m`) y patrulla caminando por los puentes y pasarelas secas antes de volver a trepar al techo.
   - **El agua como zona segura de sigilo:**
     - Mientras el jugador está dentro del agua, la araña **no se queda encima de él ni reacciona al chapoteo de los pasos en el agua**: continúa deambulando por las alas.
     - Solo persigue al jugador cuando lo detecta en **suelo seco** dentro de su cono de visión frontal (`120°`, `15.5 m`) o cuando escucha un ruido en seco (girar una válvula con `E`, correr sobre azulejo seco o lanzar un objeto distractor).
4. **Duración de batería extendida (5×) y suministros:**
   - Por tratarse de un nivel amplio de exploración a oscuras (`68 × 76 m`), la linterna consume `0.8/s` en lugar de `4.0/s` (**125 segundos continuos por carga completa**) y su alcance sube a `24 m`, además de contar con **4 baterías recargables** (puente sur y junto a cada una de las 3 válvulas) y objetos lanzables en los puentes.
5. **Conexión prevista con el exterior del campus (Idea guardada):**
   - Además del portal opcional en el edificio gemelo de `Level_03` (`BuildingPortalDoor.cs`), cuando se integre el mapa completo del exterior del campus con la **zona de la alberca de la UTEZ**, el jugador irá hacia la alberca llevando la llave/ítem del nivel anterior y, justo antes de usarla, caerá directamente (*no-clip* / trampa) hacia `Level_Poolrooms` conservando su inventario (`clearRunProgressOnThisLevel = false`).

---

## Cómo se rehace

```
Blender (sin interfaz, desde la raíz del repositorio):
  "D:/blender.exe" -b --python "Documentacion juego/05-arte/blender/poolrooms/01_poolrooms.py"

Unity:
  Tools → TurnoNocturno → Poolrooms UTEZ → Todo (1 + 2)
  (Opcional) Tools → TurnoNocturno → Poolrooms UTEZ → 3 - Conectar puerta en Level_03 (Edificio Gemelo)
```

---

## Blender: `01_poolrooms.py` (`TN_UTEZ_Poolrooms.blend`)

El script construye desde cero las texturas, materiales, modelos curvos orgánicos y el mapa ensamblado:

- **14 texturas repetibles (`Art/Textures/PoolroomsUTEZ/BK_Pool*`)**: azulejo blanco (`BK_PoolTileWhite_*`), azulejo cian de alberca (`BK_PoolTileCyan_*`), tragaluz emisivo (`BK_PoolSkylight_*`) y metal cromado (`BK_PoolLadder_*`).
- **15 piezas arquitectónicas modulares (`Art/Models/PoolroomsUTEZ/SM_Pool*.fbx`)**:
  `PoolFloor`, `PoolWalkway`, `PoolBridge`, `PoolStepEdge`, `PoolStairs`, `PoolWall`, `PoolWallArch`, `PoolWallWindow`, `PoolPillar`, `PoolPillarRound`, `PoolCeil`, `PoolSkylight`, `PoolLadder`, `PoolSlideTube`, `PoolWater`.
- **Geometría curva orgánica (cero bloques cuadrados) en Jefe y Válvulas:**
  - **`SM_PoolSpider.fbx`:** Cuerpo esculpido con elipsoides de alta resolución (`ellipsoid`, `u_segs=32, v_segs=22`) para cefalotórax, cintura (pedicelo), abdomen en gota con nódulos dorsales rojos bioluminiscentes, hileras traseras, 8 ojos esféricos emisivos, pedipalpos, quelíceros curvos de 3 tramos cónicos y **8 patas articuladas** (`Leg_L0..3`, `Leg_R0..3`) formadas por conos/cilindros orientados (`limb_segment`) con esferas en las coyunturas y espinas quitinosas.
  - **`SM_PoolValve.fbx`:** Columna hidráulica cilíndrica con bridas atornilladas, anillos toroidales y un volante rojo giratorio (`Wheel`) modelado con un **aro toroidal continuo** (`torus_ring` de `40 × 18` segmentos), 6 perillas esféricas ergonómicas y 6 rayos cilíndricos suaves.
- **`layout_poolrooms.json`:** Exporta las **970 instancias**, **23 luces de tragaluz** y las **259 celdas** (con su bandera `"seco": true/false` para la IA de la araña).

---

## Unity: `Dev_SetupPoolroomsUTEZ.cs` e Iluminación

- **Preservación de escala y ejes FBX:** Desempaqueta cada FBX (`UnpackPrefabInstance`) respetando la rotación (`-90° X`) y escala (`100×`) de la raíz importada, y calcula tangentes MikkTSpace (`CalculateMikk`) para el sombreado curvo de la araña y las válvulas.
- **Limpieza de objetos heredados:** Al clonar `Level_01.unity` hacia `Level_Poolrooms.unity`, destruye `Pasillo_UTEZ`, `PlantaAlta_Gameplay` (evitando que queden casilleros de planta alta flotando a `Y = 3.54 m`), `Puertas`, `CargadorSalas`, `Apagon` y `Terror`, y coloca únicamente **5 casilleros a nivel de plataforma seca (`Y = 0.45 m`)** pegados contra muros perimetrales reales.
- **Oscuridad abisal y luces por área con sombras reales:**
  - Apaga el `Directional Light` y elimina el `Skybox` de reflejos (`RenderSettings.skybox = null`, `Smoothness = 0.54` en azulejos) para evitar brillo plástico global.
  - Ambiente nocturno oscuro (`ambientSkyColor = (0.022, 0.045, 0.058)`) y niebla exponencial (`0.032`).
  - Cada uno de los 23 tragaluces proyecta un **`Spot Light` hacia abajo con sombras suaves (`LightShadows.Soft`, `shadowStrength = 0.88`, `range = 10.5 m`)**, de modo que solo se ilumina el área bajo cada tragaluz y las columnas/arcos proyectan sombras hacia los corredores oscuros.
- **Integración con `GuiaNivel` y `Prologo`:**
  - `Prologo.cs` muestra las páginas de introducción de `Level_Poolrooms`.
  - `GuiaNivel.cs` actualiza en tiempo real el objetivo arriba a la izquierda y marca en el mapa (`M`) la válvula hidráulica pendiente más cercana (`0/3..3/3`), luego el Fusible Industrial en la Cámara Norte y finalmente la esclusa de salida.

---

## Archivos nuevos y modificados

| Archivo | Qué hace |
| --- | --- |
| `Documentacion juego/05-arte/blender/poolrooms/01_poolrooms.py` (nuevo) | Generador en Blender del complejo de 6 alas (`TN_UTEZ_Poolrooms.blend`), 14 texturas, 15 FBX modulares, `SM_PoolSpider.fbx`, `SM_PoolValve.fbx` y `layout_poolrooms.json` |
| `Scripts/Enemy/PoolSpiderBoss.cs` (nuevo) | IA y animación procedural de 8 patas/quelíceros del Jefe Araña Gigante (camina en suelo seco, paredes y techo; nunca entra al agua; deambula entre las 6 alas) |
| `Scripts/World/PoolValve.cs` (nuevo) | Válvula hidráulica interactuable (`IInteractable`): gira el volante rojo 720°, emite ruido en `NoiseBus`, cambia su luz de rojo a verde y al abrir las 3 desactiva `Esclusa_Fusible` |
| `Scripts/World/BuildingPortalDoor.cs` (nuevo) | Puerta de transición hacia otro edificio/subnivel (`Level_03` → `Level_Poolrooms`) conservando el inventario en `RunProgress` |
| `Scripts/Editor/Dev_SetupPoolroomsUTEZ.cs` (nuevo) | Menú `Tools/TurnoNocturno/Poolrooms UTEZ/*`: crea materiales URP, prefabs y construye `Level_Poolrooms.unity` |
| `Scripts/Editor/Dev_PasilloUTEZ_Importer.cs` | Registra `Textures/PoolroomsUTEZ/` (`Repeat`, `anisoLevel = 8`) y `Models/PoolroomsUTEZ/` |
| `Scripts/Flashlight/FlashlightController.cs` | Método `ConfigurarConsumo` para ajustar el gasto (`0.8/s`, 125 s continuos) y alcance (`24 m`) en niveles amplios sin alterar los demás niveles |
| `Scripts/Systems/GuiaNivel.cs` y `Scripts/UI/Prologo.cs` | Objetivo dinámico en pantalla (apuntando a la válvula pendiente más cercana, al fusible y a la salida) e introducción de `Level_Poolrooms` |
