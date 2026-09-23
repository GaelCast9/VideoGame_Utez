# Fase 2.4–2.5 — Inventario + Pickups

## Qué se hizo

### Archivos creados
| Archivo | Rol |
| --- | --- |
| `Assets/_Project/Scripts/Inventory/ItemDefinition.cs` | ScriptableObject (datos del ítem) |
| `Assets/_Project/Scripts/Inventory/Inventory.cs` | Inventario del jugador + lista Tab |
| `Assets/_Project/Scripts/Inventory/ItemPickup.cs` | Pickup con tecla E (`IInteractable`) |
| `Assets/_Project/ScriptableObjects/Items/Item_Battery_Small.asset` | Datos batería (+40) |
| `Assets/_Project/ScriptableObjects/Items/Item_Key_Aula.asset` | Datos llave de aula |
| `Documentacion juego/02-tecnico/08-fase2-inventario.md` | Esta guía |

### En Unity (escena / prefab)
| Cambio | Detalle |
| --- | --- |
| Player | + componente `Inventory`; `startBattery` de linterna = **20** (para notar la recarga) |
| Prefab `Player.prefab` | Actualizado |
| `Pickup_Battery` | Cilindro azul en (-2, 0.35, 0) |
| `Pickup_Key_Aula` | Cubo amarillo en (-2, 0.25, 1.5) |

**No se eliminaron** scripts de Player / linterna / interacción.

---

## Cómo funciona

### ScriptableObject (`ItemDefinition`)
Es un **asset de datos**, no un objeto de la escena.  
Defines una vez “Batería pequeña” / “Llave de aula” y muchos pickups pueden apuntar al mismo asset.

Campos útiles: `Id`, `DisplayName`, `ItemType`, `BatteryRestore`.

Crear más: Project → clic derecho → **Create → Turno Nocturno → Item Definition**.

### `Inventory` (en el Player)
Lista de `{ ítem, cantidad }`.
- `AddItem` / `HasItem` / `ConsumeItem` / `HasItemId`
- **Tab** muestra u oculta una lista OnGUI (provisional; UI real en Fase 6)

### `ItemPickup` (en el mundo)
Implementa `IInteractable` (usa el mismo sistema de la E):
- **Battery** → llama `FlashlightController.AddBattery(...)` y se destruye (no ocupa inventario).
- **Key / Keycard / Fuse…** → entra al `Inventory` y se destruye el pickup.

---

## Controles nuevos

| Tecla | Acción |
| --- | --- |
| **E** | Recoger lo que miras (batería / llave) |
| **Tab** | Ver / ocultar inventario |

---

## Cómo probar

1. **Play** ▶  
2. Enciende linterna (**F**) un rato (empieza al ~20%) o mira que esté baja.  
3. Acércate al cilindro azul **`Pickup_Battery`**, míralo, **E**.  
   - Console: `[ItemPickup] Batería +40 → linterna ...`  
   - El pickup desaparece; la linterna sube de batería.  
4. Acércate al cubo amarillo **`Pickup_Key_Aula`**, **E**.  
   - Console: `Añadido al inventario: Llave de aula x1`  
5. Pulsa **Tab** → debe listar la llave.  
6. El panel verde de prueba (`Interactable_TestPanel`) sigue funcionando aparte.

---

## Código vs Inspector

| Dónde | Qué tunear |
| --- | --- |
| `Item_Battery_Small` asset | `Battery Restore` (cuánto recarga) |
| `ItemPickup` en el cilindro/cubo | qué `Item` usa, prompt |
| `Inventory` en Player | nada crítico aún |
| `FlashlightController` | `Start Battery` / drain |

---

## Siguiente (plan)

- **2.6** Sistema de ruido (`NoiseEmitter`)  
- **2.7** Lanzar distractor  
