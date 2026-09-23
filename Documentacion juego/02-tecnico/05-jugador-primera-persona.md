# Jugador 1ª persona — qué se creó y cómo tunearlo

## Controles (GDD)

| Acción | Tecla |
| --- | --- |
| Mover | WASD |
| Mirar | Mouse |
| Correr | Shift (gasta estamina) |
| Agacharse | Ctrl o C |
| Liberar mouse | ESC |
| Volver a bloquear mouse | Clic izquierdo |

## Scripts (`Assets/_Project/Scripts/Player/`)

| Script | Qué hace | Qué puedes cambiar en Inspector |
| --- | --- | --- |
| `PlayerMotor` | Caminar, sprint, crouch, gravedad, estamina | `walkSpeed`, `sprintSpeed`, `crouchSpeed`, estamina |
| `PlayerLook` | Rotación de cámara | `sensitivity`, límites de pitch |
| `PlayerSetup` | Conecta cámara ↔ scripts al Play | Suele no tocarse |

Todo el movimiento usa **`Time.deltaTime`** (rúbrica).

## En la escena

- `Player` — CharacterController + los 3 scripts
- `Player/PlayerCamera` — Camera + AudioListener (1ª persona)
- `Main Camera` — desactivada (para no tener 2 cámaras)
- `Ground` — piso de prueba
- `MCP_TestCube` — cubo de referencia

## Cómo probar

1. Unity abierto, escena guardada.
2. Pulsa **Play**.
3. Clic en el Game view si el mouse no responde.
4. WASD + mouse. ESC para liberar cursor.

## Si no se mueve

- Console en rojo → mándame el error.
- ¿Está activo el objeto `Player`?
- ¿Input System activo? (este proyecto usa solo New Input System).
