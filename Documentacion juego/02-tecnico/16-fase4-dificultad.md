# Fase 4.7 — Dificultad dinámica (perfiles SO)

## Qué se hizo

| Archivo | Rol |
| --- | --- |
| `Scripts/Enemy/EnemyDifficultyProfile.cs` | ScriptableObject Fácil / Media / Alta |
| `Scripts/Systems/DifficultyDirector.cs` | Escala por progreso + **alerta** on-screen |
| `EnemyBrain.ApplyDifficultyProfile` | Aplica números del perfil al enemigo |
| `Inventory.OnItemAdded` | Evento para detectar la llave |
| Assets `ScriptableObjects/Enemy/EnemyDifficulty_*.asset` | 3 perfiles |

### Escena
| Objeto | Detalle |
| --- | --- |
| `DifficultyDirector` | Referencias a Easy / Medium / Hard |

---

## Cómo funciona (GDD §20)

```
Inicio        → Fácil
Consigues llave (key_aula) → Media  + alerta naranja
Restauras energía (panel)  → Alta   + alerta roja
```

Si en el futuro bajas de tier (debug / checkpoint), la alerta es azul ↓.

### Números aproximados

| | Fácil | Media | Alta |
| --- | --- | --- | --- |
| Chase | 2.35 | 2.9 | 3.5 |
| Visión | 10 m | 12.5 m | 15 m |
| Oído | 0.8× | 1.0× | 1.25× |
| Search spots | 2 | 3 | 4 |

Todo se tunea en los `.asset` sin recompilar.

---

## Cómo probar

1. Play ▶ — enemigo en **Fácil** (sin alerta de subida al inicio).  
2. Recoge la **llave** → banner: *DIFICULTAD AUMENTÓ → MEDIA*.  
3. Fusible + panel → *→ ALTA*.  
4. Console: `[DifficultyDirector] Fácil → Media…` y `[EnemyBrain] Perfil aplicado`.

Menú si hay que regenerar:  
`Tools → TurnoNocturno → Setup Difficulty 4.7`

---

## Inspector

| Objeto | Campos |
| --- | --- |
| `DifficultyDirector` | Easy/Medium/Hard profiles, `Key Item Id`, `Alert Duration` |
| `EnemyDifficulty_*.asset` | Speeds, visión, oído, search, mensajes |

---

## Estado

**Fase 4 completa (4.1–4.7).**  
**Fase 5 pendiente** (sin empezar). Plan: `17-fase5-tres-escenarios.md`
