# Voz y conversación

El asistente contesta **en voz alta** además de por escrito. Sus voces se descargan una vez y van sin internet.
*Opciones → Asistente → Voz*.

Para *hablarle* se usa el reconocimiento de voz de K-Desktop (palabras de activación, una tecla para hablar…): ver
[Voz](../k-desktop/voice.md) y [Cómo hablarle](index.md#cómo-hablarle). Con la voz de K-Desktop apagada, el asistente
tampoco escucha.

## Su voz

![Opciones → Asistente → Voz](../../images/es/assistant-voice.png)

Todo está en una sola página:

| Ajuste | |
|---|---|
| **Idioma** | En el que contesta y habla, aunque le hables en otro. Las voces que se ofrecen son de este idioma |
| **Voz** | Quién lo dice en voz alta: solo salen las que hablan el idioma |
| **Modelo** | Si la voz elegida está descargada, cuánto ocupa, **Descargar** o **Borrar** |
| **Voz del modelo** | Una de las voces de ese modelo (en Piper, también quién habla, si la voz tiene varias) |
| **Probar** | Dice la frase de la caja con la voz tal como está |
| **Velocidad** y **Volumen** | |

| Voz | |
|---|---|
| **Ninguna (solo el texto)** | No habla en voz alta |
| **Paradee** (la de por defecto) | Un Kokoro pequeño: unos 8,5 MB, muy rápida, cuatro voces (`af_heart` la primera). **Solo inglés** |
| **Kokoro** | La más natural. Inglés y español. Unos 325 MB, más medio mega por voz |
| **Piper** | Voces en inglés y en español, de 20 a 115 MB cada una; las de calidad alta suenan mejor (las de calidad baja no se ofrecen) |

En inglés Kokoro, y Paradee y Piper siempre, necesitan **espeak-ng** (licencia GPL, 9 MB), que se descarga
con la voz.

> [!NOTE]
> Si la voz elegida no puede hablar (todavía no está descargada o no habla el idioma elegido), el asistente **no habla**:
> solo el texto. La página lo dice. No se usa otra en su lugar.

La primera vez que el módulo está activo y le falta la voz, K-Desktop pregunta si la descarga. Si dices que no, no se
descarga nada y no vuelve a preguntar por su cuenta.

Mientras el asistente contesta, el volumen de los demás programas se queda bajo (con *Bajar el volumen mientras hablas*),
y no toma su propia voz por una orden.

## La conversación

- **Frases fijas**, sin IA: «para» / «cancela» corta lo que está haciendo; «repite»; «deshaz eso»; «repite el último
  comando».
- **Preguntas de vuelta**: si te pregunta algo («¿Chrome o Edge?») tras una orden hablada, escucha unos segundos tu
  respuesta, sin la palabra de activación.
- **Permiso de palabra**: cuando algo pregunta antes, contesta «sí», «no» o «sí, y no vuelvas a preguntar».
- **«Piénsalo bien»** hace que lo piense más; **«está mal»** hace que lo vuelva a comprobar (ver
  [Cerebro](brain.md#pensar-más)).
- **Mientras piensa** puede decir «Un momento» si la respuesta tarda un poco.
- **«Escribe lo que te diga»** empieza un dictado: lo que digas después se escribe donde está el cursor.
- **Todo queda en el chat** de *Panel → Asistente*, lo hayas dicho como lo hayas dicho, con un botón *Parar*.

## Respuestas largas

Cuando le pides algo largo («explícamelo bien», «hazme una lista», «escríbeme un correo», «resúmeme…») **dice solo un
resumen corto** y escribe el texto entero en una **hoja de lectura**. Ahí puedes **Copiar**, **Guardar como nota** o que
te lo lea (*Léemela* / *Parar*). **Seguir en el chat** abre la ventana de chat. En el chat, *Leer entero* la vuelve a
abrir.

## La acción «Asistente: decir»

En un comando o un evento, **Asistente: decir** hace que el asistente diga algo en voz alta y en su chat, sin la IA
(«Ha terminado la copia»).

Para que te **lea lo seleccionado**, escribe `{seleccion}` como texto y ponle un atajo al comando: selecciona un texto en
cualquier programa, pulsa el atajo y el asistente lo lee con su voz. Un texto largo lo lee **entero**, y queda en su hoja
de lectura. Lo cortas como cualquier otra respuesta: «para», «calla» u otra orden. Si no hay nada seleccionado, un aviso
lo dice.
