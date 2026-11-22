# Nivel 3 — El estacionamiento (2026-11-21, fase 7.7)

Level_03 deja de ser el bloque gris de la fase 5. Ahora es **el exterior de Docencia 4 de
noche**, con el mismo origen que el interior: el acceso principal del nivel 2 da justo al apron
del exterior.

## Cómo se juega

1. **Empiezas en el apron del acceso principal**, donde acabó el nivel 2, con el fusible en el
   inventario.
2. **El andador** corre entre Docencia 4 y su edificio gemelo. Al final, una **escalera** baja al
   estacionamiento. Por el andén y la **rampa** también se llega, y las dos rutas forman una vuelta
   para perder al monstruo.
3. **El portón** corredizo está al norte, sobre la vialidad, en la línea de la cerca. No tiene
   corriente: "El tablero del portón está en la esquina noreste del estacionamiento".
4. **El gabinete eléctrico** de la esquina noreste tiene un **LED rojo que parpadea**, y se ve
   desde el otro lado del estacionamiento. Ahí se pone el fusible.
5. **Al poner el fusible:**
   - Las 4 farolas del estacionamiento prenden una por una, parpadeando como lámparas de vapor.
   - La **baliza ámbar** del portón gira y el LED se queda verde.
   - El portón abre en unos 13 s. **El motor hace ruido cada 1.5 s** (radio 14 m) y el monstruo
     lo oye.
6. **Se gana al cruzar el portón.** Tocar la hoja mientras abre ya no gana: dice "Cruza el portón
   para salir".

- Monstruo en **difícil**, con una ronda de 12 puntos: andador, andén, rampa, estacionamiento,
  vialidad, portón y gabinete.
- **Cobertura:** 10 coches (sedanes, camionetas y una pick-up) en los cajones, en el pasillo y en
  la vialidad.
- **Escondites:** dos contenedores de basura con la tapa entreabierta. Desde dentro se ve por la
  rendija y el monstruo los revisa como a los casilleros.
- **Objetos:**
  - Batería junto al contenedor oeste.
  - Lata en el andén, piedra en el andador.
  - Ladrillo junto a las barreras, llave inglesa junto a la pick-up y engrane junto al motor del
    portón.
- **Fusible de repuesto** en el apron (`SoloSiFalta`). Solo aparece si no traes el del nivel 2,
  para probar el nivel suelto desde el editor o con `-nivel Level_03`.

## Cómo se rehace

```
Blender (sin interfaz, desde 05-arte/blender):
  blender -b TN_UTEZ_Docencia4_Exterior.blend --python exterior/02_nivel3_piezas.py
  blender -b TN_UTEZ_Docencia4_Exterior.blend --python exterior/03_exportar_unity.py
Unity:
  Tools → TurnoNocturno → Nivel 3 → 1 - Crear Nivel 3 Exterior (estacionamiento y portón)
```

El menú de Unity se puede volver a correr: borra lo que creó y lo rehace. Lee todo del JSON que
escribe Blender: materiales, luces, coches, contenedores, portón y gabinete.

### Blender: `02_nivel3_piezas.py` (guarda el .blend; respaldo en `_respaldos/`)

**Arreglos del modelo.** Se aplican una vez y quedan marcados en la escena:

| Qué estaba mal | Arreglo |
| --- | --- |
| La malla del estacionamiento (`Malla_0..17`) estaba girada 90°: cada tramo de canto, como peine | Se giraron |
| El apron estaba 2 mm sobre el andador y parpadeaba en Unity | Subió a 4.5 cm |
| La vialidad y el terreno bajo acababan en z = 70/76: al norte del portón no había nada | Se alargaron a z = 130 |
| El andador acababa en el muro de contención, 0.75 m arriba del estacionamiento, detrás de tres topiarios. El muro de piedra llegaba hasta el muro, así que del andador no se podía bajar ni ir al andén | **Escalera** en lugar del topiario de en medio. Se cortaron el muro de contención y el terreno (que era un solo cuadro de 104 m y tapaba la escalera), y se acortó el muro de piedra |
| Los topiarios del andén medían 1.8 m, lo mismo que el andén, y lo tapaban entero. Uno estaba encima de la entrada de la rampa | Se quitaron los dos de la rampa |

**Piezas nuevas** (colección `Nivel3`):
- El portón: hoja aparte (`N3_PortonHoja`), postes vino, riel, motor y baliza.
- La cerca perimetral: lado este, lado oeste de la vialidad, el cierre del andén y el de la
  esquina del edificio gemelo.
- Barreras de concreto donde la vialidad choca con el talud.
- 10 coches y 2 contenedores, hechos por script.
- El letrero de peligro del gabinete.

### Blender: `03_exportar_unity.py` (no guarda)

