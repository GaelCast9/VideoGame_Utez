# Balance y revisión de bugs (2026-11-22, recta final paso 6)

La recta final pedía hacer este paso con lo que reporte el equipo jugando el `.exe`. Como el
`.exe` quedó para el final, primero va una revisión propia: valores de juego, los tres niveles
con el monstruo activo, guardar y continuar, y las calidades bajas. Lo que el equipo encuentre en
el `.exe` se agrega aquí abajo.

## Balance: qué cambió y por qué

| Qué | Antes | Ahora | Por qué |
| --- | --- | --- | --- |
| Gasto de la linterna | 4 /s (una batería llena = 25 s) | **1.5 /s** (67 s) | Estaba ajustado para el pasillo de prueba. Hoy el nivel 1 tiene dos plantas y el 3 es un estacionamiento a oscuras: con 2 baterías alcanzaba para **25 s de luz en todo el nivel**. Sigue escasa |
| Batería al empezar cada nivel | 20 (5 s) | **40** (27 s) | Cada nivel empezaba casi a oscuras (la batería no pasa de un nivel a otro) |
| Baterías en el nivel 3 | 1 | **2** (otra en la esquina este, de camino al gabinete) | Es el nivel más oscuro: el estacionamiento no tiene luz hasta el fusible |
| Persecución, Fácil (nivel 1) | 2.35 m/s | **3.0** | El jugador camina a 3.5 y corre a 6. Antes, **caminando te le escapabas en las tres dificultades**. En el nivel 1 todavía te le escapas caminando (es para aprender), pero apenas |
| Persecución, Media (nivel 2) | 2.9 m/s | **3.6** | Más rápido que caminar: hay que correr o esconderse |
| Persecución, Difícil (nivel 3) | 3.5 m/s | **4.2** | Corriendo ganas unos 8 m antes de cansarte (4.5 s de estamina). Después te alcanza: en el estacionamiento hay que cortar la vista con los coches o meterse a un contenedor |

Lo demás quedó igual:
- Monstruo: vista de 10 / 12.5 / 15 m, oído ×0.8 / 1 / 1.25 y espera antes de activarse de
  12 / 8 / 4 s.
- Jugador: estamina de 100 que se gasta a 22/s y se recupera a 14/s.
- Cada batería recarga 40.

**Dónde se cambian:**
- La linterna: `Prefabs/Player/Player.prefab`, componente `FlashlightController`.
- El monstruo: `ScriptableObjects/Enemy/EnemyDifficulty_*.asset`.

Ninguna escena pisa estos valores (comprobado en los tres niveles).

## Revisión

| Prueba | Resultado |
| --- | --- |
| Cada nivel 20 s en Play con el monstruo activo | Sin errores ni avisos en la consola. El monstruo patrulla |
| Guardar y continuar en el nivel 3 | Vuelve a la misma posición con el fusible, el de repuesto no reaparece y la batería es la del guardado |
| Nivel 3 en Muy bajo y Medio | 286 y 346 draw calls, sin errores. Se ve bien sin la niebla volumétrica |
| Menú principal en Muy bajo y Medio | 2 359 y 3 083 draw calls (es el pasillo completo, como el nivel 1) |
| Pausa durante la atrapada | **Bug:** el segundo de la atrapada usa tiempo sin escala y la pausa se abría encima. Ya no se puede pausar ahí |

## Para el equipo, al jugar el `.exe`

Anoten aquí:
- su PC (procesador, tarjeta de video, RAM) y la calidad que eligió el juego;
- dónde se trabó, se cayó o se atoró el jugador o el monstruo;
- si la linterna o la persecución quedaron muy fáciles o muy difíciles, y en qué nivel.
