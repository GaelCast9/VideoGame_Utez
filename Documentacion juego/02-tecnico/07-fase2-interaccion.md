# Fase 2.3 — Sistema de interacción (E)

## Qué hicimos

| Pieza | Ruta / lugar |
| --- | --- |
| Interfaz | `Assets/_Project/Scripts/Interaction/IInteractable.cs` |
| Raycast + tecla E | `.../Interaction/Interactor.cs` |
| Setup cámara | `.../Interaction/InteractorSetup.cs` |
| Objeto de prueba | `SimpleInteractable.cs` + escena `Interactable_TestPanel` |
| Prefab Player | actualizado (incluye Interactor) |

---

## Cómo funciona

### 1. Interfaz `IInteractable`
Un **contrato** en C#: cualquier script que lo implemente puede recibir la tecla E.

Métodos:
- `GetPrompt()` → texto tipo `"E — Abrir puerta"`
- `CanInteract(...)` → ¿se puede ahora?
- `Interact(...)` → qué pasa al pulsar E

Puertas, lockers, baterías, fusibles… todos usarán esto. No hace falta cambiar el `Interactor` cada vez.

### 2. `Interactor` (en el Player)
Cada frame:
1. Lanza un **Raycast** desde la cámara hacia adelante (distancia ~2.5 m).
2. Si el collider pertenece a un `IInteractable` usable → guarda el foco.
3. Muestra prompt en pantalla (caja OnGUI temporal).
4. Si pulsas **E** → llama `Interact`.

**Raycast** = “disparo invisible” que detecta el primer collider que toca. Es el estándar para interactuar en 1ª persona.

### 3. Código vs Inspector (`Interactor`)
| Campo | Qué tunear |
| --- | --- |
| Interact Distance | Alcance de la E |
| Show Prompt | Mostrar/ocultar texto |
| Interact Mask | Capas que puede “ver” (luego filtramos) |

### 4. `SimpleInteractable` (prueba)
Al usar E: pone el cubo en verde y escribe en Console.  
Sirve solo para validar el sistema; luego lo reemplazan puertas/pickups reales.

---

## Controles

| Tecla | Acción |
| --- | --- |
| **E** | Interactuar con lo que miras |

---

## Cómo probar

1. **Play** ▶
2. Camina hacia el cubo **`Interactable_TestPanel`** (cerca de x=2).
3. Míralo de frente → debe salir el prompt `E — Usar panel de prueba`.
4. Pulsa **E** → el cubo se pone verde y en Console aparece un log.
5. Si miras al suelo/lejos, el prompt desaparece.

---

## Siguiente (plan)

- **2.4** Inventario + `ItemDefinition` (ScriptableObject)
- **2.5** Pickup de batería que llame `FlashlightController.AddBattery()`
