# Fase 4.6 — Search + lockers sellados por edificio

## Recomendación (regla)

**1 locker rojo (sellado) por cada 5 lockers del mismo edificio.**

| Lockers en el edificio | Sellados |
| --- | --- |
| 1–4 | 0, o 1 con chance `count/5` (ej. 3 → 60%) |
| 5–9 | **1** |
| 10–14 | **2** |
| 15–19 | **3** |

Se elige **al azar cuáles** son rojos, pero siempre entre lockers **estáticos** ya puestos.  
La cuota es **por edificio**, no global (5 edificios × 5 lockers → hasta 1 rojo en cada uno).

---

## Qué se hizo

| Archivo | Rol |
| --- | --- |
| `BuildingHideZone.cs` | Marca un edificio y lista sus `HideSpot` |
| `SealedLockerDirector.cs` | Aplica la regla 1/N por zona al Start |
| `RandomJammedLockerSpawner` | **Obsoleto** (ya no spawnea fuera del mapa) |

### Escena actual (blockout)
| Edificio | Lockers |
| --- | --- |
| `Building_Lab` | 5 (`Locker_Lab_01`…`05`) |
| `Building_Aula` | 5 (`Locker_Aula_01`…`05`) |
| `SealedLockerDirector` | `lockersPerSealed = 5` |

Al Play: **1 rojo en Lab** y **1 rojo en Aula** (cuáles cambia cada partida). Texto arriba + esfera roja.

---

## Cómo funciona 4.6

### Search
Te ve → te escondes en locker **gris** → Search lo revisa → si estás ahí, Game Over.

### Sellado (rojo)
Tú **sí** entras; la IA **no** lo abre en Search.  
Elegido al azar **dentro de cada edificio** según la tabla de arriba.

### Escala UTEZ (futuro)
Cada edificio del campus = un `BuildingHideZone` con sus lockers hijos.  
El director recorre todas las zonas; no mezcla Lab con Biblioteca, etc.

---

## Cómo probar

1. Play ▶  
2. Arriba: `Lab: 5 lockers → 1 rojo(s): Locker_Lab_XX` y lo mismo en Aula.  
3. Busca la esfera roja / casillero rojo.  
4. Reinicia: puede cambiar cuál es rojo, pero sigue habiendo 1 por edificio.

Menú editor (si hay que regenerar):  
`Tools → TurnoNocturno → Setup Building Lockers (5 per zone)`

---

## Inspector

| Componente | Campo |
| --- | --- |
| `SealedLockerDirector` | `Lockers Per Sealed` (default **5**) |
| `BuildingHideZone` | `Building Id`, lista `Lockers` |

---

## Siguiente

- **4.7 hecha** → `16-fase4-dificultad.md`  
- **Siguiente: Fase 5** — 3 escenarios / progresión (rúbrica)
