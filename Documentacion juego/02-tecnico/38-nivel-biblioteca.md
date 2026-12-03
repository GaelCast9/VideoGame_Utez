# Biblioteca UTEZ — el Velador (2026-12-02)

El 5.º edificio de la campaña. Plan y auditoría previa en
[`37-auditoria-logica-y-nuevo-edificio.md`](37-auditoria-logica-y-nuevo-edificio.md).

> **Libros, desorden y tres Veladores (2026-12-03).** Los estantes estaban vacíos y el nivel se
> sentía grande para un solo monstruo. Ahora el acervo tiene libros de verdad
> ([`39-asset-de-libros.md`](39-asset-de-libros.md)), rondan **tres Veladores** (uno por zona), y
> hay carritos de devolución, sillas fuera de sitio, libros por el piso y letreros. Está en el §7.

> **2.ª planta (2026-12-02, por la tarde).** La primera versión era un cuarto de 34 × 26 m con
> tres filas de estantes y se jugaba sin encender la linterna. Está rehecha: 60 × 44 m con nueve
> zonas, construida con el kit del campus en vez de cajas de colores, y con luz de luna por las
> ventanas. La puerta en la explanada pasó de `z = 66` a `z = 40`. Los §2, §4, §5 y §6 son de esta
> versión; la mecánica del §1 no cambió.

| | |
| --- | --- |
| Escena | `Level_Biblioteca` |
| Planta | 60 × 44 m, un solo piso, 3.05 m de alto (el módulo de `AulasUTEZ/Wall`) |
| `id` de campaña | `biblioteca` (**no cambiar**: va en las partidas guardadas) |
| Se abre | al evacuar el Auditorio |
| Monstruo | **tres Veladores** (desde el 2026-12-03, §7) — les atrae la luz |
| Misión | encender las **3 lámparas de emergencia**: archivo, hemeroteca y sala de cómputo |
| Salida | la puerta de servicio del vestíbulo, detrás de una reja |
| Puerta en la explanada | `Portal_Biblioteca` en `(22.8, 0.5, 40)` — la primera de las tres de la malla del este |
| Autor | Víctor (VictorBrito13) |

---

## 1. La mecánica

**Al Velador le atrae la luz. No te ve, no te oye: sigue tu linterna.**

- Linterna **apagada** → ronda despacio y no te encuentra, aunque le pases al lado.
- Linterna **encendida** y con línea de vista hacia ti → se lanza directo y rápido (4.15 m/s,
  más que lo que corres sin estamina).
- La apagas mientras te persigue → sigue **2.6 s** hacia donde vio la luz, después merodea esa
  zona **6 s** y luego vuelve a rondar.
- Escondido en un casillero no te encuentra ni con la linterna encendida.
- Las **filas de estanterías** cortan la línea de vista: son el refugio real del nivel.

**El giro:** cada lámpara que enciendes **se queda prendida**, y el Velador prefiere rondar los
alrededores de las lámparas encendidas. El camino de vuelta no es el de ida. Esa es toda la curva
de dificultad del nivel, y no hace falta ningún director de dificultad para conseguirla.

Por qué este monstruo y no otro perseguidor más: es la única de las cinco mecánicas del juego que
usa la linterna y la batería como recurso, y se lee en tres segundos sin tutorial.

| Edificio | Regla del monstruo |
| --- | --- |
| Docencia 4 / Auditorio | el Espectro **ve y oye** |
| Docencia 3 | el Vigilante se **detiene si lo miras** |
| CEDIM | el Operador solo pisa **tramos con corriente** |
| Poolrooms | la Araña **nunca toca el agua** |
| **Biblioteca** | **el Velador sigue la luz** |

---

## 2. La planta

60 × 44 m, 3.05 m de alto. **La altura es la del módulo del campus** (`AulasUTEZ/Wall` mide 3.05):
todo el edificio está hecho con ese kit, así que cambiarla descuadra los muros, los pilares y los
cancelas.

