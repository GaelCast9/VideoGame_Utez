# Auditoría A — Juntas Docencia 4 (2026-09-10)

Conexión: **Unity OK** (`Level_01`) · **Blender OK** (`TN_UTEZ_Aulas.blend`, 853 objs).

Escenas cargadas aditivas para medir: Vestibulo, Lab_Computo, Aula_101/102/103, Pasillo_P2.
Luego se cerraron; queda solo `Level_01`.

---

## Conexión MCP

| App | Estado |
| --- | --- |
| Unity 6000.6 | Conectado — escena `Level_01` |
| Blender 5.2.1 | Conectado — `TN_UTEZ_Aulas.blend` |

---

## Checklist de juntas

### 1) Pasillo ↔ Aula / Lab — FUNCIONAL, look “teleport”

| Check | Resultado |
| --- | --- |
| 4 puertas cableadas + vestíbulo | ✅ abiertas, `escenaAula` lleno |
| Destino de entrada libre (capsule) | ✅ no solapa geometría |
| Hueco físico en el muro | ❌ muro `SM_WallBayDoor` sólido (rayo choca a ~0.47 m) |
| Cruce | `AulaDoor` mueve ~1.6–1.85 m al otro lado |
| Muro de sala hacia el pasillo | Desde dentro solo se “siente” el `WallBayDoor` del pasillo |

**Vs foto:** en foto hay hoja crema y se siente paso; aquí no hay vano ni hoja separable.

**Severidad:** media (jugable) · **Look:** alta.

### 2) Pasillo ↔ Vestíbulo — OK con truco → **parche 2026-09-10**

> 2026-09-16: el vestíbulo se rehízo como bloque central y `BK_MuroPasillo` se regeneró (20.28 m, vano ±2.06). El parche `Juntas_Pasillo` ya no existe en la escena.

| Check | Resultado |
| --- | --- |
| Causa del hueco negro junto al pilar | vano de `BK_MuroPasillo` era **±2.25**; pilar llega a **±2.06** → rendija ~19 cm |
| Parche Unity | `Vestibulo/Juntas_Pasillo` (4 cubos beige) — escena guardada |
| Kit Blender | `01_kit_modulo200.py`: vano pasado a **±2.00** (próximo horneado/export) |

### 2b) Pasillo ↔ Aula (rendija en Game view) — **parche 2026-09-10**

| Check | Resultado |
| --- | --- |
| Causa | cara exterior del `WallBay`/`WallBayDoor` (~\|x\|=1.84) no rellena el volumen hacia el aula/pilar |
| Parche Unity | `Pasillo_UTEZ/Juntas_Aulas` — franjas en cara exterior de cada bahía + tapones en esquinas |
| Pendiente look “de verdad” | hoja de puerta separable + vano físico (animación) + NavMeshLink (enemigo) |

### 3) Vestíbulo ↔ Planta alta (P2) — BUG

| Check | Resultado |
| --- | --- |
| Puerta `Bajar_Vestibulo` / “Planta alta” | dest `(0.00, 3.50, 19.60)` |
| Capsule en destino | ❌ **blocked** por `SM_Barandal` (Vestibulo) |
| Probes libres cercanos | `(-4.30, 3.50, 20.50)` y `(-1.40, 3.50, 21.00)` OK |

Tras mover la escalera al oeste, el **destino de spawn en P2 quedó mal** (cae en el barandal).

**Severidad:** alta (romper cruce de planta).

### 4) EndCap / EXIT — fuga lateral

| Check | Resultado |
| --- | --- |
| EndCap en z≈−17.85 | ✅ |
| `Fondo_Exit` | ✅ presente |
| Rayos laterales z≤−18 | ❌ **OPEN** L/R → skybox/negro de refilón |

Coincide con el pendiente documentado del EndCap estrecho.

**Severidad:** media (look).

### 5) Planta alta

| Check | Resultado |
| --- | --- |
| `Pasillo_P2` a Y+3.50 | ✅ bounds Y 3.50–6.64, largo 35.7 m |
| Mismo kit | ✅ 1360 renders |

### 6) Cámara / enemigo

| Check | Resultado |
| --- | --- |
| `PlayerCamera` clear SolidColor casi negro | ✅ |
| `Main Camera` skybox azul | inactiva (OK) |
| Enemigo | `Enemy_Espectro` activo |

### 7) Exterior Docencia

No está en Unity (solo `.blend`). Fuera del alcance de esta auditoría de juntas interiores.

---

## Layout mundo (útil)

```
EXIT EndCap     z ≈ -17.85
Aulas 101/102   z ≈ -13.5 … 6.5
Aulas 103/Lab   z ≈ 0.5 … 20.5
Boca vestíbulo  z ≈ 17.6
Vestíbulo       z ≈ 17.6 … 25.9
Pasillo_P2      mismo Z, Y+3.50
```

---

## Prioridad de arreglo (después de A)

1. ~~**P0** — Corregir destino `AulaDoor` Planta alta / bajar (evitar barandal).~~ **Resuelto 2026-09-16** con el refactor del bloque central: (0, 3.50, 19.60) cae en piso libre del descanso de arriba (verificado con el CharacterController del jugador). Ver `20-fase7-interior-docencia4.md` → "Refactor del bloque central".
2. **P1** — Cerrar laterales del EndCap (Blender o ampliar `Fondo_Exit`).
3. **P2** — Hoja/vano de puerta de aula (look foto) — o aceptar teleport un tiempo.
4. **P3** — 7.7 Exterior en Unity + un solo origen.

---

## Cómo reproducir

1. `Level_01` → Play.
2. E en cada puerta de aula / vestíbulo.
3. Subir escalera a P2 y bajar (aquí debería fallar el aterrizaje).
4. En EXIT, mirar de lado tras las puertas de cristal (fuga).
