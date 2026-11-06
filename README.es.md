<p align="center">
  <img src="src/KDesktop.Core/Web/icons/icon-192.png" width="96" alt="K-Desktop">
</p>

<h1 align="center">K-Desktop 5</h1>

<p align="center">
  <b>Atajos de teclado y ratón, QuickMenus, macros, eventos, control por voz y mando desde el móvil para Windows.</b>
</p>

<p align="center">
  <img alt="Windows 10/11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white">
  <img alt="WPF" src="https://img.shields.io/badge/UI-WPF-5C2D91">
  <img alt="Idiomas" src="https://img.shields.io/badge/idiomas-es%20%7C%20en-F5C542">
  <img alt="Sin conexión" src="https://img.shields.io/badge/voz-100%25%20local-2EA043">
</p>

<p align="center">
  <a href="README.md">English</a> · <b>Español</b> · <a href="https://kobayashi82.github.io/K-Desktop/es/">Documentación</a>
</p>

<p align="center">
  <img src="assets/images/k-desktop-es.png" alt="Ventana principal de K-Desktop con la lista de comandos y el editor de un comando" width="900">
</p>

K-Desktop convierte cualquier tecla, botón del ratón o combinación en una secuencia de acciones: abrir programas,
colocar ventanas, cambiar el volumen, hacer capturas, llamar a Home Assistant, escribir texto, leer el texto de la
pantalla… Los mismos comandos se lanzan desde un menú en el ratón, una caja de búsqueda, la voz, el móvil, la red o
solos cuando pasa algo en el equipo. Y K-Desktop puede decir cosas en voz alta con una voz propia.

K-Desktop 5 es la reescritura completa de K-Desktop 4 (VB.NET / WinForms) en **C# / WPF / .NET 10**. Los comandos,
QuickMenus e iconos de K-Desktop 4 se traen una vez con un pequeño programa aparte, en `importer/`.

## Vídeos tutoriales

10 vídeos cortos en YouTube, uno por función, en inglés con subtítulos en español.

<p align="center">
  <a href="https://www.youtube.com/playlist?list=PLQFpXsqJpvkw">
    <img src="https://img.youtube.com/vi/f06sQZm0lKY/maxresdefault.jpg" alt="Vídeos tutoriales de K-Desktop en YouTube" width="720">
  </a>
  <br>
  <a href="https://www.youtube.com/playlist?list=PLQFpXsqJpvkw"><b>Ver la lista completa</b></a>
</p>

| # | Vídeo | De qué trata |
|---|---|---|
| 00 | [Introduction](https://www.youtube.com/watch?v=f06sQZm0lKY&list=PLQFpXsqJpvkw) | Qué es K-Desktop y la idea del comando |
| 01 | [Getting Started](https://www.youtube.com/watch?v=rcFQg4GorUI&list=PLQFpXsqJpvkw) | Descarga, primera configuración, un repaso del panel y tu primer comando |
| 02 | [Commands](https://www.youtube.com/watch?v=pZaXtzw6Exg&list=PLQFpXsqJpvkw) | Atajos, gestos del ratón, el catálogo de acciones y la acción Si |
| 03 | [QuickMenu & Launcher](https://www.youtube.com/watch?v=6-lqfZisFPY&list=PLQFpXsqJpvkw) | Menús junto al ratón y un buscador de comandos, programas y archivos |
| 04 | [Macros & Texts](https://www.youtube.com/watch?v=5UdL3pLg1ds&list=PLQFpXsqJpvkw) | Grabar y repetir lo que haces, y abreviaturas que se convierten en texto |
| 05 | [K-Board](https://www.youtube.com/watch?v=Q28Oup9xspI&list=PLQFpXsqJpvkw) | Cambiar lo que hacen las teclas y los botones del ratón, por programa |
| 06 | [Events](https://www.youtube.com/watch?v=bkxjh44CqRQ&list=PLQFpXsqJpvkw) | Ejecutar comandos cuando pasa algo en el PC |
| 07 | [Clipboard & Screen](https://www.youtube.com/watch?v=w0FJb7xV1_U&list=PLQFpXsqJpvkw) | Distribuciones de ventanas, historial del portapapeles y copiar texto de la pantalla |
| 08 | [Voice](https://www.youtube.com/watch?v=JPq0OEYrd6g&list=PLQFpXsqJpvkw) | Órdenes habladas, dictado y palabras de activación, todo en tu PC |
| 09 | [Phone Remote](https://www.youtube.com/watch?v=TsIQvWANW-c&list=PLQFpXsqJpvkw) | Comandos, touchpad y multimedia desde el móvil |

## Contenido

- [Vídeos tutoriales](#vídeos-tutoriales)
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
- **Lanzador**: caja de búsqueda con su propio atajo. Encuentra comandos y programas del menú Inicio con unas pocas
  letras, busca en la web y hace cuentas. Los más usados salen primero.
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
| Ejecutar aplicación | Controlar aplicación (activar, cerrar…) | Enviar pulsación / texto | Volumen (sistema, micrófono o una app) |
| Abrir carpeta o ubicación especial | Ventana (colocar, mover, minimizar…) | Portapapeles | Salida de audio |
| Abrir página web | Siempre visible | Reproducir macro | Reproducir sonido |
| | | | Decir en voz alta |
| Ejecutar script (CMD / PowerShell) | | Perfil de K-Board | Grabar audio |
| | | Dictar | |

| Pantalla | Red e internet | Sistema | K-Desktop y flujo |
|---|---|---|---|
| Captura de pantalla | Petición web (GET, POST…) | Archivos ocultos | Si… (condiciones) |
| Copiar texto de la pantalla (OCR) | Despertar equipo (Wake-on-LAN) | Plan de energía | Esperar |
| Lupa | Wi-Fi y Bluetooth | Energía (apagar, reiniciar, bloquear…) | Ejecutar comandos y eventos |
| Pantalla (brillo, proyección, apagar) | | | Abrir QuickMenu |
| Tema de Windows | | | Mostrar mensaje |

## Privacidad

El reconocimiento de voz, las palabras de activación y la voz funcionan **en tu PC**. Lo que dices no se manda a
ningún sitio. K-Desktop solo sale a internet para lo que le pides: las peticiones web de tus comandos, las
actualizaciones y las descargas de la voz o de los modelos. El móvil habla con el PC por tu red local y necesita
emparejarse, incluso desde el propio PC.

## Requisitos

- Windows 10 (1809 o posterior) u 11, de 64 bits.
- Para el móvil: el PC y el móvil en la misma red. La app de Android necesita Android 5.0 o superior.

## Instalación

Descarga la última versión desde [Releases](https://github.com/Kobayashi82/K-Desktop/releases/latest):

- **[KDesktop.exe](https://github.com/Kobayashi82/K-Desktop/releases/latest/download/KDesktop.exe)**: el programa,
  un único ejecutable portátil. No hace falta instalar .NET.
- **[KDesktop.apk](https://github.com/Kobayashi82/K-Desktop/releases/latest/download/KDesktop.apk)**: la app de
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
KDesktop.exe --show | --exit        muestra la ventana / cierra K-Desktop
KDesktop.exe --page macros          abre la ventana en una página (commands, quickmenus, events, macros, kboard,
                                    achievements, stats, settings, about)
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
site/                         la web de la documentación (DocFX), publicada en la rama gh-pages con site/publish.ps1
tools/                        scripts de publicación, icono, APK
```

## Licencias de terceros

Ver [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Licencia

K-Desktop se publica con la [licencia MIT](LICENSE).
