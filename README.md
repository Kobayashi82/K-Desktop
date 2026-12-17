<div align="center">

# ⌨️ K-Desktop

**Automatización de Windows: atajos, macros, menús y voz.**

Atajos de teclado y ratón, QuickMenus, macros, eventos, control por voz<br>
y tus comandos también desde el móvil.

**Español** · [English](README.en.md)

![Ventana principal de K-Desktop con la lista de comandos y el editor de un comando](assets/images/k-desktop-es.png)

</div>

K-Desktop convierte cualquier tecla, botón del ratón o combinación en una secuencia de acciones: abrir programas,
colocar ventanas, cambiar el volumen, hacer capturas, llamar a Home Assistant, escribir texto, leer el texto de la
pantalla… Los mismos comandos se lanzan desde un menú en el ratón, una caja de búsqueda, la voz, el móvil, la red o
solos cuando pasa algo en el equipo. Y K-Desktop puede decir cosas en voz alta con una voz propia.

K-Desktop 5 es la reescritura completa de K-Desktop 4 (VB.NET / WinForms) en **C# / WPF / .NET 10**.

## Guía

Una página por tema:

| Página | De qué trata |
|---|---|
| [Primeros pasos](site/es/k-desktop/getting-started.md) | Instalarlo y crear el primer comando |
| [Comandos](site/es/k-desktop/commands.md) | Atajos, gestos, opciones y la acción Si |
| [Acciones](site/es/k-desktop/actions.md) | Qué hace cada una |
| [QuickMenu y lanzador](site/es/k-desktop/quickmenu-launcher.md) | El menú junto al ratón y la caja de búsqueda |
| [Eventos](site/es/k-desktop/events.md) | Ejecutar comandos cuando pasa algo |
| [Macros y K-Board](site/es/k-desktop/macros-kboard.md) | Grabar lo que haces y cambiar teclas y botones |
| [Textos](site/es/k-desktop/texts.md) | Abreviaturas que se convierten en texto |
| [Portapapeles](site/es/k-desktop/clipboard.md) | El historial de lo que copias |
| [Disposiciones](site/es/k-desktop/arrangements.md) | Cada programa en su zona de la pantalla |
| [Paneles](site/es/k-desktop/panels.md) | Datos del PC en el escritorio |
| [Voz](site/es/k-desktop/voice.md) | Órdenes, dictado y voz propia |
| [Móvil y control remoto](site/es/k-desktop/remote.md) | La app web, la de Android y las llamadas desde otros equipos |
| [Opciones](site/es/k-desktop/settings.md) | Todas las opciones, copias y privacidad |

## Contenido

