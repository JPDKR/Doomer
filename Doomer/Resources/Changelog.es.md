# Historial de cambios

Se muestra en Ayuda > Acerca de Doomer. Es la traducción de Changelog.md: los dos tienen las mismas versiones, de la más nueva a la más vieja.

## 1.26.0 - 2026-12-30
- Un batch nuevo sin imagen usa como ícono la pantalla de título de su WAD, si tiene una.
- Click derecho en un WAD > Usar pantalla de título como imagen hace lo mismo con los que ya tienes.

## 1.25.0 - 2026-12-30
- El aviso de actualización muestra las novedades desde la versión que tienes.
- La barra de estado muestra cuánto se descargó de una actualización.
- Ayuda > Buscar actualizaciones busca una versión nueva sin tener que reiniciar Doomer.

## 1.24.0 - 2026-12-30
- Al agregar un batch se completa el IWAD según los mapas del WAD: DOOM o Doom II. Se puede cambiar, y si ya elegiste uno no se toca.
- Un WAD cuyo batch usa un archivo que ya no está en el disco (incluido el source port) lo avisa en su botón, y muestra cuál es al pasar el mouse por encima.

## 1.23.1 - 2026-12-30
- La lista carga mucho más rápido cuando los íconos son imágenes grandes: Doomer los guarda reducidos en lugar de leerlos enteros cada vez.
- Editar un batch de DSDA Doom con -file en los argumentos ya no abre un formulario vacío.
- Una URL de Doom Wiki que contiene "%~" ya no impide que arranque el juego.

## 1.23.0 - 2026-12-30
- Doomer se abre con el tamaño y la posición que tenía la ventana al cerrarla.
- Biblioteca > Jugar uno al azar (Ctrl+R) elige uno de los WADs de la lista, según la búsqueda y los filtros.
- Se puede arrastrar un .wad, .pk3 o .pk7 a la ventana para agregar su batch, como ya se podía con los archivos comprimidos.
- Cerrar el formulario de batch sin guardar pregunta antes si cambiaste algo.

## 1.22.2 - 2026-12-30
- Un batch ya no toma el favorito y el historial que dejó con su nombre otro eliminado fuera de Doomer.
- Los batches se ejecutan en su propia carpeta, como al hacerles doble clic, así funcionan los escritos a mano con rutas relativas.
- Cuando un juego falla con una lista larga de errores, se muestran solo los últimos, para que el mensaje entre en la pantalla.
- Una actualización espera a que se cierre el juego o la ventana que está abierta, en lugar de cerrar Doomer.
- La tecla + también suma una partida en los teclados en inglés.
- El tiempo jugado ya no incluye el tiempo que la computadora estuvo suspendida.

## 1.22.1 - 2026-12-29
- El instalador también está en español.

## 1.22.0 - 2026-12-29
- Doomer guarda cuánto tiempo jugaste cada WAD. Se ve al pasar el mouse por encima, y se puede ordenar la lista por él.
- Doomer ya no se congela mientras mueve un WAD grande a otro disco.

## 1.21.0 - 2026-12-29
- Eliminar el batch de un WAD lo manda a la Papelera de reciclaje, junto con su imagen.
- Se pueden usar imágenes WebP como íconos.
- La búsqueda ignora los acentos: "musica" encuentra "Música".
- Un lanzamiento que falla ya no cuenta como haber jugado el WAD.
- Editar un batch escrito a mano ya no pierde los argumentos que están antes de las rutas, ni confunde DSDA Doom con GZDoom por ellos.
- Guardarlo ya no reemplaza otra línea, como un "copy", en lugar del comando.
- Se entienden los batches con rutas sin comillas, opciones en otro orden, "start" o líneas unidas con "^".

## 1.20.0 - 2026-12-29
- Nuevo filtro en el menú Ver para mostrar solo los WADs con página de Doom Wiki.

