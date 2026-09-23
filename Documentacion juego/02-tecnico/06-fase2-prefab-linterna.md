# Fase 2.1–2.2 — Prefab Player + Linterna

## Qué hicimos

1. **Prefab** `Assets/_Project/Prefabs/Player/Player.prefab`  
   El `Player` de la escena ahora es una **instancia** de ese prefab.
2. **Script** `Assets/_Project/Scripts/Flashlight/FlashlightController.cs`
3. **Objeto** `Player/PlayerCamera/Flashlight` = Light tipo **Spot**
4. Bajamos un poco la **Directional Light** (sol) para que se note la linterna al probar.

---

## Cómo funciona (conceptos)

### Prefab
Plantilla reutilizable. Si cambias el prefab (o “Apply” desde una instancia), todas las copias se actualizan.  
Sirve para no armar el jugador a mano en cada nivel.

En Hierarchy, el nombre `Player` con icono de prefab = viene del asset en `Prefabs/Player/`.

### Linterna
- Componente `Light` tipo **Spot** = cono de luz (como una linterna real).
- `FlashlightController` en el **Player**:
  - **F** enciende/apaga (`Keyboard.current.fKey`)
  - Si está ON, gasta batería con `Time.deltaTime`
  - Si batería = 0 → se apaga sola
  - `AddBattery(float)` listo para cuando hagamos pickups (Fase 2.5)

### Código vs Inspector
En el Inspector del Player → `Flashlight Controller`:

| Campo | Qué tunear |
| --- | --- |
| Max Battery / Drain Per Second | Duración de la pila |
| On Intensity / Range / Spot Angle | Qué tan fuerte y ancha se ve |

No hace falta tocar código para balancear.

---

## Controles nuevos

| Tecla | Acción |
| --- | --- |
| **F** | Linterna on/off |

---

## Cómo probar

1. Asegúrate de **no** estar en Play (o sal y vuelve a entrar).
2. **Play** ▶
3. Clic en Game view.
4. Pulsa **F** → debe verse el cono de luz.
5. Déjala encendida un rato → la batería baja (si llega a 0, se apaga).
6. **F** de nuevo apaga/enciende (si hay batería).

Si casi no se nota: baja más el sol (Directional Light Intensity) o sube `On Intensity` en el script.

---

## Estructura tocada

```
Assets/_Project/
  Prefabs/Player/Player.prefab
  Scripts/Flashlight/FlashlightController.cs
  Scripts/Player/   (sin cambios de lógica)
```

## Siguiente en el plan

- **2.3** Interacción genérica (E) — `Interactor` + `IInteractable`
- Luego inventario y baterías recolectables (`AddBattery`)
