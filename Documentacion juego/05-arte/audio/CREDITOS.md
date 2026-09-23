# Créditos y licencias del sonido

Todo lo que suena en *Turno Nocturno: UTEZ* sale de tres lugares: **Kenney** (dominio público),
**Mixkit** (licencia gratuita que permite videojuegos) y unos pocos **sintetizados** por nosotros.
Los originales, tal cual se descargaron y con su licencia, están en `descargas/`; lo que entra a
Unity lo prepara `preparar.py` (ver `LEEME.md`).

Para la pantalla de créditos del juego basta con:

> Efectos de sonido: Kenney (kenney.nl, CC0) y Mixkit (mixkit.co).

(Ninguna de las dos lo exige; se agradece.)

---

## 1. Kenney — CC0 (dominio público)

Licencia: [CC0 1.0](http://creativecommons.org/publicdomain/zero/1.0/). Se pueden usar,
cambiar y redistribuir para lo que sea, sin pedir permiso ni dar crédito. La licencia viene en
`descargas/kenney/<paquete>/License.txt`.

| Paquete | Página | Lo que se usó → archivo en Unity (`Assets/_Project/Audio/…`) |
| --- | --- | --- |
| Impact Sounds 1.0 | [kenney.nl/assets/impact-sounds](https://kenney.nl/assets/impact-sounds) | `footstep_concrete_000–004` → `Jugador/Paso_Loseta_1–5` · `footstep_wood_000–004` → `Jugador/Paso_Madera_1–5` (de reserva: no hay pisos de madera) · `impactSoft_heavy_000–002` → `Monstruo/Paso_Carne_1–3` · `impactMetal_light_000` → `Mundo/Porton_Cerrado` · `impactBell_heavy_001` → `Tension/Fin_Nivel` · los golpes por material → `Impactos/` (abajo) |
| RPG Audio | [kenney.nl/assets/rpg-audio](https://kenney.nl/assets/rpg-audio) | `cloth1–4`, `handleSmallLeather` → `Jugador/Recoger_1–5` · `clothBelt` → `Jugador/Guardar` · `metalLatch` → `Mundo/Casillero_Pestillo` y `Mundo/Puerta_Cerrada_2` · `metalClick` → `Mundo/Puerta_Cerrada_1` · `doorOpen_1/2` → `Mundo/Puerta_Abre_2/3` · `doorClose_1/2/4` → `Mundo/Puerta_Cierra_2/3/4` · `creak1–3` → `Ambiente/Susto_Rechinido_1–3` · `bookPlace1–3` → `Impactos/Libro_4–6` |
| Interface Sounds 1.0 | [kenney.nl/assets/interface-sounds](https://kenney.nl/assets/interface-sounds) | `click_001–003` → `UI/Clic_1–3` · `open_001`, `close_001` → `UI/Abrir`, `UI/Cerrar` · `switch_001–003` → `UI/Cambiar_1–3` · `tick_001` → `UI/Tick` · `error_004` → `UI/Error` · `confirmation_001` → `UI/Confirmar` · `drop_001` → `UI/Soltar` · `glitch_002` → `Mundo/Panel_Negado` |

Golpes de los lanzables (`Impactos/<Material>_1–3`, todos de Impact Sounds):

| Material | Archivos de Kenney | Lanzables |
| --- | --- | --- |
| Vidrio | `impactGlass_heavy_000–002` | Matraz |
| Ceramica | `impactPlate_medium_000–002` | Taza |
| MetalLigero | `impactMetal_light_000–002` | Grapadora |
| Metal | `impactMetal_medium_000–001`, `impactMetal_heavy_000` | Llave inglesa, engrane |
| Lata | `impactTin_medium_000–002` | Lata |
| Plastico | `impactGeneric_light_000–002` | Teclado |
| Piedra | `impactMining_000–002` | Piedra (y el proyectil viejo del sandbox) |
| Ladrillo | `impactMining_003–004`, `impactPunch_heavy_000` | Ladrillo |
| Libro | `impactSoft_medium_000–002` (+ `bookPlace1–3` de RPG Audio) | Libro |

---

## 2. Mixkit — Mixkit Sound Effects Free License

Licencia: [mixkit.co/license](https://mixkit.co/license/#sfxFree) (revisada el 2026-09-18). Lo
que dice, en corto:

- **Sí:** usarlos gratis en proyectos comerciales y no comerciales, **videojuegos incluidos**;
  cambiarlos (recortar, nivelar, hacer bucles); el juego terminado los lleva dentro.
- **Crédito:** no se exige.
- **No:** redistribuir el sonido **por sí solo**, como banco de sonidos, dentro de una
  herramienta o plantilla, **"o con archivos fuente"**; decir que son nuestros o registrarlos
  en un servicio de derechos (tipo Content ID).

> **Ojo si el proyecto se sube a un repositorio público** (hoy la carpeta no es un repositorio
> git): el proyecto de Unity son "archivos fuente", y llevaría dentro los WAV de Mixkit. Para
> no romper la licencia: repositorio **privado**, o dejar fuera de git los archivos de Mixkit
> (los `.wav` de `Assets/_Project/Audio/{Jugador,Mundo,Ambiente,Monstruo,Tension}`; los `.ogg`
> son de Kenney y `SFX/` es nuestro) y regenerarlos con `preparar.py`. El `.exe` del juego sí
> los puede llevar. Tampoco se publica `descargas/`.

Los 46 sonidos, por su número en Mixkit. El enlace baja el WAV original (el mismo que está en
`descargas/mixkit/<número>_<nombre>.wav`):

| Mixkit | Qué es | En Unity (`Assets/_Project/Audio/…`) | Original |
| --- | --- | --- | --- |
| 189 | puerta de madera cierra | `Mundo/Puerta_Cierra_1` | [wav](https://assets.mixkit.co/active_storage/sfx/189/189.wav) |
| 195 | puerta rechina abre | `Mundo/Puerta_Abre_1` | [wav](https://assets.mixkit.co/active_storage/sfx/195/195.wav) |
| 196 | portazo | `Mundo/Puerta_Portazo` | [wav](https://assets.mixkit.co/active_storage/sfx/196/196.wav) |
| 197 | golpes en una puerta | `Ambiente/Susto_Golpes` | [wav](https://assets.mixkit.co/active_storage/sfx/197/197.wav) |
| 200 | portón industrial | `Mundo/Porton_Abre` | [wav](https://assets.mixkit.co/active_storage/sfx/200/200.wav) |
| 201 | puerta metálica cierra | `Mundo/Casillero_Cierra` | [wav](https://assets.mixkit.co/active_storage/sfx/201/201.wav) |
| 307 | monstruo: chillido | `Monstruo/Grito_2` | [wav](https://assets.mixkit.co/active_storage/sfx/307/307.wav) |
| 337 | crujido del piso | `Ambiente/Susto_Crujido` | [wav](https://assets.mixkit.co/active_storage/sfx/337/337.wav) |
| 489 | tensión: latido de persecución | `Tension/Cama_Persecucion` | [wav](https://assets.mixkit.co/active_storage/sfx/489/489.wav) |
| 493 | latido rápido | `Jugador/Latido_Fuerte` | [wav](https://assets.mixkit.co/active_storage/sfx/493/493.wav) |
| 495 | latido medio | `Jugador/Latido_1`, `Jugador/Latido_2` | [wav](https://assets.mixkit.co/active_storage/sfx/495/495.wav) |
| 565 | tensión: tambor | `Tension/Golpe_Susto` | [wav](https://assets.mixkit.co/active_storage/sfx/565/565.wav) |
| 820 | herramienta cae | `Ambiente/Susto_Herramienta` | [wav](https://assets.mixkit.co/active_storage/sfx/820/820.wav) |
| 910 | zumbido de lámparas | `Mundo/Lamparas_Zumbido` | [wav](https://assets.mixkit.co/active_storage/sfx/910/910.wav) |
| 1172 | viento interior frío | `Ambiente/Viento_Interior` | [wav](https://assets.mixkit.co/active_storage/sfx/1172/1172.wav) |
| 1275 | aullido de viento interior | `Ambiente/Aullido_Interior` | [wav](https://assets.mixkit.co/active_storage/sfx/1275/1275.wav) |
| 1489 | whoosh de aire | `Jugador/Lanzar_1` | [wav](https://assets.mixkit.co/active_storage/sfx/1489/1489.wav) |
| 1534 | puerta metálica corre | `Mundo/Casillero_Abre` | [wav](https://assets.mixkit.co/active_storage/sfx/1534/1534.wav) |
| 1808 | interruptor eléctrico | `Mundo/Panel_Interruptor` | [wav](https://assets.mixkit.co/active_storage/sfx/1808/1808.wav) |
| 1879 | goteo de lavabo | `Ambiente/Goteo` | [wav](https://assets.mixkit.co/active_storage/sfx/1879/1879.wav) |
| 1956 | monstruo: gruñido calmo | `Monstruo/Grune_1` | [wav](https://assets.mixkit.co/active_storage/sfx/1956/1956.wav) |
| 1957 | monstruo: gruñido salvaje | `Monstruo/Grune_4` | [wav](https://assets.mixkit.co/active_storage/sfx/1957/1957.wav) |
| 1963 | monstruo: grito | `Monstruo/Grito_1` | [wav](https://assets.mixkit.co/active_storage/sfx/1963/1963.wav) |
| 1966 | monstruo: gruñido | `Monstruo/Grune_2` | [wav](https://assets.mixkit.co/active_storage/sfx/1966/1966.wav) |
| 1973 | monstruo: gruñido zombi | `Monstruo/Grune_3` | [wav](https://assets.mixkit.co/active_storage/sfx/1973/1973.wav) |
| 1974 | monstruo: paso gigante | `Monstruo/Paso_2` | [wav](https://assets.mixkit.co/active_storage/sfx/1974/1974.wav) |
| 1975 | monstruo: paso | `Monstruo/Paso_1` | [wav](https://assets.mixkit.co/active_storage/sfx/1975/1975.wav) |
| 1978 | monstruo: respiración | `Monstruo/Respira_3` | [wav](https://assets.mixkit.co/active_storage/sfx/1978/1978.wav) |
| 2132 | zumbido eléctrico bajo | `Mundo/Panel_Zumbido` | [wav](https://assets.mixkit.co/active_storage/sfx/2132/2132.wav) |
| 2232 | respiración agitada | `Jugador/Respiracion_Agitada` | [wav](https://assets.mixkit.co/active_storage/sfx/2232/2232.wav) |
| 2233 | monstruo: jadeo | `Monstruo/Jadeo` | [wav](https://assets.mixkit.co/active_storage/sfx/2233/2233.wav) |
| 2234 | monstruo: respiración aterradora | `Monstruo/Respira_2` | [wav](https://assets.mixkit.co/active_storage/sfx/2234/2234.wav) |
| 2235 | monstruo: rugido al atrapar | `Monstruo/Atrapa` | [wav](https://assets.mixkit.co/active_storage/sfx/2235/2235.wav) |
| 2240 | monstruo: respiración pesada | `Monstruo/Respira_1` | [wav](https://assets.mixkit.co/active_storage/sfx/2240/2240.wav) |
| 2482 | ambiente de terror | `Ambiente/Ambiente_Terror` | [wav](https://assets.mixkit.co/active_storage/sfx/2482/2482.wav) |
| 2484 | tensión: transición | `Tension/Inicio_Persecucion` | [wav](https://assets.mixkit.co/active_storage/sfx/2484/2484.wav) |
| 2500 | ambiente de tumba | `Ambiente/Ambiente_Tumba` | [wav](https://assets.mixkit.co/active_storage/sfx/2500/2500.wav) |
| 2579 | interruptor de luz | `Jugador/Linterna_Clic_2` | [wav](https://assets.mixkit.co/active_storage/sfx/2579/2579.wav) |
| 2582 | clic de interruptor | `Jugador/Linterna_Clic_1` | [wav](https://assets.mixkit.co/active_storage/sfx/2582/2582.wav) |
| 2602 | encendido eléctrico | `Mundo/Panel_Encendido` | [wav](https://assets.mixkit.co/active_storage/sfx/2602/2602.wav) |
| 2605 | whoosh rápido | `Jugador/Lanzar_2` | [wav](https://assets.mixkit.co/active_storage/sfx/2605/2605.wav) |
| 2630 | tensión: barrido final | `Tension/Fin_Partida` | [wav](https://assets.mixkit.co/active_storage/sfx/2630/2630.wav) |
| 2839 | llaves caen | `Ambiente/Susto_Llaves` | [wav](https://assets.mixkit.co/active_storage/sfx/2839/2839.wav) |
| 2842 | llave en la cerradura | `Mundo/Puerta_Llave` | [wav](https://assets.mixkit.co/active_storage/sfx/2842/2842.wav) |
| 2858 | clic metálico | `Jugador/Bateria_Clic` | [wav](https://assets.mixkit.co/active_storage/sfx/2858/2858.wav) |
| 3096 | grabadora: botón | `Mundo/Grabadora_Boton` | [wav](https://assets.mixkit.co/active_storage/sfx/3096/3096.wav) |

Lo que `preparar.py` les hizo (recortar el silencio del principio, cortar, nivelar, pasar a
mono lo que suena en 3D, volver bucle los ambientes) está en su tabla `MIXKIT_A_UNITY`.

---

## 3. Sintetizados (nuestros)

`sintetizar.py` (Python puro, sin librerías) generó los 24 WAV de `Assets/_Project/Audio/SFX/`
antes de que hubiera descargas. Siguen en uso los de la grabadora del punto de guardado
(`Grabadora_Motor`, `Grabadora_Zumbido`, `Grabadora_Fin`; el arranque ahora es el botón de
Mixkit 3096). Los `Impacto_*` quedaron de reserva: desde la ronda 7 los lanzables suenan con los
golpes de Kenney. Son nuestros: sin licencia de terceros.

`sintetizar_susto.py` (ronda 8) hace los dos del susto de ver al monstruo:
`Tension/Avistamiento_Golpe.wav` (subgrave que cae de 72 a 38 Hz, con chasquido y retumbe) y
`Tension/Avistamiento_Zumbido.wav` (dos tonos agudos que baten, el pitido de oído). También son
nuestros.
