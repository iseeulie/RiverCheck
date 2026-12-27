# RiverCheck

[English](README.md) · [Deutsch](README.de.md) · **Español** · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

[Descargar para Windows](https://github.com/iseeulie/RiverCheck/releases/download/v1.0.0-rc.4/RiverCheck-1.0.0-rc.4-win-x64.zip) · [Extensión del navegador](https://github.com/iseeulie/RiverCheck/releases/download/v1.0.0-rc.4/RiverCheck-1.0.0-rc.4-tabs.zip) · [Informar de un error de detección](https://github.com/iseeulie/RiverCheck/issues/new?template=detection.yml)

Antes de abrir el cliente de póker, comprueba qué aplicaciones y pestañas siguen abiertas. RiverCheck identifica herramientas como **PioSOLVER**, **ChatGPT** y **OBS Studio**, explica cada recomendación y te deja decidir qué cerrar. La revisión se realiza en tu equipo Windows.

**1.0.0-rc.4** es una versión preliminar para Windows 10 y 11 x64 con .NET Framework 4.8. El ejecutable no tiene firma digital. La descarga incluye sumas de verificación SHA-256.

> **Versión de prueba.** Estamos evaluando la precisión en distintos equipos. Consulta la [lista de comprobación](docs/testing.md) y prueba el cierre con ventanas y pestañas sin datos importantes.

## Novedades de RC4

- El **Modo avanzado** está desactivado al iniciar la aplicación y solo se mantiene durante la sesión actual. En **Procesos**, selecciona un PID para ver por qué una acción no está disponible o finalizar un proceso en segundo plano compatible, incluso si nunca mostró una ventana.
- En **Servicios** puedes revisar los servicios de Windows en ejecución y solicitar la detención normal de algunas utilidades verificadas. Codex Sandbox y los servicios que comparten proceso siguen protegidos.
- En **VPN**, pulsa **Revisar VPN**. Puedes desconectar un túnel verificado de Mullvad o una conexión VPN personal de Windows que cumpla los requisitos. Para Sota Connect, usa su propia aplicación.
- Cada acción requiere una confirmación independiente. RiverCheck vuelve a comprobar tu selección y verifica el resultado sin solicitar permisos de administrador. Finalizar un proceso puede provocar la pérdida de cambios sin guardar. Desconectar una VPN puede cambiar tu IP pública o interrumpir el acceso a internet.

> Solo se han realizado pruebas simuladas de detención de servicios y desconexión de VPN. Las capturas muestran datos de ejemplo.

![PioSOLVER con los botones «Cerrar ventana» y «Finalizar proceso»](docs/preview.es.png)

<details>
<summary>Ver qué ocurre si ChatGPT sigue activo después de cerrar la ventana</summary>

Si ChatGPT sigue en la bandeja del sistema después de pulsar **Cerrar ventana**, intenta salir desde el menú del icono. En el modo normal, **Finalizar proceso** sigue disponible si durante esta sesión RiverCheck ya detectó una única ventana compatible de ese proceso. Si la aplicación ya estaba oculta, abre su ventana y pulsa **Actualizar** o revisa el PID en el modo avanzado.

![RiverCheck muestra que ChatGPT sigue en segundo plano e identifica el proceso que se puede finalizar](docs/preview-background.es.png)

</details>

<details>
<summary>Ejemplos del modo avanzado con datos de prueba</summary>

![Proceso python.exe en segundo plano seleccionado por PID en Procesos](docs/preview-process.es.png)

![Opción para detener Everything y protección de Codex Sandbox](docs/preview-services.es.png)

![Mullvad VPN conectado y Sota Connect sin opción de desconexión](docs/preview-vpn.es.png)

</details>

La aplicación se inicia en inglés. Abre **Settings → Language**, elige English, Deutsch, Español, Português (Brasil) o Русский y pulsa **Done**. Una vez en español, estas opciones se llaman **Ajustes → Idioma** y **Listo**. En **General** puedes activar el modo oscuro y actualizar el catálogo. La extensión tiene su propio selector de idioma.

## Filtros y detección

- En **Filtrar aplicaciones**, pulsa una cifra para mostrar solo ese grupo. Pulsa de nuevo para quitar el filtro. Las cifras incluyen todas las aplicaciones incluso durante una búsqueda.
- El indicador de pestañas muestra si se han revisado y si faltan resultados. A los cinco minutos aparece **Volver a revisar**. Actualizar los procesos no cambia la hora de revisión de las pestañas.
- **RiverCheck Tabs 1.0.1** registra la hora de la revisión con precisión de un minuto. Los informes antiguos muestran **Hora desconocida**. Actualiza la aplicación de escritorio antes de importar informes nuevos.
- RiverCheck reconoce PioViewer incluso sin datos del producto e identifica más términos en alemán, español y portugués relacionados con herramientas de póker y asistentes de IA.

## Antes de jugar

1. Descarga `RiverCheck-1.0.0-rc.4-win-x64.zip` desde la [página de la versión](https://github.com/iseeulie/RiverCheck/releases/tag/v1.0.0-rc.4), descomprime el archivo y ejecuta `RiverCheck.exe` como usuario estándar antes de abrir el cliente de póker. No requiere instalación.
2. Selecciona una fila en **Apps** para ver el motivo de la recomendación, los nombres de los procesos, los datos disponibles del editor, los módulos y los procesos relacionados. En **Procesos** verás cada proceso por separado, incluidos los del sistema y los que se ejecutan en segundo plano. Puedes buscar por nombre o PID. **Marcados** muestra los resultados rojos y naranjas.
3. En **Pestañas**, pulsa **Revisar títulos de pestañas** o importa un informe de la extensión. Una pestaña titulada «Dashboard – GTO Wizard» recibe la recomendación **Cerrar**. Una pestaña de ChatGPT recibe la marca **Revisar** para que compruebes qué hay abierto.
4. Guarda tu trabajo. Sal de cada aplicación desde su menú o pulsa **Cerrar ventana** y confirma el cierre de la ventana elegida. Pulsa **Actualizar** para obtener una lista nueva. La actualización automática revisa los procesos cada 15 segundos mientras la ventana no esté minimizada. **Cambios** muestra las aplicaciones que se abrieron, se cerraron o se reiniciaron entre revisiones. Vuelve a revisar las pestañas por separado.
5. Antes de jugar, pulsa **Salir de RiverCheck** y cierra la ventana emergente de la extensión. La aplicación no instala servicios en segundo plano, entradas de inicio automático ni iconos en la bandeja del sistema. La extensión permanece instalada hasta que la elimines y no realiza análisis en segundo plano.

## Ventanas, procesos y pestañas

- **Cerrar ventana** solicita el cierre normal de una sola ventana tras tu confirmación. La aplicación puede pedirte que guardes los cambios o seguir en la bandeja del sistema. Comprueba el resultado cuando se actualice la lista.
- **Finalizar proceso** fuerza el cierre de un solo proceso compatible, incluso si la aplicación se quedó en la bandeja del sistema. **Puedes perder cambios sin guardar o interrumpir sesiones activas.** Comprueba el nombre del ejecutable, el PID y la ruta en el aviso de confirmación independiente. Si tienes dudas, cancela. RiverCheck nunca finaliza procesos automáticamente ni selecciona grupos o árboles de procesos completos.
- Tras la confirmación, RiverCheck vuelve a comprobar el PID, la hora de inicio, la ruta, el estado de la ventana, la cuenta de usuario y los permisos. Después verifica el resultado. Otros procesos pueden seguir activos o reiniciarse. Si hay varias opciones, elige un PID en **Procesos** o sal desde el menú de la aplicación.
- El cierre forzado excluye los procesos críticos, del sistema, con privilegios elevados o de otros usuarios, los clientes de póker y las VPN reconocidos, y el propio RiverCheck.
- **Apps instaladas** abre la Configuración de Windows. Allí decides qué desinstalar. RiverCheck no elimina archivos.
- **Cerrar pestaña** usa los datos de accesibilidad de Windows para verificar el proceso del navegador, la ventana, la identidad de la pestaña y el título exacto. No lee el contenido de la página.
- La revisión de títulos debe haberse realizado hace menos de cinco minutos. La pestaña debe conservar su posición y tener un título único en esa ventana. El navegador debe permitir identificar sin ambigüedad su botón de cierre.
- La última pestaña de cada ventana queda abierta. También se omite el cierre si la pestaña o sus controles cambian, son ambiguos o dejan de estar disponibles. RiverCheck nunca recurre a atajos de teclado ni al cierre del navegador. Revisa el resultado actualizado y cierra la pestaña manualmente si hace falta.
- **RiverCheck Tabs** permite cerrar una pestaña en segundo plano si pertenece a un dominio reconocido y cumple los requisitos. Despliega el servicio, comprueba los números de ventana y pestaña, pulsa **Cerrar…** y confirma. La extensión deja abiertas las pestañas activas, las fijadas y las demás [pestañas protegidas](extension/README.es.md#closing-a-tab).

## Procesos en segundo plano, servicios y VPN

Activa el **Modo avanzado** junto al estado de la revisión de pestañas. La etiqueta verde **Mantener** es una recomendación. Las acciones disponibles dependen del elemento seleccionado y de tus permisos de Windows.

- En **Procesos**, selecciona un solo PID. Guarda tu trabajo y revisa la ruta del archivo antes de pulsar **Finalizar proceso**. Solo puedes finalizar procesos compatibles de tu sesión. RiverCheck protege los procesos que alojan servicios, Codex Sandbox y las herramientas de seguridad reconocidas. Si no puede obtener la lista de servicios, desactiva la opción adicional para procesos en segundo plano.

- En **Servicios**, **Detener servicio** envía a Windows una solicitud de detención normal. Solo se admiten servicios verificados de Everything, Listary, NVIDIA FrameView, Intel PresentMon y Razer Chroma SDK. RiverCheck comprueba el registro del servicio, el ejecutable, la firma, el editor y los permisos. El servicio debe ejecutarse en su propio proceso y no tener otros servicios activos que dependan de él. La configuración de inicio se conserva y el servicio puede volver a arrancar.

- En **VPN**, pulsa **Revisar VPN**, selecciona una conexión activa y pulsa **Desconectar**. Lee el aviso antes de confirmar. El resultado caduca a los dos minutos. RiverCheck utiliza la herramienta de línea de comandos de Mullvad verificada en tu equipo o Windows RAS para tu perfil VPN personal. El servicio VPN sigue activo. Desconectar Mullvad puede afectar a todos los usuarios de este equipo. Si falta una conexión o el estado no está claro, consulta la aplicación del proveedor. Los resultados de la comprobación de VPN se excluyen de los informes.

## Cómo leer los resultados

| Marca | Acción recomendada |
| --- | --- |
| 🔴 Cerrar | Guarda tu trabajo y sal de la herramienta de póker identificada antes de jugar. |
| 🟠 Revisar | Comprueba qué hace el programa. Puede usar IA, Python, macros, captura de pantalla o acceso remoto. También puede tratarse de una coincidencia indirecta. |
| 🟡 Sin identificar | Faltan datos. Comprueba quién publica la aplicación y para qué sirve. Deja activos los procesos del sistema que no reconozcas. |
| 🟢 Mantener | No se recomienda ninguna acción inmediata. Cuando corresponda, revisa la pantalla compartida, las macros o el acceso a la red. |

RiverCheck evalúa el software en ejecución sin usar perfiles específicos de cada sala. Consulta las reglas vigentes de tu sala de póker. Ninguna marca garantiza el cumplimiento de las normas ni evita que se apliquen restricciones a tu cuenta. Cuando detecta un cliente de póker conocido, RiverCheck omite la inspección de módulos, borra los resultados de las pestañas y te pide que salgas de la aplicación. Algunos clientes pueden pasar inadvertidos.

## Dos formas de revisar las pestañas

- La **aplicación de escritorio** usa Windows UI Automation para solicitar los títulos disponibles cuando inicias la revisión. Pueden aparecer ventanas privadas y faltar datos de ventanas minimizadas o inaccesibles. La revisión abarca hasta 16 ventanas y 500 pestañas, con una espera de unos seis segundos. Si un título contiene una URL reconocida, en algunos casos solo se muestra el nombre del servicio. Las demás direcciones se descartan.
- **[RiverCheck Tabs](extension/README.es.md)** comprueba dominios y títulos en las ventanas normales del perfil actual del navegador. El archivo ZIP completo incluye la carpeta `extension` para Chrome, Edge, Brave y Firefox. En Firefox, la instalación en modo de desarrollo es temporal. Repite la revisión en cada perfil que uses. Al importar un resumen JSON local se sustituyen los resultados anteriores. Vuelve a exportarlo después de cualquier cambio.
- Si el navegador va lento o deja de responder, interrumpe la revisión de títulos y comprueba las pestañas manualmente o con la extensión.

![Pestaña de GTO Wizard en Chrome con el botón «Cerrar pestaña»](docs/preview-tabs.es.png)

## Precisión y privacidad

- Las reglas tienen en cuenta nombres, descripciones de productos, ubicaciones, determinados módulos y las relaciones disponibles entre procesos principales y secundarios. Windows verifica las firmas integradas con su caché local. El editor verificado puede ser distinto de la empresa indicada en los metadatos del archivo. Para los nombres desconocidos se usa un pequeño clasificador bayesiano ingenuo entrenado con ejemplos incluidos en el código fuente. No aprende de tu actividad. Puede haber falsos positivos y herramientas que pasen inadvertidas.
- La información disponible suele ser limitada para los procesos protegidos, los servicios del sistema y otras cuentas de usuario. La aplicación no puede determinar si un script analiza manos. Tampoco lee el contenido de las páginas, los mensajes, el historial de navegación ni las contraseñas. La presencia de un adaptador de red no basta para confirmar que el tráfico pase por una VPN.
- **Informe** permite guardar un resumen solo con las cantidades. El informe completo opcional incluye nombres de aplicaciones, identificadores de procesos y cambios. Los informes de escritorio omiten pestañas y rutas de archivos. Mientras la ventana emergente de la extensión está abierta, conserva temporalmente en memoria identificadores, títulos y direcciones para verificar la pestaña que selecciones. El archivo JSON independiente contiene nombres de servicios reconocidos, categorías, cantidades y la hora de revisión sin segundos. Evita adjuntar informes personales a incidencias públicas.
- En `%LOCALAPPDATA%\RiverCheck` se pueden guardar el idioma y el tema (`appearance.txt`), recordatorios personales (`marks.txt`), un catálogo actualizado (`catalog.tsv`) y una lista opcional de ejecutables adicionales (`review.txt`, una ruta absoluta por línea). El historial de revisiones solo se conserva en memoria.
- No hay telemetría. Los ajustes incluyen cinco idiomas, temas claro y oscuro y [actualizaciones manuales del catálogo](docs/updates.md). Al consultar GitHub manualmente, RiverCheck solicita un archivo de datos sin enviar listas de aplicaciones ni de pestañas. Las nuevas versiones del ejecutable y de la extensión se descargan por separado. Los enlaces a las versiones y al formulario de incidencias abren GitHub en el navegador.

## Compilar desde el código fuente

Ejecuta estos comandos desde la raíz del repositorio en Windows x64 con el compilador de .NET Framework 4.8 y WPF. Las pruebas de la extensión requieren Node.js 18 o posterior.

```powershell
.\build.cmd
.\test.cmd
node extension/test.mjs
.\scripts\Package.ps1 -Version 1.0.0-rc.4
```

El ejecutable se genera en `bin` y los archivos de distribución en `bin\release`. Consulta las [pruebas manuales](docs/testing.md) y las [instrucciones de firma para el editor](docs/signing.md).
