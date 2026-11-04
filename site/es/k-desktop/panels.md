# Paneles

Un panel es una ventanita en el escritorio con datos de tu PC: la red, el procesador, la memoria y la tarjeta gráfica,
siempre a la vista. Queda **encima del escritorio y debajo de tus ventanas** (puesto sobre la barra de tareas, delante de ella), nunca se lleva el foco y no sale en Alt + Tab
ni en la barra de tareas. Puedes tener varios, cada uno con sus datos y su aspecto.

1. *Paneles → Nuevo panel*: ya muestra los datos de siempre en dos filas (↑ ↓, CPU, GPU, RAM, VRAM y la temperatura de la
   gráfica) y sale arriba a la derecha del monitor principal.
2. Arrástralo con el ratón, desde cualquier punto, adonde quieras. Recuerda dónde, también en el otro monitor y con otra resolución.
3. El interruptor **En el escritorio** (en la lista o en la cabecera) lo muestra o lo oculta.

## Datos

| Dato | Qué muestra |
|---|---|
| **Subida de red** / **Bajada de red** | Lo que el PC envía y recibe ahora, en kB/s, MB/s o GB/s. |
| **Procesador (CPU)** | Lo ocupado que está el procesador, como lo enseña el Administrador de tareas. |
| **Memoria (RAM)** | La memoria en uso. |
| **Tarjeta gráfica (GPU)** | Lo ocupada que está la gráfica (juegos, vídeo, IA). |
| **Memoria de la gráfica (VRAM)** | La memoria propia de la gráfica en uso. |
| **Temperatura de la gráfica** | En grados; solo con una tarjeta NVIDIA. |
| **Hueco** | Nada: una casilla vacía, para que las columnas queden como quieras. |

*Añadir dato* añade uno (también uno que ya tiene: el segundo puede verse distinto), y los arrastras para cambiar el orden.
En cada uno eliges:

- **Nombre que se ve**: su nombre corto en el panel (CPU, ↑…); vacío, el de siempre.
- **Cómo se ve**: **Solo la cifra**, **Con barra** (una barra fina debajo; en la red, llena es la velocidad más alta del último minuto) o **Con gráfica** (el último minuto, como un área
  pequeña debajo).

## Aspecto

- **Filas**: los datos van en columnas de tantas filas, de arriba abajo. Con 1 van todos en una línea; con tantas como datos,
  uno debajo de otro.
- **Tamaño del texto**, **Color de los nombres**, **Color de las cifras** y **Color del fondo**: *Automático* sigue el tema de
  K-Desktop (los nombres, en su color de acento).
- **Opacidad del fondo**: con 0 % no hay fondo, solo el texto.

Cada cambio se ve en el panel al momento.

## Opciones

- **Se actualiza cada**: de medio segundo a diez segundos (un segundo, si no lo cambias).
- **Bloquear la posición**: no se mueve al arrastrarlo.
- **Dejar pasar los clics** (bloqueado): los clics van a lo que hay debajo, como si no estuviera. Su menú ya no se abre, así
  que se cambia desde aquí.
- **Siempre encima**: encima de todas las ventanas y de la barra de tareas, también de las que suban después. Se esconde solo si un juego o un vídeo ocupa su
  pantalla. Cualquier panel se esconde también mientras *Apagar las pantallas* deja la suya en negro.
- **Llevarlo a la esquina**: vuelve arriba a la derecha del monitor principal, por si se ha perdido.

## Su menú

Con el botón derecho sobre el panel sale su menú: **Bloquear la posición**, **Siempre encima**, **Opacidad del fondo**,
**Editar el panel…** (lo abre aquí) y **Ocultar**. Con *Mostrar el escritorio* (Win + D) sigue a la vista. El menú del icono
de la bandeja también tiene **Paneles**, para mostrar u ocultar cada uno.

## Desde un comando

La acción **Panel** muestra, oculta, bloquea o desbloquea un panel, o todos (*Todos los paneles*): ponle un atajo a *Mostrar
u ocultar* y lo tienes a mano cuando quieras. Los paneles también se exportan e importan (botón derecho en la lista), como los
comandos.

K-Desktop solo lee lo que muestra algún panel, y solo mientras está en el escritorio.