## 1.19.1 - 2026-12-29
- Si el archivo de favoritos e historial está dañado, se copia antes de guardar algo encima, y se avisa.
- Abrir Doomer cuando ya está abierto muestra su ventana en lugar de abrir una segunda, que podía hacer perder cambios.
- Un batch con "pause" ya no queda en ejecución para siempre, y se muestran sus errores.
- Doomer arranca con la configuración predeterminada, y lo avisa, cuando no se puede abrir el archivo de configuración.
- Los .pk7 que vienen en un archivo comprimido junto al WAD también se agregan como archivos extra.
- No se puede guardar un batch nuevo encima de uno cuyo juego está abierto.
- Los instaladores de actualizaciones anteriores se borran de la carpeta temporal, y actualizar la lista ya no va ocupando memoria.
- Los errores inesperados se guardan en un registro, y Doomer te deja seguir usándolo cuando es posible.

## 1.19.0 - 2026-12-29
- Nuevo menú Biblioteca con Actualizar lista, Marcar todos como favoritos y Marcar todos como completados. En Ver quedan solo los filtros.
- Nuevo menú Ayuda con los atajos de teclado y Acerca de Doomer, que muestra los cambios de cada versión.

## 1.18.0 - 2026-12-28
- Nuevo menú Ver con los filtros Favoritos y Ocultar completados. Se pone dorado mientras alguno está activo.
- Se pueden marcar o desmarcar todos los WADs a la vez como favoritos o completados.

## 1.17.2 - 2026-12-23
- El cambio de idioma se aplica a toda la app sin reiniciarla.
- Los botones Agregar del formulario de batch ya no cortan su texto en español.

## 1.17.1 - 2026-12-23
- Solo cambios internos.

## 1.17.0 - 2026-12-23
- El fondo del botón de cada WAD se llena con el color principal de su ícono.
- El ancho y el alto de los íconos mantienen su proporción en Configuración, y por defecto son de 120 x 90.

## 1.16.0 - 2026-12-22
- Nuevo botón en Configuración para restablecer el tamaño y el margen de los íconos.
- Los íconos mantienen su proporción al ajustarse al botón.

## 1.15.0 - 2026-12-21
- Todo se puede hacer desde el teclado. Presiona F1 para ver los atajos.
- El WAD seleccionado tiene un borde blanco mientras usas el teclado.

## 1.14.0 - 2026-12-21
- Una actualización que rechazas sigue disponible desde la versión en la barra de estado.

## 1.13.0 - 2026-12-21
- La búsqueda se puede limpiar con un botón o con Esc.
- Al iniciar un WAD con 0 partidas, su contador pasa a 1.

## 1.12.0 - 2026-12-10
- Haz clic en el contador de partidas de un WAD para sumar una, o clic derecho para volverlo a 0.
- La lista de IWADs siempre ofrece DOOM, Doom II, TNT y The Plutonia Experiment.
- La carpeta de un archivo comprimido importado puede tener un nombre distinto al de su batch.
- Se corrigió el espacio vacío que quedaba al final de la lista después de minimizar la ventana.

## 1.11.1 - 2026-12-01
- Iniciar un WAD ya no cambia su contador de partidas, que se ajusta a mano.

## 1.11.0 - 2026-11-03
- Cada WAD lleva la cuenta de las veces que se jugó.
- Los batches con acentos o % en sus rutas se inician correctamente.
- Al editar un batch escrito a mano se conservan las líneas que no escribe Doomer.
- No se puede editar ni borrar un batch mientras su juego está abierto.
- Si falla el guardado de un batch, los archivos que movió o reemplazó vuelven a su lugar.
- Un batch nuevo guardado sobre otro ya no hereda su ícono, sus marcas ni su contador.
- Se borra la carpeta extraída de un archivo comprimido si la importación se cancela o falla.
- Un archivo de configuración dañado ya no impide que la app se inicie.
- Las descargas de imágenes tienen un límite de 20 MB, y las que se traban se cancelan.