```
        x=-30               x=-6  x=0  x=6                     x=30
 z=22   ┌──────────┬────────┬────────┬─────────────────────────┐
        │ ARCHIVO  │ Trab.A │ Trab.B │ Cub │                   │
        │ lám.01   │        │        │ 1-4 │   SALA DE         │
 z=14   ├──────────┴────────┴────────┴─────┤   CÓMPUTO         │
        │        L E C T U R A             │   lám.03          │
 z=6    ├───┬──────────────────────────────┴───────────────────┤
        │ H │  ░░ ░░ ░░ ░░ ░░ ░░ │nave│ ░░ ░░ ░░ ░░ ░░ ░░      │
        │ E │                    │ cen│                        │
        │ M │ ─ ─ ─ cruce z = -5 .. -2 ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─   │
        │lám│  ░░ ░░ ░░ ░░ ░░ ░░ │tral│ ░░ ░░ ░░ ░░ ░░ ░░      │
        │02 │        A C E R V O (12 hileras N–S)              │
 z=-14  ├───┴──────────────────────────────────────────────────┤
        │ casill. │  RECEPCIÓN  │      SALITA (bancas)         │
 z=-22  └──[servicio x=-8]──────────────[el jugador entra x=8]──┘
```

### Las nueve zonas

| Zona | Dónde | Qué lleva |
| --- | --- | --- |
| Vestíbulo | z −22 … −14 | el jugador entra en `(8, 0.12, −20)`; la puerta de servicio está en `x = −8` |
| Recepción | x −14 … −3 | 7 `Mostrador` en L, un `Equipo` |
| Salita | x 8 … 18 | 3 `Bench` del pasillo y una mesa baja |
| Acervo | z −14 … 6, x −24 … 30 | **12 hileras N–S**, 6 por bloque |
| Hemeroteca | x −30 … −24 | franja del muro oeste · **lám.02** |
| Lectura | z 6 … 14, x −30 … 6 | 6 mesas largas con 4 `SillaPaleta` cada una |
| Salas de trabajo A y B | z 14 … 22, x −20 … 0 | mesa y 6 `SillaOficina`, cerradas |
| Cubículos 1–4 | z 14 … 22, x 0 … 6 | escritorio y silla, una sola salida |
| Sala de cómputo | z 6 … 22, x 6 … 30 | 24 puestos · **lám.03** · dos accesos |
| Archivo | z 14 … 22, x −30 … −20 | estantería compacta · **lám.01** |

### El acervo

- Hileras **norte–sur**, no este–oeste: los pasillos corren a lo largo de z, así que metido en uno
  ves hasta el fondo pero no ves nada a los lados.
- **12 hileras** de `AulasUTEZ/Estante.prefab`. Paso de **3.1 m**: 0.9 de fondo + **2.2 de pasillo**.
- Nave central de 10 m (`x = −5 … 5`), con `PilarVino` cada 4.5 m.
- Cada hilera está **partida** por el cruce en `z = −5 … −2`. Es deliberado: sin ese corte, meterse
  a un pasillo con el Velador en la boca es muerte segura y el nivel se vuelve injusto.
- Estantes a **1.95 m**: por encima de la vista, cortan la línea de vista de verdad.
- **Con libros desde el 2026-12-03** (§7): y no solo se ven, también es lo que hace que corten la
  vista de verdad, porque el estante por sí solo dejaba pasar el rayo entre tabla y tabla.

### Las 3 lámparas

En triángulo amplio con la salida al centro-sur: **archivo (NO)**, **hemeroteca (O)** y
**sala de cómputo (NE)**. Las tres obligan a cruzar el acervo, y como cada una encendida le da al
Velador una zona más donde rondar, la vuelta se va cerrando sin importar el orden.

### Los casilleros

**9**, y cuatro de ellos **dentro de las salas cerradas** (archivo, trabajo A, trabajo B y cómputo).
Sin eso, entrar por la lámpara del archivo o la de cómputo con el Velador cerca no tiene salida.

