# Docencia 3 y el Vigilante

> (2026-11-28) Docencia 3 es ahora uno de los cuatro edificios de la explanada (`34-explanada-lobby.md`): es obligatorio, al salir vuelves frente a su puerta y abre el CEDIM. El Vigilante ya no te encuentra escondido.

Antes de activar el gabinete del estacionamiento de `Level_03`, toma el andador y usa la puerta iluminada **DOCENCIA 3**. La visita es opcional. Las dos puertas de evacuación devuelven al inicio del exterior con el inventario de la partida.

## Edificio y recorrido

Docencia 3 comparte la distribución jugable de Docencia 4. La base es el pasillo de `Level_01`, con su vestíbulo, escaleras, aulas, laboratorios, baños y ala de soporte. `CargadorSalas` carga las mismas salas aditivas al acercarse a sus puertas. Los muebles, las luminarias, los reflejos y la navegación de ambas plantas vienen del edificio original.

1. **Registro en el aula 101, planta baja.** Entra por la puerta con mirilla y pisa el registro de brigada. Su indicador se enciende y el mapa señala el laboratorio superior. Las aulas ofrecen espacio para girarte o esperar detrás de una puerta.
2. **Control de evacuación, planta alta.** Regresa hacia el vestíbulo, sube las escaleras y pisa el control dentro del laboratorio de cómputo. Quedan habilitadas las dos salidas.
3. **Evacuación.** Puedes bajar por la escalera principal y cruzar la salida lateral, o seguir por el pasillo superior hasta la puerta señalizada **Salida de emergencia**. Esta puerta devuelve al exterior mediante una transición de escena. Es el atajo cuando el Vigilante ocupa la escalera.

## Mirada, puertas y guardado

- Ver la figura inmoviliza al Vigilante. Al quedar fuera de vista, persigue al jugador por el NavMesh. Sus pisadas son espaciales y el contacto durante la persecución activa la derrota.
- Las puertas del aula 101 y del laboratorio superior tienen cristal entre piezas opacas. El cristal permite verlo y bloquea el contacto. El marco, el zócalo y las puertas opacas cortan la visión. El Vigilante puede empujar una hoja desbloqueada y espera a que termine de abrirse.
- El mapa y los objetivos siguen el registro, el control y la salida. El checkpoint conserva las dos etapas, el inventario, la posición del enemigo y la mirada. Los guardados del antiguo pasillo se retoman en el acceso del edificio, conservando sus objetos y la evacuación si ya estaba activada.

## Edición

**Tools → TurnoNocturno → Docencia 3 → Construir nivel y conectar acceso** regenera `Level_Docencia3` a partir de `Level_01`. Los cambios exclusivos de esta docencia se aplican en la copia de la escena base. Para conservarlos después de regenerar, edita `Dev_SetupDocencia3.cs`. Las salas aditivas se comparten con Docencia 4.

El personaje mantiene sus cuatro mallas, materiales y texturas. Sus fuentes están en [modelar_vigilante.py](../05-arte/docencia3/modelar_vigilante.py). La persecución y las placas se gestionan en `VigilanteMirada.cs`. Los portales utilizan `BuildingPortalDoor`.
