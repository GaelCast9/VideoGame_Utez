# Animaciones: estados del monstruo, la atrapada y las puertas (2026-11-22, recta final paso 5)

En el juego casi todo ya se movía por código, sin clips:
- **El monstruo** (`CriaturaProcedural`): IK de cuatro patas, cabeza que sigue, cola, tentáculos,
  alas, espasmos y ojos.
- **La mano en primera persona** (`ManosPrimeraPersona`): empuña la linterna, va por lo que
  recoges, lanza y usa.
- **El cuerpo** (`CuerpoJugador`): paso, respiración, agacharse.
- **Las puertas** giran y **los carretes de la grabadora** giran al guardar.

Faltaban tres cosas:
1. que los **estados del monstruo** se distinguieran;
2. que **la atrapada** se viera;
3. que **la puerta que abre el monstruo** se sintiera distinta.

## 1. Postura según lo que hace la IA (`CriaturaProcedural`)

Cada estado tiene un peso que entra y sale suave (unos 0.25 s). El de atrapar sigue su propio
reloj.

| Estado | Cómo se ve |
| --- | --- |
| **Ronda** (Wander) | Como antes: camina, mira hacia donde va |
| **Investiga** | Se yergue un poco y **ladea la cabeza para oír**, con pausas en que se queda quieta escuchando |
| **Persigue** | **Se agacha** (20 cm) con el pecho al frente (20°), el cuello estirado y la respiración rápida. Tentáculos y alas agitados |
| **Busca** | **Nariz al piso**, olfatea a tirones y barre a los lados con el cuello |
| **Atrapa** | En 0.3 s **se yergue**; luego **se lanza** con la cadera hacia adelante y **los dos brazos de adelante se despegan del piso y van por el jugador**. Los ojos brillan el doble |

**Arreglo de paso:** la cabeza seguía al jugador en cualquier estado que no fuera la ronda. Buscando
o investigando, el monstruo no sabe dónde estás, y aun así te miraba: te delataba. Ahora solo te
clava la mirada cuando te persigue o te atrapa.

## 2. La atrapada (`Player/AtrapadaJugador.cs`)

Antes, al atraparte salía GAME OVER en el mismo cuadro. Ahora hay un segundo de atrapada:
1. El jugador deja de mandar. Si estaba escondido, lo sacan del escondite.
2. La cámara gira hacia la cabeza del monstruo en un cuarto de segundo.
3. Mientras el monstruo se yergue y se lanza, la imagen tiembla cada vez más y se cierra (el
   campo de visión baja 14°).
4. Llega la pantalla **"TE ENCONTRÓ"**. Congela el tiempo con la cámara así: detrás del velo
   queda el monstruo encima, con los ojos prendidos.

`EnemyBrain.CatchPlayer` ya no llama directo a la pantalla de derrota; lo hace al terminar la
atrapada. El rugido lo sigue poniendo `SonidosJuego` al entrar el estado Catch.

## 3. La puerta que abre el monstruo (`PuertaSala.AbrirPorMonstruo`)

El monstruo no abre: **empuja**.
- La hoja sale disparada en un tercio del tiempo (0.19 s).
- Pega en el tope y **rebota hacia cerrada**, cada vez menos, durante 0.7 s.
- Nunca pasa de abierta, así que no cruza el muro.

Así se sabe quién abrió sin verlo. La puerta que abre el jugador sigue igual (0.55 s, suave).

## Probado en Play

- **Fotos de costado del monstruo** en cada estado, con el cerebro apagado y el estado puesto a
  mano. Se distinguen: al investigar ladea la cabeza, al buscar va con la nariz al piso y al
  atrapar se lanza con los brazos hacia el jugador.
- **La atrapada:**
  - la cámara pasa de mirar la pared a tener al monstruo de frente a 2 m;
  - el campo de visión va de 80° a 66°;
  - la pantalla de derrota llega después de la secuencia.
- **La puerta empujada** acaba exactamente en su tope (0.00°) y queda "abierta del todo" para que
  el monstruo pase.

## Pendiente opcional

La puerta del casillero sigue sin abrirse al esconderte: el modelo trae la hoja en la misma malla.
Para animarla hay que separarla en Blender (`props/01_casilleros.py`). Lo mismo con la tapa del
contenedor del nivel 3.