### La luz

Lo que hacía que la primera versión se jugara sin linterna **no eran las luces**: era que la escena
hereda de `Level_01` el `Global Volume` con `SampleSceneProfile`, el perfil de la plantilla de
Unity, cuyo Tonemapping levanta los negros. `LimpiarEscenaBase` borra la raíz `Terror` (la capa de
`Dev_TemaTerror`), así que el nivel se quedaba sin grade propio.

| | |
| --- | --- |
| Posproceso | `Art/Terror/Volumen_Biblioteca.asset` — exposición **−0.45 EV**, contraste 26, viñeta 0.45 |
| Directional | **apagada**: en un interior de noche no pinta nada y era lo que dibujaba la silueta de cada estante desde la puerta |
| `Luces_Tenues` | 6 puntos a `0.1`, rango 5, **solo** sobre vestíbulo, nave y lectura |
| Luna | 12 ventanas (`WallWin`) con su haz azulado por dentro + 4 claraboyas sobre la nave |
| Niebla | exp² a `0.028` |
| Con sombra | **4** de 24 luces: más que eso y URP avisa por el atlas |

El acervo, la hemeroteca y las salas cerradas **no llevan ninguna luz de sala**: ahí es donde hay
que encender la linterna, y encenderla es lo que trae al Velador.

**La linterna de este nivel va subida**: `onIntensity 5.5`, `range 30`, `spotAngle 74` (de serie
2.2 / 18 / 55). Se aplica con `SerializedObject` **sobre la instancia del Player de esta escena**
(`Dev_SetupBiblioteca.AjustarLinterna`): no se toca el prefab ni el script, así que los otros
niveles no cambian.

### El kit, no cajas de colores

| Elemento | Qué se usa |
| --- | --- |
| Piso | `Mat_UTEZ_FloorTile`, la loseta cada 0.5 m |
| Techo | `Mat_UTEZ_CeilingTile` |
| Muros | `AulasUTEZ/Wall` y `WallWin`, en paneles de 2 m (104 en el perímetro, 79 interiores) |
| Estantes | `AulasUTEZ/Estante` |
| Mobiliario | `Mesa`, `PC`, `Equipo`, `SillaOficina`, `SillaPaleta`, `MamparaMesa`, `Mostrador`, `Locker`, `PilarVino`, `Claraboya`, `LampOff` |
| Props | `Props/Teclado`, `Props/Libro`, `PasilloUTEZ/Bench`, `ExitSign`, `Extinguisher` |

Los materiales de suelo, techo y muro del nivel son **copias** de los del campus con la repetición
ajustada al tamaño de la sala; embaldosar 60 × 44 con el prefab de loseta serían ~10 000 objetos.

## 3. Qué se escribió

### Scripts nuevos

| Archivo | Qué hace |
| --- | --- |
| [`Enemy/Velador.cs`](../../TurnoNocturnoUTEZ/Assets/_Project/Scripts/Enemy/Velador.cs) | El monstruo: ronda, se lanza a la luz, memoria, atrapada |
| [`World/LamparaEmergencia.cs`](../../TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/LamparaEmergencia.cs) | La misión: `IInteractable`, contadores, quita la reja |
| [`Editor/Dev_SetupBiblioteca.cs`](../../TurnoNocturnoUTEZ/Assets/_Project/Scripts/Editor/Dev_SetupBiblioteca.cs) | Genera la escena entera; se puede volver a correr |

### Scripts que se modificaron

