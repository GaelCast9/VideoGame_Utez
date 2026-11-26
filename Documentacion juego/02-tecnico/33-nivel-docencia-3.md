# Docencia 3 y el Vigilante

Prototipo de un ala del edificio gemelo. Desde `Level_03`, toma el andador entre los edificios y busca el letrero iluminado **DOCENCIA 3**. Entra con **E** o **A** antes de dar corriente al portón del campus.

## Recorrido

1. Entra y lee el prólogo. La reja al fondo está cerrada.
2. Mantén al Vigilante a la vista. Puedes caminar de lado o retroceder mientras lo miras.
3. Al darle la espalda o perderlo detrás de un obstáculo, el Vigilante te persigue. Si te alcanza antes de que lo veas de nuevo, aparece la pantalla de derrota.
4. Pisa la placa para encenderla y abrir la reja. El Vigilante sigue activo. Cruza el pasillo vigilándolo y usa la puerta **SALIDA** para volver al exterior.
5. **Continuar** restaura tu mirada, la posición del Vigilante y el estado de la reja. En partidas anteriores a la persecución, el Vigilante comienza en su posición inicial.

## Archivos y regeneración

- `Level_Docencia3.unity` contiene el pasillo, la placa, la reja y el Vigilante. Las losetas, plafones, muros, puertas y bancas vienen del kit del pasillo de Docencia 4. Las losetas de cada superficie se agrupan en una malla conservando sus UV. El mapa usa el NavMesh de esta ala.
- El personaje tiene cuatro mallas con UV propios: gabardina y capucha, cuero, manos y careta. La careta tiene aberturas en los ojos y la boca. El generador [modelar_vigilante.py](../05-arte/docencia3/modelar_vigilante.py) reproduce los OBJ y las texturas PNG con Python y Pillow. Unity carga los archivos incluidos en el repositorio mediante `Dev_ModeloVigilante.cs`.
- `VigilanteMirada.cs` controla la línea de visión, el avance y la activación de la placa. `GuiaNivel` cambia el objetivo y coloca el marcador del mapa.
- `Level_03.unity` contiene la puerta exterior. Al activar el gabinete eléctrico, la puerta deja de aceptar la entrada para conservar la progresión al portón.
- **Tools → TurnoNocturno → Docencia 3 → Construir nivel y conectar acceso** vuelve a generar el prototipo a partir de `Level_01` y actualiza el acceso del exterior. El generador reemplaza los cambios manuales en `Level_Docencia3`.
