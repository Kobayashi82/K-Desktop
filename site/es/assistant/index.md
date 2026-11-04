# El asistente

El asistente es el propio K-Desktop: le hablas o le escribes con naturalidad y lo hace, con tus comandos y sus
herramientas. «Vacía la papelera, para la música y abre YouTube», «¿qué tengo mañana?», «avísame cuando acabe la
descarga».

No tiene personaje en el escritorio: lo que está haciendo (escuchando, pensando, usando una herramienta…) sale en el OSD
y en *Panel → Asistente*. Va en un proceso aparte, sin permisos de administrador.

> [!NOTE]
> El módulo Asistente es opcional. Mientras está apagado, K-Desktop no carga nada de él y funciona exactamente igual que
> sin él.

## Activarlo

1. *Opciones → Asistente →* **Activar el módulo Asistente**.
2. La primera vez, K-Desktop pregunta si descarga su voz (por defecto Paradee, unos pocos megas). Si dices que no, no se
   descarga nada: contesta por escrito hasta que descargues una voz en [Voz](voice.md).
3. En [Cerebro](brain.md), elige el modelo con el que piensa (o descarga uno).
4. En *Opciones → Asistente → Cómo le hablas*, dale una o varias **palabras de activación** y una **tecla para hablarle**.

## Opciones → Asistente

![Opciones → Asistente](../../images/es/assistant-settings.png)

- **Activar el módulo Asistente**, y cómo está.
- **Dónde estás**: para el tiempo cuando no se dice el sitio.
- **Preguntar antes de hacer algo**: nunca, solo lo arriesgado (energía, scripts…) o también la primera vez.
- **Cómo le hablas**: sus palabras de activación y su tecla para hablarle. Puede tener varias: **Añadir** una de las
  grabadas (una de tus comandos dice *(Comandos de K-Desktop)* y pasa al asistente) o grabar una nueva; la ✕ de cada una
  la deja para nadie. Una palabra grabada es de un solo dueño: tus comandos, el asistente o nadie. Si una de sus palabras
  está apagada en *Palabras de activación*, o la escucha continua está apagada, lo avisa. Con la voz de K-Desktop
  apagada, el asistente tampoco escucha.
- **Personalidad → Editar**: las instrucciones que recibe su IA, en una ventana propia. *Restablecer* vuelve a
  poner el de K-Desktop; *Guardar* se queda con el tuyo.

Cerebro, voz, *Lo que sabe* (memoria, notas y documentos) y herramientas tienen su propia página en el mismo grupo.

## Panel → Asistente

![Panel → Asistente](../../images/es/assistant-panel.png)

- Cómo está, qué está haciendo y su modelo, en una línea.
- **Opciones**, **Liberar el cerebro** (solo cuando hay algo en la gráfica) y **Deshabilitar**: no escucha ni contesta
  hasta que lo vuelvas a **Habilitar**, y sus modelos (el del cerebro y el de la voz) salen de la memoria y de la
  gráfica; el módulo sigue activo, y se vuelven a cargar al habilitarlo y hablarle. Para apagarlo
  todo, *Opciones → Asistente → Activar el módulo Asistente*.
- Su **chat**, escrito o hablado, con un botón para *Parar*.
- Su **Actividad**: lo que ha hecho, con deshacer.
- Los detalles técnicos: su proceso, memoria y procesador, **Reiniciar** y **Ver el registro**.

## Cómo hablarle

| Cómo | |
|---|---|
| **Sus palabras** | Di una y después la orden |
| **Su tecla** | Mantenla pulsada y habla |
| **Escribiendo** | El chat de *Panel → Asistente*, la ventana de chat, o la caja que abre *Asistente: preguntar* sin texto |
| **Móvil** | La pestaña *Asistente* de la app web, escrito o hablado |
| **Telegram** | Por escrito o con notas de voz, que contesta con su voz (mira [Telegram](../k-desktop/telegram.md)) |
| **Comandos** | *Asistente: preguntar* le manda un texto; la respuesta se puede decir, pegar sobre lo seleccionado, copiar, enseñar en una hoja o guardar en `{resultado}` |

## Qué pasa cuando le pides algo

1. Primero las **frases fijas**, sin IA: «¿qué hora es?», «pon un temporizador de 10 minutos», «recuerda que…», «abre
   youtube.com», «¿qué suena?», «el tiempo mañana», «libera el cerebro»… Contestan al momento.
2. **Tus comandos**: si lo que dices nombra claramente uno de tus comandos, se ejecuta.
3. Si no, contesta **la IA**, eligiendo entre sus [herramientas](tools.md) las que encajan. Varias cosas en una orden se
   hacen una detrás de otra.

Lo arriesgado (cerrar programas, borrar archivos, apagar) pregunta antes con una ventanita, también por voz («sí» / «no» /
«sí, y no vuelvas a preguntar»), según *Preguntar antes de hacer algo*.
