# Fase 2.6 — Sistema de ruido + colores de prueba

## Qué se hizo

### Archivos creados
| Archivo | Rol |
| --- | --- |
| `Assets/_Project/Scripts/World/NoiseBus.cs` | Evento global `NoiseEvent` + `NoiseBus.Emit` |
| `Assets/_Project/Scripts/World/PlayerNoiseEmitter.cs` | Emite ruido al caminar/sprint/crouch |
| `Assets/_Project/Scripts/World/NoiseListenerDebug.cs` | “Oreja” de prueba que loguea |

### Archivos modificados
| Archivo | Cambio |
| --- | --- |
| `Assets/_Project/Scripts/Player/PlayerMotor.cs` | + propiedad `IsMoving` |

### En Unity
| Cambio | Detalle |
| --- | --- |
| Player | + `PlayerNoiseEmitter` (prefab actualizado) |
| `NoiseEar_Debug` | Oreja en (0, 1, 3) con radio 15 |
| Materiales únicos | `Art/Materials/Mat_TestCube`, `Mat_TestPanel`, `Mat_Key`, `Mat_Ground` |

### Por qué todo estaba amarillo
Los primitivos de Unity comparten el **Default-Material**. Al pintar uno con `sharedMaterial.color`, se pintaban todos. Ahora cada uno tiene su propio `.mat`.

---

## Cómo funciona

```
Player camina/sprint
    → PlayerNoiseEmitter
    → NoiseBus.Emit(posición, rango, tag)
    → NoiseListenerDebug (y luego la IA) recibe el evento
```

| Movimiento | Tag | Rango aprox. |
| --- | --- | --- |
| Agachado | `footstep_crouch` | 1.5 m |
| Caminar | `footstep_walk` | 6 m |
| Sprint | `footstep_sprint` | 12 m |

La oreja solo loguea si estás **dentro de su radio** y **dentro del rango del ruido**.

Más adelante el enemigo se suscribe a `NoiseBus.OnNoise` igual que el debug.

### Inspector (PlayerNoiseEmitter / NoiseEar)
Puedes tunear rangos e intervalos sin tocar código.

---

## Cómo probar

1. **Play** ▶  
2. Colores: cubo morado, panel verde, llave amarilla, piso gris (si aún hay pickups).  
3. Quédate quieto cerca de `NoiseEar_Debug` → **no** debería spamear logs.  
4. Camina hacia/cerca de la oreja (esfera naranja en gizmos al seleccionarla) → Console:
   `[NoiseListenerDebug] Oyó 'footstep_walk' a X.Xm ...`  
5. **Shift** sprint cerca → `footstep_sprint` (más frecuente / más rango).  
6. **Ctrl** agachado → poco o nada si estás lejos (rango 1.5).

Si no ves logs: acércate más a `NoiseEar_Debug` o súbele `Hear Radius`.

---

## Controles (sin teclas nuevas)

El ruido sale solo al moverte (WASD / Shift / crouch).

---

## Siguiente

- **2.7** Lanzar distractor (genera `NoiseBus.Emit` en el impacto)  
