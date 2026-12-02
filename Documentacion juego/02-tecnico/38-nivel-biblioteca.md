# Biblioteca UTEZ — el Velador (2026-12-02)

El 5.º edificio de la campaña. Plan y auditoría previa en
[`37-auditoria-logica-y-nuevo-edificio.md`](37-auditoria-logica-y-nuevo-edificio.md).

| | |
| --- | --- |
| Escena | `Level_Biblioteca` |
| `id` de campaña | `biblioteca` (**no cambiar**: va en las partidas guardadas) |
| Se abre | al evacuar el Auditorio |
| Monstruo | el **Velador** — le atrae la luz |
| Misión | encender las **3 lámparas de emergencia** del archivo |
| Salida | la puerta de servicio del vestíbulo, detrás de una reja |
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

34 × 26 m, 4 m de alto. Tres corredores de norte a sur (el central y los dos laterales) y tres
filas de estanterías que los cortan en celdas.

```
       x=-17                    x=0                     x=17
  z=13  ┌────────────────────────────────────────────────┐
        │  lám.01         A R C H I V O        lám.03    │   lám.02 al fondo (0, 12)
        │        ▄▄▄▄   ▄▄▄▄          ▄▄▄▄   ▄▄▄▄        │   armarios (z = 8.2)
  z=6   │ ┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄ │
        │      ███████  │       │  ███████               │   fila z = 4
        │      ███████  │pasillo│  ███████               │   fila z = 1.5
  z=-1  │      ███████  │central│  ███████               │   fila z = -1
        │ ┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄ │
        │   ▭▭▭      ▭▭▭      ▭▭▭    S A L A             │   mesas (z = -3.5 y -6.5)
  z=-8  │   ▭▭▭      ▭▭▭      ▭▭▭    D E   L E C T U R A │
        │ ┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄ │
  z=-13 └──[servicio]──── V E S T Í B U L O ──[mostrador]┘   el jugador entra aquí (3, -11.2)
```

- **Pasillo central:** x de −3.5 a 3.5. **Laterales:** 6 m a cada lado (x < −11 y x > 11).
- **Casilleros:** 5, en los corredores laterales y el vestíbulo.
- **Lámparas:** de pie, la cabeza a 1.38 m (se alcanzan de frente, sin mirar al techo).
- **Reja de servicio:** tapa la puerta hasta que las 3 están encendidas.

---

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
`FlashlightController`, `PlayerMotor`, `MisionAuditorio`, `PoolValve`, ni ninguna escena de otro
compañero.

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
(z = 66) con su letrero, su luz y su cierre por corriente, y le crea el punto de llegada sobre el
NavMesh.

### Lo que hay que revisar en la consola después

| Mensaje | Qué significa |
| --- | --- |
| `AVISO: sin NavMesh frente a Portal_Biblioteca` | la z = 66 cae fuera del andador: ajústala en `Dev_Explanada.Nuevas`. Si no, al volver del edificio el jugador aparece en el inicio del nivel y no frente a su puerta |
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
8. Al salir: tarjeta "EDIFICIO EVACUADO · n DE 5" y vuelves a la explanada **frente a su puerta**.

Partida completa desde el menú (lo que de verdad hay que probar antes de entregar):

9. Nivel 1 → nivel 2 → explanada. La Biblioteca debe salir en el tablero como **CERRADO** con
   "Evacúa el Auditorio para abrir la Biblioteca", y abrirse al evacuar el Auditorio.
10. El portón debe pedir **5** edificios, y el texto decir "los 5 edificios", no "los cuatro".
11. Guardar en la Biblioteca, salir al menú, Continuar: apareces donde guardaste con tu inventario.
    **Las 3 lámparas se reinician** (E5 de la auditoría 37: el checkpoint no guarda el progreso
    dentro de un edificio; pasa igual en el Auditorio y las Poolrooms).

---

## 6. Qué falta y qué hay que ajustar jugando

Esto está sin probar en el editor: se escribió sin Unity abierto. Los scripts están revisados y
sin errores de sintaxis, pero **nada de esto se ha jugado todavía**.

| # | Qué | Dónde |
| --- | --- | --- |
| 1 | **El número a ajustar primero: la luz ambiente.** `Luces_Tenues` está a `intensity = 0.32`. Si se puede jugar el nivel entero sin encender la linterna, la mecánica no existe: bájala. Si no se ve nada y es frustrante, súbela | `Dev_SetupBiblioteca.LuzTenue` |
| 2 | `alcanceLuz = 24` y `velocidadAtraido = 4.15`: si no da tiempo a reaccionar, baja la velocidad antes que el alcance (el alcance es lo que hace legible la regla) | Inspector del Velador |
| 3 | La `z = 66` de la puerta en la explanada está elegida siguiendo el hueco de las otras dos (46 y 56), **sin ver la escena**. Verificar | `Dev_Explanada.Nuevas` |
| 4 | Arte: todo es geometría de cajas, como el Auditorio en su primera versión. Texturas, props y un letrero de "BIBLIOTECA" en la fachada | `Dev_SetupBiblioteca` |
| 5 | El nivel no tiene `SealedLockerDirector` a propósito (al Velador le dan igual los casilleros). Si alguna vez entra un `EnemyBrain` aquí, hay que agregarlo | — |
| 6 | Si la campaña queda demasiado larga para la demostración, está la variante de §2.7 de la auditoría 37: un campo `obligatorio` en `Campana.Edificio` deja la Biblioteca como edificio extra y el portón sigue pidiendo 4 | `Systems/Campana.cs` |