## 1.10.0 - 2026-10-28
- Los WADs se pueden marcar como completados, y los completados se pueden ocultar de la lista.
- Doomer se minimiza mientras juegas y vuelve cuando se cierra el juego.
- Los favoritos siguen el orden elegido en lugar de ir siempre primero.

## 1.9.1 - 2026-10-27
- Se aceptan direcciones de Doom Wiki con espacios.
- Un mensaje explica por qué la lista está vacía cuando no hay favoritos para mostrar.

## 1.9.0 - 2026-10-27
- Nuevo filtro para ver solo tus favoritos.

## 1.8.0 - 2026-10-27
- Los favoritos muestran una estrella en la que puedes hacer clic para marcarlos o desmarcarlos.
- Cada WAD puede tener su página de Doom Wiki, que se abre desde su menú o su ícono de globo.

## 1.7.0 - 2026-10-27
- El IWAD de cada juego se puede definir en Configuración y elegir por su nombre.
- El botón de un WAD muestra un indicador de carga mientras se inicia su juego.

## 1.6.11 - 2026-10-22
- Los batches pueden tener argumentos adicionales, como -skill 4 o -complevel 9.
- Al editar un batch se puede cambiar su nombre y reemplazar su imagen.
- Los archivos extra de un WAD se mueven con él, y se actualizan los otros batches que los usan.
- Una imagen elegida con Examinar se copia en lugar de moverse.
- Un juego que ya está abierto no se vuelve a iniciar.
- Configuración revisa las extensiones de archivo antes de guardar.
- Se borran las imágenes temporales que quedaban sin usar.

## 1.6.0 - 2026-10-21
- El archivo de configuración se organiza en ports, carpetas e interfaz. Los anteriores se convierten automáticamente.

## 1.5.1 - 2026-10-21
- Los menús contextuales usan el tema oscuro.

## 1.5.0 - 2026-10-21
- Los WADs se pueden ordenar por nombre o por última vez jugado, y marcar como favoritos.
- Los juegos se inician sin una ventana de consola. Si un batch falla, se muestra su error.
- Los batches pueden tener varios plugins, elegidos de la carpeta de plugins.
- El IWAD se puede elegir de una lista.
- Se pueden soltar archivos comprimidos en la ventana principal, y archivos extra en su lista.
- Se agregaron Cambiar imagen, Abrir carpeta del WAD y Duplicar al menú del clic derecho de los WADs.
- Las actualizaciones se verifican antes de instalarse, y se puede omitir una versión.

## 1.4.0 - 2026-10-21
- Los archivos extra se manejan en una lista, con botones para agregarlos y quitarlos.

## 1.3.0 - 2026-10-15
- La app está disponible en español, y el idioma se puede elegir en Configuración.
- Los WADs se cargan en segundo plano, así la ventana no se congela.
- Los batches pueden cargar archivos extra, como parches .deh y .bex.
- Los batches con archivos .pk3 o .pk7 siempre usan GZDoom.
- La barra de estado muestra la versión de la app.

## 1.2.1 - 2026-10-14
- El instalador muestra a Dekar como editor.

## 1.2.0 - 2026-10-13
- Se pueden crear batches a partir de un archivo .zip, .rar o .7z.
- La imagen de un batch se puede descargar de una dirección o pegar con Ctrl+V.
- Configuración se abre desde un botón con un engranaje.

## 1.1.3 - 2026-10-07
- Los WADs se mueven a una carpeta a tu elección al guardar un batch.
- Los botones Examinar del formulario de batch están alineados con sus cuadros de texto.

## 1.1.2 - 2026-10-07
- Sin cambios respecto de la 1.1.0.

## 1.1.0 - 2026-10-06
- Primera versión con instalador. Desde entonces la app se actualiza sola.
- Lista de WADs con sus íconos, búsqueda y tema oscuro.
- Los batches se pueden crear, editar y borrar desde la app, con su imagen.
- Compatible con GZDoom y DSDA Doom.
- Pantalla de configuración para los ejecutables y las carpetas.
