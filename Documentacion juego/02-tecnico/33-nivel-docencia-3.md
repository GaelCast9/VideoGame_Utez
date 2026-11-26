# Docencia 3 y el Vigilante

Prototipo de un ala del edificio gemelo. Desde `Level_03`, toma el andador entre los edificios y busca el letrero iluminado **DOCENCIA 3**. Entra con **E** o **A** antes de dar corriente al portón del campus.

## Recorrido

1. Entra y lee el prólogo. La reja al fondo está cerrada.
2. Quédate en el andén rojo de la derecha. Mira al torso del Vigilante para atraerlo hacia la placa. Si apartas la vista o hay un muro entre ambos, se detiene.
3. Si te alcanza en su trayectoria, aparece la pantalla de derrota. Desde el andén tienes espacio para seguirlo con la cámara.
4. Cuando pisa la placa, esta se ilumina y la reja se abre. Usa la puerta **SALIDA** para volver al inicio del nivel exterior con el inventario de la partida.
5. Si guardas después de abrir la reja, **Continuar** restaura la placa activada y la reja abierta. Un guardado anterior a la activación vuelve a colocar al Vigilante al fondo de su carril.

## Archivos y regeneración

- `Level_Docencia3.unity` contiene el pasillo, la placa, la reja y el Vigilante. Las losetas, plafones, muros, puertas y bancas vienen del kit del pasillo de Docencia 4. Las losetas de cada superficie se agrupan en una malla conservando sus UV. El mapa usa el NavMesh de esta ala.
- El personaje tiene cuatro mallas con UV propios: gabardina y capucha, cuero, manos y careta. La careta tiene aberturas en los ojos y la boca. El generador [modelar_vigilante.py](../05-arte/docencia3/modelar_vigilante.py) reproduce los OBJ y las texturas PNG con Python y Pillow. Unity carga los archivos incluidos en el repositorio mediante `Dev_ModeloVigilante.cs`.
- `VigilanteMirada.cs` controla la línea de visión, el avance y la activación de la placa. `GuiaNivel` cambia el objetivo y coloca el marcador del mapa.
- `Level_03.unity` contiene la puerta exterior. Al activar el gabinete eléctrico, la puerta deja de aceptar la entrada para conservar la progresión al portón.
- **Tools → TurnoNocturno → Docencia 3 → Construir nivel y conectar acceso** vuelve a generar el prototipo a partir de `Level_01` y actualiza el acceso del exterior. El generador reemplaza los cambios manuales en `Level_Docencia3`.
