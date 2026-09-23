# Fase 3.5–3.6 — Fusible, portón y objetivos

## Qué se hizo

### Archivos creados
| Archivo | Rol |
| --- | --- |
| `Scripts/World/ElectricalPanel.cs` | Insertar fusible → energía |
| `Scripts/World/ExitGate.cs` | Portón; victoria al cruzar |
| `Scripts/Systems/ObjectiveTracker.cs` | Checklist OnGUI |
| `ScriptableObjects/Items/Item_Fuse_Industrial.asset` | Fusible |
| `Art/Materials/Mat_Panel`, `Mat_Gate`, `Mat_Fuse` | Colores de prueba |
| `02-tecnico/13-fase3-fusible-salida.md` | Esta guía |

### En la escena
| Objeto | Dónde / qué |
| --- | --- |
| `Pickup_Fuse` | Cilindro verde en el **Aula (Room B)** |
| `ElectricalPanel_Substation` | Panel oscuro al **fondo del pasillo** |
| `ExitGate_Porton` | Portón rojo donde estaba el muro final |
| `ObjectiveTracker` | Objetivos arriba a la derecha |
| `Wall_End_Far` | Desactivado (lo reemplaza el portón) |

---

## Cómo funciona

Loop completo del GDD (sin enemigo aún):

1. Llave en Lab → abre Aula  
2. Fusible en Aula → inventario  
3. Panel → **E** consume fusible → `OnPowerRestored`  
4. Portón se desbloquea y se desplaza (lateral)  
5. **Cruzar** el trigger exterior (o E en el portón) → **victoria**

Más allá del portón hay `Exit_Exterior` (piso + paredes) para no caer al vacío.

`ObjectiveTracker` marca [x] en la checklist.

---

## Cómo probar

1. **Play** ▶ — mira objetivos arriba derecha.  
2. Lab → llave → abre aula derecha.  
3. Recoge fusible verde → **Tab** lo muestra.  
4. Ve al fondo del pasillo → panel → **E** → log “Energía restaurada”.  
5. Portón se mueve → **E** → `¡VICTORIA!`.

Sin fusible, el panel/portón deben rechazar con log.

---

## Estado

**Fase 3 completa** para lógica de mundo (3.3 keycard queda opcional).  
**Siguiente: Fase 4 — Enemigo IA.**
