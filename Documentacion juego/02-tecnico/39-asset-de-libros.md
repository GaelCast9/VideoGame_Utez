# El asset de libros (2026-12-03)

Los `Estante.prefab` del kit del campus salían vacíos: son una rejilla abierta de **cuatro postes
de 3 cm y cuatro tablas**, sin nada encima. En la Biblioteca, con 238 estantes, se notaba muchísimo.

Lo genera `Tools → TurnoNocturno → Props → 1 - Generar el asset de libros`
([`Editor/Dev_LibrosAsset.cs`](../../TurnoNocturnoUTEZ/Assets/_Project/Scripts/Editor/Dev_LibrosAsset.cs)),
y se puede volver a correr cuando se quiera: reescribe las mismas mallas, así que no rompe las
referencias de los prefabs ni de las escenas.

## Qué deja en el proyecto

| Asset | Qué es |
| --- | --- |
| `Art/Prefabs/Props/Libros_Hilera.prefab` | **Una hilera:** 1.00 × 0.30 × 0.20 m de libros de pie, el lomo hacia +z y el pivote en el centro de la huella, sobre la tabla. Para poner a mano en cualquier estante |
| `Art/Prefabs/Props/Libros_Rejilla.prefab` | **Una rejilla:** las 4 hileras de UNA cara de un estante de 1.95 m, en una sola malla y con un solo collider |
| `Art/Models/Libros/Mesh_Libros_*_A..D.asset` | 4 variantes de cada una. Cambian anchos, alturas, huecos, libros inclinados y montones tumbados; la **D** va medio vacía |
| `Art/Textures/Props/Tex_Prop_Libros.png` | 12 columnas de color: arriba la tapa, abajo el papel. 96 × 16 px, Point y **sin mipmaps** |
| `Art/Materials/Props/Mat_Prop_Libros.mat` | URP Lit con esa textura. **Uno solo para todos los libros** |

## Las tres decisiones que importan

**El color va en las UV, no en el material.** Doce colores de tapa serían doce materiales y doce
llamadas de dibujo por estante. Aquí cada cara del libro apunta a la columna que le toca de la
textura: el lomo y las dos tapas a la mitad de arriba (el color), el corte de las hojas y el canto
superior a la de abajo (el papel). **Un material, una llamada de dibujo por cara de estante.**

**Una malla por cara de estante, no una por tabla.** La rejilla trae las cuatro hileras de golpe:
4 veces menos objetos y un solo collider. En la Biblioteca son 413 objetos en vez de ~1 600.

**Los libros no tiran sombra** (`ShadowCastingMode.Off`). El nivel solo tiene 4 luces con sombra y
URP ya avisa de que no le cabe una más en el atlas de 1024.

## El collider es gameplay, no decoración

El estante abierto dejaba pasar un rayo **entre tabla y tabla**: un hueco de 48 cm a la altura del
pecho. Así que "las filas de estanterías cortan la línea de vista" (el refugio del nivel, §1 de
[`38-nivel-biblioteca.md`](38-nivel-biblioteca.md)) era verdad solo a medias, y con el Velador
buscando la linterna eso se nota. El `BoxCollider` de los libros tapa el hueco y ahora sí corta.

**El NavMesh no lo tocan** (1690 triángulos antes y después de poner los libros): el
`Estante.prefab` ya traía su propio `BoxCollider`, así que por dentro de las hileras nunca se pudo
caminar. Los libros solo tapan la vista. Lo que sí lo cambió un poco fueron los carritos del
desorden, que llegaron después y sí son estorbos: 1774 triángulos.

## Medidas, por si alguien cambia el modelo del estante

Las tablas del `Estante.prefab` (1.80 m de alto, 0.40 de fondo, 0.90 de ancho) tienen la cara de
arriba en **y = 0.151, 0.631, 1.111 y 1.591**, y miden 2.2 cm. Están en `Dev_LibrosAsset.Tablas`
como fracción del alto, y de ahí sale todo lo demás. Si alguien cambia el modelo, hay que volver a
medirlas o los libros van a flotar.

La rejilla está hecha para un estante de **1.95 m** (el de la Biblioteca). Para otro alto se ponen
hileras sueltas, que es justo lo que hace `Dev_SetupBiblioteca.LlenarEstantes` con los estantes
bajos de la hemeroteca.

## Para ponerlos en otro nivel

A mano: arrastra `Libros_Hilera` sobre la tabla, con el lomo mirando al pasillo. Por script, el
patrón está en `Dev_SetupBiblioteca.LlenarEstantes`: mide la caja del estante, descarta la cara que
da a un muro con un rayo de 40 cm, escoge variante por la posición (así no cambia al regenerar) y
deja **uno de cada seis vacío**.