| Archivo | Cambio |
| --- | --- |
| `Systems/Campana.cs` | la entrada `biblioteca` en `Edificios` + el `case` en `SalidaLista` |
| `World/BuildingPortalDoor.cs` | **arreglo E2**: la salida de un edificio pide su condición |
| `World/ElectricalPanel.cs` | "los cuatro edificios" → `{Campana.Total}` |
| `World/TableroEvacuacion.cs` | igual, dos cadenas |
| `UI/Prologo.cs` | la lista de edificios se arma de `Campana.Edificios` + 2 páginas del nivel |
| `UI/TemaUI.cs` | `NombreNivel` → "Biblioteca — El Velador" |
| `Systems/GuiaNivel.cs` | el objetivo, el destino del mapa y las pistas del nivel |
| `Editor/Dev_Explanada.cs` | `Portal_Biblioteca` + se salta las escenas que aún no existen |

**No se tocó:** `SaveSystem`, `RunProgress`, `LevelBootstrap`, `MapaNivel`, `PlanoNivel`,
`PauseMenuController` (salvo un comentario), `EnemyBrain`, `DifficultyDirector`, `Inventory`,
`PlayerMotor`, `MisionAuditorio`, `PoolValve`, ni ninguna escena de otro compañero.

**`FlashlightController` tampoco se toca como script ni como prefab.** El nivel sube la linterna
escribiendo `onIntensity`, `range` y `spotAngle` en la **instancia del Player de esta escena**, con
`SerializedObject`. Cada nivel tiene su propia copia del Player, así que Docencia 4, el Auditorio,
las Poolrooms y el CEDIM siguen con 2.2 / 18 / 55.

### Decisiones de implementación que conviene conocer

**El Velador no es un `EnemyBrain`, a propósito.** `DifficultyDirector.ApplyToEnemies` sobreescribe
visión, oído, las cuatro velocidades y `catchDistance` de **todos** los `EnemyBrain` de la escena
con el perfil compartido (E8 de la auditoría 37). Un monstruo con reglas propias no puede ser uno
de ellos. Es la misma decisión que tomaron el Vigilante, el Operador y la Araña.

Consecuencia: igual que esos tres, el Velador **no** engancha con `Avistamiento` (el susto y el
titubeo de la linterna), `LamparaTerror` (las lámparas que se vuelven locas) ni la música de
persecución de `SonidosJuego`, porque los tres buscan `EnemyBrain`. El Velador trae sus propios
pasos, gruñidos y grito, sacados del mismo `BancoSonidos`.

**El modelo es el `Monstruo.prefab` del Espectro.** `CriaturaProcedural` se anima sola leyendo
cuánto se movió el transform y aguanta el campo `cerebro` vacío (lo comprueba en las cuatro líneas
donde lo usa). No hay que correr `Tools → TurnoNocturno → Monstruo → 2`: ese paso recorre
`Level_01/02/03` buscando `EnemyBrain` y sobreescribiría los visuales de los otros niveles.

**Los contadores se cuentan, no se suman.** `LamparaEmergencia.Recontar()` vuelve a leer la escena
en cada `Start` y en cada interacción. `PoolValve` y `MisionAuditorio` suman en `Start` y resetean
en `Awake`, y eso se desincroniza si un objeto entra en escena más tarde (E3) o si Unity reutiliza
el handle de la escena al recargarla (E6). Aquí es imposible que el total mienta.