- [Guía](#guía)
- [Funciones](#funciones)
- [Acciones](#acciones)
- [Privacidad](#privacidad)
- [Requisitos](#requisitos)
- [Instalación](#instalación)
- [Primeros pasos](#primeros-pasos)
- [Línea de comandos](#línea-de-comandos)
- [Compilar](#compilar)
- [Estructura del proyecto](#estructura-del-proyecto)
- [Licencias de terceros](#licencias-de-terceros)
- [Licencia](#licencia)

## Funciones

### Automatización

- **Comandos**: secuencias de acciones con atajos de teclado o ratón (`CTRL + ALT + O`, `Mouse 5`,
  `Mouse 4 + Mouse 1`, `CTRL + Wheel Up`…). Un comando puede limitarse a ciertas aplicaciones; si un atajo existe a la
  vez para todas y para una concreta, en esa aplicación gana el específico. Las acciones **Si…** añaden condiciones.
- **QuickMenu**: menú en cascada en la posición del ratón, con fondo acrílico, iconos y navegación con teclado. Clic
  izquierdo ejecuta y cierra, clic derecho ejecuta y lo deja abierto, clic central edita el elemento.
- **Lanzador**: caja de búsqueda con su propio atajo. Encuentra comandos, programas, archivos y lo que has copiado con
  unas pocas letras, busca en la web y hace cuentas. Los más usados salen primero.
- **Eventos**: «cuando pase X, ejecuta estos comandos». A una hora o cada N minutos, al abrir, cerrar o traer delante
  un programa, tras un rato sin usar el PC, al bloquear o suspender, con batería, con un archivo nuevo en una carpeta,
  al conectar un mando, una unidad USB o un dispositivo de audio, al cambiar de red, según el uso de CPU/GPU/memoria o
  cuando otro equipo (o Home Assistant) lo llama por su nombre. Con condiciones, tiempo mínimo entre ejecuciones y
  protección contra bucles.
- **Macros**: graba teclado y ratón con sus tiempos, edita los pasos y reprodúcelas con repeticiones, en bucle o a otra
  velocidad. El modo para juegos envía movimiento relativo en bruto.
- **K-Board**: perfiles que reasignan teclas, botones del ratón y la rueda a otras teclas, combinaciones, textos o
  comandos, en todas las aplicaciones o solo en algunas, con capas por modificadores, editados sobre un teclado y un
  ratón dibujados.
- **Textos**: abreviaturas que, al teclearlas en cualquier programa, se convierten en un texto más largo (`;firma`), en
  todas partes o solo en algunas aplicaciones.
- **Historial del portapapeles**: textos, imágenes y archivos copiados, con búsqueda, fijados y pegar sin formato. Puede
  ocupar el sitio del de Windows (`Win + V`).
- **Disposiciones**: parten los monitores en zonas y ponen cada programa en la suya, con un atajo, un menú o un evento.
- **Paneles**: ventanitas en el escritorio con la red, el procesador, la memoria y la gráfica, siempre a la vista.
- **Con o sin administrador**: K-Desktop corre elevado para que sus atajos funcionen también sobre ventanas elevadas,
  y cada acción decide si su programa arranca como administrador o como usuario normal.

### Voz

- **Palabras de activación y tecla para hablar**: graba tu propia palabra en unos segundos desde Opciones, o mantén
  una tecla.
- **Reconocimiento local**: Parakeet (sherpa-onnx) transcribe y el comando se elige por su nombre o por su significado
  (EmbeddingGemma). Sin internet.
- **Órdenes de música** («pon música», «sube el volumen»…) y cancelación del eco de lo que está sonando.
- **Dictado**: mantén una tecla y habla; el texto se escribe donde está el cursor, con saltos de línea dichos y «borra
  eso».
- **Decir en voz alta**: K-Desktop dice un texto en tus comandos y eventos («The backup has finished») con **Paradee**,
  una voz muy ligera que funciona en tu PC (solo en inglés, cuatro voces).

### Control remoto

- **Móvil**: app web instalable (PWA) y app de Android con tus comandos (favoritos, eventos) y menús, touchpad con
  gestos y teclado, lo que suena en el PC y el volumen de cada aplicación, zoom y órdenes por voz. Bloquear, suspender, reiniciar o apagar el PC desde el móvil, y encenderlo con
  Wake-on-LAN (también desde fuera, mediante una URL). La app de Android guarda varios PCs, comparte textos, enlaces y
  archivos con el PC, y tiene widget, botones de ajustes rápidos y notificación multimedia. Cada dispositivo se empareja
  con un código QR y se puede revocar por separado.
- **Control por UDP**, compatible con el protocolo de K-Desktop 4 (puerto 2501).

### Día a día

- **Registro** de todo lo que se ha ejecutado, cuándo y desde dónde (atajo, menú, voz, web, evento…).
- **Logros y estadísticas**: más de 100 logros con notificación animada.
- **Iconos**: colección vectorial propia (cualquier símbolo de Windows 11 en 15 colores), las bibliotecas de iconos de
  Windows, cualquier imagen o el favicon de una web.
- **Interfaz moderna** con tema claro, oscuro o del sistema, y animaciones.
- **Dos idiomas** (español e inglés) dentro del ejecutable. Para añadir otro o cambiar textos basta con dejar un JSON en `%APPDATA%\K-Desktop 5\Languages`.
- **Copias de seguridad**: diarias de la configuración, completas en `.zip` cada N días, exportar e importar.
- **Actualizaciones automáticas** del programa y de la app de Android.

## Acciones

| Abrir y ejecutar | Ventanas | Teclado y ratón | Sonido |
|---|---|---|---|
| Ejecutar aplicación | Controlar aplicación | Enviar pulsación / texto | Volumen |
| Abrir carpeta | Ventana | Portapapeles | Salida de audio |
| Abrir página web | Disposición de ventanas | Reproducir macro | Entrada de audio |
| Ejecutar script | Siempre visible (on/off) | K-Board | Reproducir sonido |
|  |  | Dictar | Decir en voz alta |
|  |  |  | Multimedia |
|  |  |  | Grabar audio |

| Pantalla | Red e internet | Sistema | Flujo |
|---|---|---|---|
| Captura de pantalla | Petición web | Archivos y carpetas | Mostrar mensaje |
| Grabar vídeo | Despertar equipo | Archivos ocultos (on/off) | Mostrar notificación |
| Copiar texto de la pantalla | Wi-Fi y Bluetooth | Plan de energía | Si… |
| Cuentagotas | Enviar al móvil | Mantener despierto | Esperar |
| Regla |  | Energía | Comandos |
| Lupa |  |  | Abrir QuickMenu |
| Pantalla |  |  |  |
| Panel |  |  |  |
| Tema de Windows |  |  |  |

## Privacidad

El reconocimiento de voz, las palabras de activación y la voz funcionan **en tu PC**. Lo que dices no se manda a
ningún sitio. K-Desktop solo sale a internet para lo que le pides: las peticiones web de tus comandos, las
actualizaciones y las descargas de la voz o de los modelos. El móvil habla con el PC por tu red local y necesita
emparejarse, incluso desde el propio PC.

## Requisitos

- Windows 10 (1809 o posterior) u 11, de 64 bits.
- Para el móvil: el PC y el móvil en la misma red. La app de Android necesita Android 5.0 o superior.

## Instalación

Descarga la última versión (también en las [releases del Gitea](https://gitea.kobayashi82.net/Kobayashi82/K-Desktop/releases)):

- **[KDesktop.exe](https://kobayashi82.net/kdesktop/KDesktop.exe)**: el programa,
  un único ejecutable portátil. No hace falta instalar .NET.
- **[KDesktop.apk](https://kobayashi82.net/kdesktop/KDesktop.apk)**: la app de
  Android. También se descarga desde el propio K-Desktop, que la mantiene actualizada.

La primera vez que se abre, K-Desktop se registra para arrancar con Windows (se puede desactivar en Opciones). Los
datos se guardan en `%APPDATA%\K-Desktop 5`.

## Primeros pasos

1. **Crea un comando**: *Comandos → Nuevo comando*, añade un atajo y una o más acciones, y pulsa **Ejecutar** para
   probarlo.
2. **Ponlo en un menú**: en *QuickMenu* montas el menú que se abre en el ratón, con su propio atajo.
3. **Háblale**: *Opciones → Voz* descarga los modelos de voz y graba tu palabra de activación. Después di «K-Desktop,
   *nombre del comando*».
4. **Usa el móvil**: *Opciones → Aplicación web*, escanea el código QR con el móvil y ahí tienes tus comandos.
5. **Automatízalo**: *Eventos* ejecuta comandos a una hora, al abrir un programa, cuando dejas el PC…

## Línea de comandos

```
KDesktop.exe --menu "Principal"     abre un QuickMenu (en la instancia en ejecución)
KDesktop.exe --run "Nombre"         ejecuta un comando
KDesktop.exe --event "Nombre"       ejecuta los comandos de un evento
KDesktop.exe --launcher             abre el lanzador
KDesktop.exe --clipboard            abre el historial del portapapeles
KDesktop.exe --show | --exit        muestra la ventana / cierra K-Desktop
KDesktop.exe --page macros          abre la ventana en una página (commands, events, quickmenus, kboard, macros, snippets,
                                    panels, arrangements, history, achievements, stats, settings, about)
KDesktop.exe --data "C:\Carpeta"    usa otra carpeta de datos (instancia independiente)
KDesktop.exe --no-hooks --no-udp --no-web --no-elevate   diagnóstico
```

## Compilar

Requiere el [SDK de .NET 10](https://dotnet.microsoft.com/download).

```powershell
dotnet build KDesktop.slnx                       # Debug
dotnet build KDesktop.slnx -c Release            # Release + portable en artifacts\portable\KDesktop.exe
dotnet test tests\KDesktop.Core.Tests            # pruebas
```

La compilación en Release genera además el ejecutable portátil: un solo `.exe` ReadyToRun con idiomas, sonidos e
iconos dentro (para saltárselo: `-p:BuildPortable=false`). Si están el JDK 17 y el SDK de Android, también compila la
app de Android (`tools\android\build-apk.ps1`). La compilación no da ningún aviso, con los analizadores de .NET en
`latest-recommended`.

## Estructura del proyecto

```
src/KDesktop.Core             núcleo sin interfaz: modelo, almacenamiento, hooks, motor de acciones, eventos, voz (y Paradee), servidor web y UDP
src/KDesktop                  aplicación WPF: ventana principal, QuickMenu, lanzador, OSD, bandeja, temas
android/                      app de Android (WebView de la app web del PC; micrófono, voz, widget, botones… nativos)
tests/                        pruebas del núcleo
site/                         la guía, en español e inglés (DocFX)
tools/                        scripts de publicación, icono, APK
```

## Licencias de terceros

Ver [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Licencia

K-Desktop se publica con la [licencia MIT](LICENSE).