Aquí casi todo es único y grande (un terreno de 104 m, fachadas de 55 m). Un atlas por pieza,
como en las salas, se vería borroso de cerca. Por eso:
- **Los materiales lisos** pasan al JSON tal cual: color, rugosidad, metal y emisión.
- **Los 9 procedurales** (beige, vino, concreto, pasto, piedra, follaje, bugambilia, flor y
  palma) se hornean **una vez** en un mosaico de 2 o 4 m (color, normal y suavidad). Luego se
  vuelven repetibles sin costura.
- **Cada pieza lleva UV de caja en coordenadas de mundo**, así el detalle es el mismo en una
  banca que en el terreno.

Salidas:
- `Art/Models/ExteriorUTEZ/D4_Exterior.fbx` (308 piezas)
- `D4_PortonHoja.fbx`
- `D4_Exterior.json`
- `Art/Textures/ExteriorUTEZ/D4T_*.png`

### Unity: `Dev_Nivel3Exterior`

- **Materiales URP** en `Materials/ExteriorUTEZ`, reasignados por nombre en el importador
  (`AddRemap`). `Dev_PasilloUTEZ_Importer` ya cubre las carpetas del exterior: mosaicos en
  *Repeat*, materiales por nombre y sin UV2.
- **Alineado automático:** se prueba el giro (0/90/180/270°) que lleva el gabinete y un poste del
  portón a donde dice el JSON. Salió **180° y (10.3255, 0, 20) con error 0.000 m**, lo mismo que
  dice `exterior/LEEME.md`.
- **Colisiones y estáticos:**
  - `MeshCollider` en todo menos marcas del piso, letreros y contenedores. Los contenedores llevan
    la caja de su escondite.
  - Todo es estático para batching.
  - Los pisos no proyectan sombra.
- **Noche:**
  - Luna (0.24, con sombra) que viene del norte y se ve sobre el portón.
  - Cielo panorámico generado con 5 000 estrellas y la luna con halo
    (`Textures/Cielo/D4_CieloNoche.png`).
  - Ambiente trilight azul.
  - Niebla lineal (exp² 0.028) y la volumétrica del tema de terror, más larga y pegada al piso
    (`Art/Terror/Volumen_Exterior.asset`).
- **Luces:**
  - Las farolas de globo del andador llevan `LamparaTerror` (una parpadea y una se muere).
  - Las 4 del estacionamiento (focos de sodio) están apagadas hasta el fusible.
  - Dos reflectores de fachada junto al acceso (uno falla), la baliza y el LED del gabinete.
- **NavMesh:** solo el volumen jugable, con voxel 0.15 y radio 0.30. Hay camino completo del apron
  al estacionamiento, al gabinete y al portón.

### Cambios de código

| Archivo | Qué |
| --- | --- |
| `World/EnergiaExterior.cs` (nuevo) | Al volver la corriente prende las farolas del estacionamiento (arranque con destellos), gira la baliza y cambia el LED de rojo que parpadea a verde |
| `World/SoloSiFalta.cs` (nuevo) | Quita el objeto si el jugador ya trae `itemId` (el fusible de repuesto) |
| `Terror/LamparaTerror.cs` | `alAireLibre`: afuera no hay pisos y cuenta la distancia en planta. El brillo se lee del material con emisión, porque en una farola el primero es el poste |
| `World/ElectricalPanel.cs` | Avisos en pantalla sin fusible y al encender (antes solo iban a la consola) |
| `World/ExitGate.cs` | Ruido del motor mientras abre. Aviso sin corriente. Con `mensajeAbriendo`, tocar la hoja ya no gana: se gana cruzando |

## Probado en Play (con el `CharacterController` del jugador)

- **Recorrido:**
  - Apron → andador → escalera → estacionamiento → gabinete.
  - La vuelta andador → andén → rampa → estacionamiento → escalera → andador, sin atorarse.
- **Límites:** no se puede salir en 10 puntos: sur del apron, andén hacia atrás del edificio,
  franja del gemelo, este del estacionamiento, vialidad al sur y al oeste, cerca norte, portón
  cerrado y los dos pastos junto al andador.
- **El final:**
  - Fusible → tablero con corriente → 4/4 farolas prenden, baliza encendida, LED verde.
  - El portón abre del todo (x −27.95 → −19.06).
  - Cruzarlo da **victoria**.
- **El contenedor:** entra y sale. Desde dentro se ve el estacionamiento por la rendija.
- **El monstruo** patrulla afuera: sale del estacionamiento y sube por la escalera hacia el
  andador.
- **Ultra:** 334 FPS, 146 draw calls y 61 k triángulos (el interior tiene ~3 000 draw calls).

**Trampa que costó una vuelta:** el portón y el tablero eran los cubos de la fase 5, escalados a
(3.2, 3, 0.25). La caja del portón quedaba de 27 m y tapaba el hueco aun abierto. El menú ya
deja la escala en 1.
