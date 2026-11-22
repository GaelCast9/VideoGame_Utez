# Interfaz con identidad (2026-11-22, recta final paso 4)

Antes, todo el IMGUI del juego usaba la piel gris de Unity: menús, pausa, HUD, avisos, victoria
y derrota. Ahora comparten **una piel propia**, `Scripts/UI/TemaUI.cs`, y el menú principal tiene
de fondo el pasillo de Docencia 4.

## La piel (`TemaUI`)

La primera línea de cada `OnGUI` es `TemaUI.Usar();`. A partir de ahí, los `GUI.Box`, `Label`,
`Button` y `HorizontalSlider` de siempre salen con el tema, y no hubo que reescribir cada pantalla.

| Qué | De dónde sale |
| --- | --- |
| **Vino UTEZ** (selección, franja de los botones, acentos) | Los pilares y franjas del edificio |
| **Hueso** (texto) | El beige de los muros, gastado |
| **Amarillo fluorescente** (avisos, encabezados) | La nariz de las escaleras y la luz que falla |
| **Paneles casi negros con grano** | El pasillo de noche |
| **Special Elite**, máquina de escribir (títulos) | La bitácora del turno de noche |
| **Barlow Condensed** (todo lo demás) | Condensada y legible a cualquier tamaño |

- Las texturas (paneles, botones, perilla) **se generan en código**: no hay imágenes que importar
  ni que se pierdan en el build.
- Las fuentes están en `Assets/_Project/Resources/Fuentes/` con su licencia al lado:
  - Special Elite, Apache 2.0.
  - Barlow Condensed, SIL OFL 1.1.

  Las dos son de Google Fonts y se pueden usar en un juego.

Ayudantes:

| Ayudante | Para qué |
| --- | --- |
| `Titulo`, `Subtitulo`, `Encabezado`, `Nota`, `Tecla` | Estilos base |
| `ConSombra` | Texto legible sobre el 3D |
| `Velo` | Oscurecer la pantalla |
| `Raya` | Acento bajo un título |
| `Aviso` | "E Esconderse", con la tecla dibujada como tecla |
| `Casilla` | Objetivo hecho o pendiente |
| `SombraLateral` | Sombra para leer el menú sobre el pasillo |
| `Escalar` | Lienzo de 1080 px que se ajusta a la pantalla |
| `NombreNivel` | Nombre de cada nivel para mostrar |

## Pantallas

| Pantalla | Antes | Ahora |
| --- | --- | --- |
| **Menú principal** | Caja gris al centro sobre un piso de prueba | Columna a la izquierda: encabezado "UTEZ · DOCENCIA 4", título en máquina de escribir que titila como un tubo que falla, botones grandes con la franja vino y pie con la nota del proyecto. "Continuar" dice el nombre del nivel. De fondo, el pasillo (abajo) |
| **Pausa** | Caja gris; los objetivos siempre eran los del nivel 1 y las líneas largas se cortaban | Velo oscuro sobre el juego. **Objetivos del nivel en el que estás** (llave, fusible, tablero, portón), con casillas, y líneas que se ajustan al ancho |
| **Fin de nivel** | Caja "NIVEL COMPLETO" | **Tarjeta de capítulo**: la pantalla se va a negro y aparece el nombre del nivel que sigue. Una raya avanza con la cuenta para seguir solo |
| **Derrota** | Caja "GAME OVER" | Velo con un golpe rojo, **"TE ENCONTRÓ"** grande que tiembla un instante, la razón ("Nadie más estaba de turno esta noche.") y dos botones |
| **Victoria** | Caja "¡VICTORIA!" | **"ESCAPASTE"**; la noche se aclara despacio. Dos botones y un pie de agradecimiento |
| **Avisos del juego** | Caja gris | El letrero del nivel va en máquina de escribir, sin caja. Los avisos van en una franja oscura con la marca vino y su alto se ajusta al texto |
| **Aviso de interacción** | Caja gris "E — Esconderse" | Sin caja: la **tecla dibujada** y el texto con sombra |

Las teclas de siempre (R, M, E, 1-5) siguen funcionando, y los botones nuevos hacen lo mismo.

## El fondo del menú

```
Tools → TurnoNocturno → Menú → 1 - Fondo del menú principal (pasillo de Docencia 4)
```

`Dev_MenuFondo` copia la raíz `Pasillo_UTEZ` de Level_01, que es solo el arte (el juego vive en
otras raíces), y luego:
- quita los componentes de juego que traiga;
- le arma su capa de terror (`Dev_TemaTerror.PrepararEscenaNueva`), con las mismas lámparas vivas
  que el nivel 1;
- copia la luz ambiente y los reflejos.

La cámara se queda a la entrada del pasillo mirando al EXIT del fondo, con `CamaraMenu`: avanza y
retrocede muy despacio y se balancea apenas. Al fondo, en la niebla, está **el monstruo quieto**
bajo una lámpara que parpadea, y se ve a ratos.

El menú se puede volver a correr: borra lo que creó y lo rehace.

## Probado en Play (2026-11-22)

- **Menú:** el pasillo con el tema de terror (12 lámparas vivas, plafón roto y basura) y el
  monstruo en silueta al fondo, junto al EXIT. Columna legible gracias a la sombra lateral.
  "Continuar" dice "Nivel 1 — Docencia 4". El panel de opciones tiene el volumen con perilla vino.
- **Letrero del nivel** ("Nivel 3 — El estacionamiento"), avisos en franja con la marca vino y el
  aviso de interacción "[E] Poner el fusible en el tablero".
- **Pausa:** "Nivel 2 — Apagón" con sus líneas ajustadas al ancho, y sus objetivos (fusible y
  acceso principal) con casillas.
- **Tarjeta de capítulo** al salir del nivel 2 ("NIVEL 2 COMPLETO / Nivel 3 — El
  estacionamiento"), **"TE ENCONTRÓ"** y **"ESCAPASTE"**.

Arreglos que salieron al probar:
- **Título repetido.** El menú guardado en la escena decía "TURNO NOCTURNO: UTEZ" y "UTEZ" salía
  dos veces. El campo se renombró y ahora usa el título nuevo.
- **Escenas con nombres internos.** La tarjeta de capítulo decía "Pulsa E o ESPACIO → Level_02"
  al salir del nivel 2: el texto se había copiado de nivel en nivel. Ahora el texto es fijo. Las
  líneas de objetivos de los niveles 1 y 2 terminaban en "→ Level_02" y "→ Level_03"; ya no
  muestran nombres de escena.
- **Letrero del nivel invisible.** Se mostraba 2.8 s desde el `Start`, pero los primeros cuadros
  de un nivel tardan segundos (compilan sombreadores) y no se alcanzaba a ver. Ahora cuenta desde
  que el juego corre fluido: 5 cuadros seguidos de menos de 0.1 s.
