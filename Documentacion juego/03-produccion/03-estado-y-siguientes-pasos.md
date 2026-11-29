# Estado del proyecto y siguientes pasos (2026-11-28)

Entrega: **alrededor del 2026-12-05**, una semana. La rúbrica exige un `.exe` funcional, gameplay
real, llegar a victoria o derrota sin errores críticos, y que cada integrante conozca el proyecto.

## Dónde estamos

**El juego completo:**
1. Menú.
2. Nivel 1 (Docencia 4).
3. Nivel 2 (Apagón).
4. **La explanada**, que es el lobby (`02-tecnico/34-explanada-lobby.md`).
5. Los cuatro edificios: **Docencia 3, el Auditorio, el CEDIM y las Poolrooms**.
6. El portón y "ESCAPASTE".

| Parte | Quién | Estado |
| --- | --- | --- |
| Niveles 1 y 2, la explanada, la IA, los sistemas, la interfaz, la guía del jugador, la campaña y el `.exe` | Gael (GaelCast9) | ✅ |
| Docencia 3 (el Vigilante) y el CEDIM (el Operador) | Lalo (LaloAleman18) | ✅ (`33`, `35`) |
| El Auditorio (las 3 piezas) | Josué (Josue-rg) | ✅ (`36`) |
| Las Poolrooms (la Araña y las válvulas) | PanAdir (probablemente adircracknew26) | ✅ (`32`) |
| — | VictorBrito13 | Sin commits en el repositorio |

**Repositorio (2026-11-28 por la noche):**
- `master` tiene todo y GitHub está igual.
- No hay PR abiertos ni ramas con trabajo sin fusionar.

**Último `.exe`:** `TurnoNocturnoUTEZ/Builds/TurnoNocturnoUTEZ_Windows_2026-11-28.zip` (207 MB). El
menú y los 7 niveles abren con su introducción y sin errores (`02-tecnico/30-build-exe.md`).

**Probado en Unity:**
- La campaña completa, con las mismas llamadas que hace el jugador:
  - las puertas, las salidas de cada edificio y el gabinete;
  - el portón y la victoria;
  - morir, guardar y continuar.
- En el `.exe`, cada escena por separado.

**Falta:** una partida completa jugada con teclado y control, y probar en las PCs del equipo.

## Siguientes pasos

### Obligatorios (antes de entregar)

| # | Qué | Quién | Para cuándo |
| --- | --- | --- | --- |
| 1 | **Jugar la campaña completa en el `.exe`** con teclado y mouse, y un tramo con control. Anotar bugs con la plantilla de `30-build-exe.md`. Cada quien en su PC: la tarjeta de video y la calidad que eligió el juego | Todos | 2026-12-01 |
| 2 | **Medir los FPS** en Medio, Alto y Ultra en la explanada, el Auditorio y el nivel 1. El cambio de sombras de Josué no se ha medido. Si alguna PC baja de 30, regresar la distancia de sombras de ese nivel | Quien tenga la PC más débil | 2026-12-01 |
| 3 | **Repartir la defensa:** poner nombres en la tabla de `01-roles-audio-animacion.md` (bloques 1 a 7). Cada autor explica su edificio. Estudiar `04-rubrica/03-guia-defensa.md` | Todos | 2026-12-02 |
| 4 | **Ensayo de la defensa:** 3 preguntas por persona, al azar, de la guía | Todos | 2026-12-03 |
| 5 | **Lalo confirma que Docencia 3 sea obligatorio** (antes era opcional) y revisa los docs 33 y 35 | Lalo | 2026-11-30 |
| 6 | **Decidir el nombre de la compañía y la versión 1.0.0.** Hoy son `DefaultCompany` y `0.1.0`; cambiar la compañía borra la partida guardada. Compilar el `.exe` final y probarlo en otra PC | Gael | 2026-12-04 |

### Recomendados (suben la calificación o quitan riesgos en la demostración)

| # | Qué | Por qué |
| --- | --- | --- |
| 7 | **Atajo de demostración:** una opción como `-nivel Level_03 -campana 4` que abra la explanada con los edificios ya evacuados | La campaña dura de 45 a 75 min y la demostración de 8 a 10. Hoy hay una sola ranura de guardado. Con el atajo se enseña el portón y "ESCAPASTE" sin jugar todo |
| 8 | **Actualizar el guion de la demostración** (`04-rubrica/02-checklist-rubrica.md`) para la campaña. Propuesta: nivel 1 (introducción, mapa, esconderse) → la explanada (puertas y tablero) → un edificio corto y el regreso frente a su puerta → con el atajo, el portón → derrota | Hoy el guion dice que el nivel 3 termina con el fusible |
| 9 | **Créditos en "ESCAPASTE"** con los nombres del equipo y quién hizo cada edificio | Es barato y deja claro el trabajo de cada uno ante el profesor |
| 10 | **Escondites en el CEDIM** o una zona segura, o dejar claro en su introducción que se sobrevive cortando la corriente | Es el único nivel sin escondites |

### Si sobra tiempo
- Los avisos de "obsoleto" (`FindObjectsSortMode`) del generador del Auditorio: no rompen nada, pero
  ensucian la consola del editor.
- El generador del CEDIM borra los objetos de `Level_Docencia3` para armar el suyo (aviso en `35`):
  que guarde en su propia escena.
- Navegar los menús con el control (hoy los botones son con mouse).

## Riesgos

| Riesgo | Qué hacer |
| --- | --- |
| Alguien regenera `Level_03` o su nivel y se pierden las puertas de la explanada | `Tools → TurnoNocturno → Campaña → 1` las vuelve a poner |
| El `.exe` tarda **hora y media** en compilar desde cero (las variantes de sombreadores de los niveles nuevos) | Compilar con tiempo. Después de cambios chicos, tarda minutos |
| Cambios de último minuto sin probar | Desde el 2026-12-03, solo arreglos; cada PR se prueba en el `.exe` antes de fusionarlo |