**La reja es hija del portal.** El `Interactor` hace `GetComponentInParent<IInteractable>()` sobre
lo que golpea el rayo: colgada del portal, mirar la reja muestra el aviso de la puerta ("El archivo
sigue a oscuras: enciende las lámparas…"). Colgada de otro padre, el jugador se quedaría mirando
una reja sin ninguna explicación.

**La puerta pide la condición dos veces, y está bien.** La reja la bloquea físicamente, y además
`BuildingPortalDoor` pregunta `Campana.SalidaLista` (el arreglo E2). Si alguien mueve o borra la
reja, el edificio sigue sin poder darse por evacuado antes de tiempo.

---

## 4. Cómo armarlo en Unity

Nada de esto se puede hacer desde fuera del editor: el paso 1 crea la escena y hornea el NavMesh.

```
1. Tools → TurnoNocturno → Biblioteca → 1 - Construir el nivel (todo)
2. Tools → TurnoNocturno → Biblioteca → 2 - Conectar la puerta en la explanada
```

El paso 1 copia `Level_01.unity` (para heredar jugador, HUD, audio, pausa y guardado), borra
Docencia 4, construye la Biblioteca, coloca el Velador, hornea el NavMesh con el techo y la reja
desactivados, apaga el occlusion culling heredado y registra la escena en Build Settings.

El paso 2 llama a `Dev_Explanada.Armar()`, que clona la puerta de Docencia 3 en la malla del este
(**z = 40**) con su letrero, su luz y su cierre por corriente, y le crea el punto de llegada sobre
el NavMesh.

**Por qué z = 40.** Primero fue 66, siguiendo el hueco después de las Poolrooms (46, 56, 66). El
NavMesh llegaba, pero salías del edificio a 45 m del tablero y de la puerta de Docencia 3, en la
esquina norte y a oscuras: parecía un error del juego. La malla del este **arranca en z = 39** (al
sur de eso no hay reja, y en 37–38 estorba `Gem_Cuerpo`), así que 40 es lo más cerca que se puede
poner sin tocar la geometría de la explanada. La fila queda, de sur a norte: Docencia 3 (21.6),
CEDIM (28), **Biblioteca (40)**, Auditorio (46), Poolrooms (56). De la llegada al tablero hay
**16 m** caminando.

### Lo que hay que revisar en la consola después

| Mensaje | Qué significa |
| --- | --- |
| `AVISO: sin NavMesh frente a Portal_Biblioteca` | la z cae fuera del andador: ajústala en `Dev_Explanada.Nuevas`. Si no, al volver del edificio el jugador aparece en el inicio del nivel y no frente a su puerta |
| `[Velador] Estaba fuera del NavMesh: lo pego a …` | se corrigió solo, no pasa nada |
| `[Velador] No hay NavMesh cerca` | el horneado falló: el monstruo no se va a mover |
| `No existe …/Monstruo.prefab` | corre `Tools → TurnoNocturno → Monstruo → 1` |
| `La copia no trae LevelBootstrap` | la copia de `Level_01` salió mal: repite el paso 1 |

### El riesgo del paso 2

`Dev_Explanada.Armar()` **guarda `Level_03.unity`**, que está en binario (E14 de la auditoría 37):
no se puede fusionar en git. Que nadie más esté editando la explanada en ese momento.

---

## 5. Cómo probarlo

`TurnoNocturnoUTEZ.exe -nivel Level_Biblioteca -intro`

1. Sale la introducción con las dos páginas de la mecánica, el objetivo aparece arriba a la
   izquierda y **M** abre el mapa con la planta dibujada (`PlanoNivel` lo saca del NavMesh).
2. El Velador patrulla. Si no se mueve, mira la consola.
3. **Linterna apagada**, acércate hasta pegarte a él: **no debe reaccionar**.
4. **Enciende la linterna** apuntando a cualquier lado, a unos 15 m: debe venir, con un grito, y la
   primera vez sale el aviso *"Algo vino hacia la luz…"*.
5. **Apágala**: debe seguir ~2.6 s hacia donde estabas, merodear un rato y volver a rondar.
6. Métete a un casillero **con la linterna encendida**: no debe encontrarte.
7. Ve a la puerta de servicio con 0/3 lámparas: el aviso debe decir qué falta (mirando la reja
   también). Enciende las 3 **sin salirte de delante de la puerta** y comprueba que la reja
   desaparece y la puerta ya deja salir.
8. Al salir: tarjeta "EDIFICIO EVACUADO · n DE 5" y vuelves a la explanada **frente a su puerta**,
   en `(20.6, −0.5, 40)`, con el tablero a 16 m.

Partida completa desde el menú (lo que de verdad hay que probar antes de entregar):

9. Nivel 1 → nivel 2 → explanada. La Biblioteca debe salir en el tablero como **CERRADO** con
   "Evacúa el Auditorio para abrir la Biblioteca", y abrirse al evacuar el Auditorio.
10. El portón debe pedir **5** edificios, y el texto decir "los 5 edificios", no "los cuatro".
11. Guardar en la Biblioteca, salir al menú, Continuar: apareces donde guardaste con tu inventario.
    **Las 3 lámparas se reinician** (E5 de la auditoría 37: el checkpoint no guarda el progreso
    dentro de un edificio; pasa igual en el Auditorio y las Poolrooms).

---

## 6. Qué falta y qué hay que ajustar jugando

### Lo que sí está comprobado

Corriendo el paso 1 desde el editor, sin errores de consola:

| | |
| --- | --- |
| NavMesh | 1690 triángulos |
| Lámparas | **3/3** alcanzables desde el inicio, con `PathComplete` |
| Rondas de los Veladores | **17/17**, **8/8** y **10/10** waypoints alcanzables (2026-12-03) |
| Libros | 392 caras de estante llenas de 238 estantes, 413 objetos |
| Casilleros | **9/9** sobre NavMesh |
| Linterna | 5.5 / 30 m / 74° en la instancia de esta escena |
| Luces | 24 encendidas, 4 con sombra |

Y tras el paso 2: `Portal_Biblioteca` en `(22.8, 0.5, 40)`, su llegada sobre NavMesh y 16 m
caminando hasta el tablero.

### Lo que no

**El brillo final no está validado desde el editor.** `Camera.Render()` no renderiza las luces
spot que se crean en el mismo frame, así que las capturas hechas por script salen negras aunque la
escena no lo esté: para juzgar la luz **hay que entrar en Play**.

| # | Qué | Dónde |
| --- | --- | --- |
| 1 | **El primer sitio donde tocar el brillo ya no son las luces, es el grade.** Subir o bajar `postExposure` (hoy `−0.45`) antes que nada | `Volumen_Biblioteca.asset` / `Dev_SetupBiblioteca.AjustarPostproceso` |
| 2 | Si aun así se juega sin linterna, bajar `Luces_Tenues` (hoy `0.1`) o quitar focos de luna | `Dev_SetupBiblioteca` |
| 3 | `alcanceLuz = 24` y `velocidadAtraido = 4.15`: si no da tiempo a reaccionar, baja la velocidad antes que el alcance (el alcance es lo que hace legible la regla) | Inspector del Velador |
| 4 | ~~`CriaturaProcedural.LateUpdate` lanza `NullReferenceException` cada frame~~ **No reproduce** (2026-12-03): con los tres Veladores en Play, 0 errores en consola. Si vuelve a salir, el `_bloque` nulo de la línea 392 significa que el `Awake` se rompió antes de acabar | `Enemy/CriaturaProcedural.cs:392` |
| 5 | La escena sigue en **binario** (salió así por copiarse de `Level_01`). Conviene pasarla a texto mientras nadie más la ha tocado (E14 de la auditoría 37) | — |
| 6 | ~~Libros, letrero y props sueltos~~ **Hecho** (§7): estantes llenos, letrero de BIBLIOTECA y de zona, 5 carritos, 10 sillas fuera de sitio y 71 libros por el piso | `Dev_SetupBiblioteca` |
| 7 | El nivel no tiene `SealedLockerDirector` a propósito (a los Veladores les dan igual los casilleros). Si alguna vez entra un `EnemyBrain` aquí, hay que agregarlo | — |
| 9 | **El reparto de los tres hay que sentirlo jugando** (§7): si agobia, lo primero que hay que tocar es el `alcance` de los dos nuevos (hoy 18 m), no su velocidad | `Dev_SetupBiblioteca.Veladores` |
| 8 | Si la campaña queda demasiado larga para la demostración, está la variante de §2.7 de la auditoría 37: un campo `obligatorio` en `Campana.Edificio` deja la Biblioteca como edificio extra y el portón sigue pidiendo 4 | `Systems/Campana.cs` |

---

## 7. Los libros y los tres Veladores (2026-12-03)

### Los estantes ya no están vacíos

El `Estante.prefab` del kit es una rejilla abierta: cuatro postes de 3 cm y cuatro tablas. Con 238
estantes a la vista, que estuvieran vacíos era lo primero que se notaba al entrar.

El asset de libros y cómo está hecho están en [`39-asset-de-libros.md`](39-asset-de-libros.md); se
genera con `Tools → TurnoNocturno → Props → 1`. Aquí los pone
`Dev_SetupBiblioteca.LlenarEstantes`, que corre dentro del paso 1 de siempre:

| | |
| --- | --- |
| Caras llenas | **392** de 238 estantes · **413 objetos** en total |
| Qué se salta | **7 caras** contra un muro o contra otro estante (un rayo de 40 cm lo decide) y **77** dejadas vacías a propósito, una de cada seis |
| Coste | una llamada de dibujo por cara (un solo material), ~500 triángulos cada una, **sin sombras** |
| NavMesh | **los libros no lo tocan**: sigue en 1690 triángulos, y los 13 destinos del nivel (3 lámparas, la salida y los 9 casilleros) siguen siendo alcanzables desde el inicio. Con los carritos del desorden queda en **1774** |

**Y además cierran las hileras.** El collider de los libros tapa el hueco de 48 cm entre tabla y
tabla por el que se colaba el rayo del Velador. "Las filas de estanterías cortan la línea de vista"
(§1) ahora es verdad del todo.

### Tres Veladores, uno por zona

Con uno solo, un edificio de 60 × 44 m se recorría demasiado tranquilo. Ahora son tres, definidos
en `Dev_SetupBiblioteca.Veladores`:

| Monstruo | Su zona | Ronda | Alcance de la luz | Arranca |
| --- | --- | --- | --- | --- |
| `El_Velador` | acervo, hemeroteca y nave — 32 m alrededor de (0, −4) | 17 puntos | 24 m | 9 s |
| `El_Velador_Norte` | lectura, salas de trabajo, cubículos y archivo — 20 m alrededor de (−13, 13) | 8 puntos | 18 m | 15 s |
| `El_Velador_Este` | cómputo, nave este y la boca del vestíbulo — 24 m alrededor de (17, 2) | 10 puntos | 18 m | 20 s |

Los puntos de ronda van por el centro de los pasillos del acervo (x = ±7.6, ±10.7, ±13.8, ±16.9,
±20.0, ±23.1), por la nave (x = −5…5) y por el cruce (z = −5…−2). El paso 1 los comprueba y lo dice
en la consola: `El_Velador: 17/17 puntos de ronda alcanzables`.

**Tres no son tres veces más difícil, y eso es a propósito.** El Velador corre a 4.15 m/s, más de
lo que corre el jugador sin estamina: tres persiguiendo a la vez convertirían encender la linterna
en medio del acervo en muerte segura, y el nivel dejaría de tener lectura. Así que `Velador.cs`
reparte el papel (ver el bloque "los tres a la vez"):

- **solo uno persigue a la vez.** El primero que ve la luz se queda el turno;
- **los otros dos sí reaccionan,** pero en `Perdiendo`: van hacia donde vieron la luz a 2.6 m/s. Te
  cierran la salida en vez de alcanzarte, que es lo que hace que tres den miedo y uno no;
- **cada uno vuelve a su zona** cuando te pierde (`zonaRadio`), y solo se desvía a una lámpara
  encendida si esa lámpara cae dentro de su zona. Sin eso los tres acabarían amontonados donde se
  vio la última luz y el resto del edificio se quedaría vacío;
- **el aviso de "Algo vino hacia la luz…" sale una sola vez** entre los tres, no una por monstruo;
- arrancan **escalonados** (9, 15 y 20 s) y con prioridades de esquiva distintas, para que no se
  traben si se cruzan en un pasillo.

### Lo comprobado en Play (2026-12-03)

Entrando en Play en `Level_Biblioteca`, **0 errores y 0 avisos** en consola, y:

```
[Velador] El_Velador listo: 17 puntos de ronda, zona 32 m alrededor de (0, -4), luz a 24 m, arranca en 9 s.
[Velador] El_Velador_Norte listo: 8 puntos de ronda, zona 20 m alrededor de (-13, 13), luz a 18 m, arranca en 15 s.
[Velador] El_Velador_Este listo: 10 puntos de ronda, zona 24 m alrededor de (17, 2), luz a 18 m, arranca en 20 s.
[Velador] El_Velador empieza a rondar hacia (0.00, 0.00, -12.00).        ← a los 9 s
[Velador] El_Velador_Norte empieza a rondar hacia (-24.00, 0.00, 8.50).  ← a los 15 s
[Velador] El_Velador_Este empieza a rondar hacia (12.00, 0.00, 11.00).   ← a los 20 s
```

**Lo que no está comprobado** y hay que jugar: si tres agobian o si el reparto se nota, y si los
dos nuevos se cruzan demasiado por el acervo. El primer número que hay que tocar es su `alcance`
(18 m), no su velocidad: el alcance es lo que hace legible la regla.

### El desorden y los letreros

Lo que hace que parezca una biblioteca abandonada a media noche y no un render. Lo pone
`Dev_SetupBiblioteca.ConstruirDesorden`, con un `System.Random` de **semilla fija**: volver a
generar el nivel da exactamente el mismo desorden, que si no, cada build se ve distinta.

| Qué | Cuánto | Dónde |
| --- | --- | --- |
| Carritos de devolución | **5** (3 con libros encima) | nave central ×2, lectura, vestíbulo, hemeroteca |
| Sillas fuera de sitio | **10**, 3 de ellas **volcadas** | lectura, salas, vestíbulo y cómputo |
| Libros por el piso | **71** — sueltos en los 12 pasillos del acervo y 8 montones mal apilados | todo el nivel |
| Papeles y tazas | 9 papeles, una taza en la recepción y una rota en el piso | recepción y pasos |

**Lo delicado aquí es qué lleva collider.**

- **Los carritos sí**, uno solo en la raíz: son estorbos de verdad. Por eso van **siempre en sitio
  ancho** (la nave de 10 m, el vestíbulo, lectura) y **nunca en un pasillo del acervo**, que mide
  2.2 m y se cerraría.
- **Lo del suelo no** (libros, papeles, tazas): sin collider no carva el NavMesh, no te frena al
  caminar y, sobre todo, **no se mete en el rayo de visión del Velador**. Es pintura.

Para que no se vuelva a colar un carrito donde no debe, el paso 1 ahora termina con
`ComprobarDestinos()`: desde donde arranca el jugador, comprueba que se llega a las 3 lámparas, a
la salida y a los 9 casilleros, y lo dice en la consola —
`[Biblioteca] 13/13 destinos alcanzables desde el inicio`. Si algún día sale un error ahí, lo
primero que hay que mirar es si un carrito nuevo cerró un paso.

**Los letreros.** El grande de `BIBLIOTECA` va en el muro de la recepción mirando al sur, que es
por donde entra el jugador, y hay cuatro de zona (`HEMEROTECA`, `LECTURA`, `SALA DE CÓMPUTO`,
`ARCHIVO`) puestos **para quien llega**: se leen cruzando el acervo, que es como se busca cada
lámpara. Usan la fuente fuerte del tema, igual que el letrero de `SERVICIO` de la puerta.

> **Ojo con la orientación.** Un `TextMesh` se lee de frente desde su **−z local**: un letrero que
> se lee caminando hacia el norte va con **yaw 0**, y uno que se lee caminando hacia el sur con
> **yaw 180**. Al revés sale **en espejo**, y así salieron los cinco la primera vez. El de
> `SERVICIO` ya estaba bien (se lee desde dentro del vestíbulo, mirando al sur).
