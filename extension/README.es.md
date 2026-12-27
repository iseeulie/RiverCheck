# RiverCheck Tabs

[English](README.md) · [Deutsch](README.de.md) · **Español** · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

RiverCheck Tabs revisa las pestañas abiertas antes de una sesión de póker. Puedes usar la extensión por separado o exportar un resumen a RiverCheck para Windows.

**RiverCheck Tabs 1.0.1** exporta informes en formato v2. RiverCheck para Windows **desde la versión 1.0.0-rc.2**, incluida la RC4, admite los formatos v1 y v2. La versión 1.0.0-rc.1 solo admite v1. Los controles de procesos, servicios y VPN de RC4 solo están disponibles en la aplicación para Windows.

## Instalación en el navegador de escritorio

Descomprime el archivo en una carpeta que vayas a conservar. Selecciona la carpeta que contiene `manifest.json`. En el paquete completo de código fuente se llama `extension`. Usa una copia de confianza. Esta versión no se ha publicado en ninguna tienda de extensiones.

| Navegador | Pasos |
| --- | --- |
| [Chrome](https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world) | Abre `chrome://extensions`, activa el **Modo de desarrollador**, pulsa **Cargar descomprimida** y selecciona la carpeta. |
| [Edge](https://learn.microsoft.com/en-us/microsoft-edge/extensions/getting-started/extension-sideloading) | Abre `edge://extensions`, activa el **Modo de desarrollador**, pulsa **Cargar desempaquetada** y selecciona la carpeta. |
| [Brave](https://support.brave.app/hc/en-us/articles/360017909112-How-can-I-add-extensions-to-Brave) | Abre `brave://extensions`, activa el **Modo de desarrollador**, pulsa **Cargar descomprimida** y selecciona la carpeta. |
| [Firefox](https://extensionworkshop.com/documentation/develop/temporary-installation-in-firefox/) | Abre `about:debugging#/runtime/this-firefox`, pulsa **Cargar complemento temporal** y selecciona `manifest.json`. Repite el proceso después de reiniciar Firefox. La instalación permanente en la versión estándar de Firefox requiere la firma de Mozilla. |

## Revisar pestañas

1. Abre **RiverCheck Tabs**. El idioma inicial es el inglés. En la parte superior puedes elegir English, Deutsch, Español, Português (Brasil) o Русский. Pulsa **Revisar pestañas**. Los ajustes de idioma y tema duran hasta que cierras la ventana emergente.
2. Despliega un resultado para localizar las pestañas correspondientes. Las ventanas se numeran en el orden en que las devuelve el navegador. En cada ventana, los números de pestaña empiezan en uno. Repite la revisión después de mover pestañas. Revisa cada perfil y navegador por separado.
3. **Se recomienda cerrar** identifica herramientas de póker conocidas. **Revisar** incluye servicios de IA, herramientas de comunicación y coincidencias por nombre. **Sin identificar** indica que faltan datos o que se han detectado posibles coincidencias por palabras clave. Las pestañas **Sin marcar** no coinciden con las reglas. La revisión puede pasar por alto herramientas o producir falsos positivos. No determina si cumples las normas de una sala.
4. Si quieres, pulsa **Guardar JSON** e importa `RiverCheck-tabs.json` en RiverCheck para Windows. El informe identifica los servicios detectados. Revísalo antes de compartirlo.

En `app.gtowizard.com/solutions`, una pestaña titulada «Dashboard – GTO Wizard» recibe la marca **Se recomienda cerrar**. En `example.org`, el mismo título recibe la marca **Revisar** y no aparece el botón de cierre. En archivos locales o cuando falta la dirección, algunos títulos exactos pueden bastar para recomendar el cierre. Revisa esas pestañas manualmente. La extensión también busca indicios de artículos y guías en los cinco idiomas.

<a id="closing-a-tab"></a>

## Cerrar una pestaña

La revisión deja abiertas todas las pestañas. Si aparece **Cerrar…** junto a los números de ventana y pestaña, pulsa el botón. Comprueba el nombre del servicio y la posición de la pestaña. A continuación, elige **Cerrar pestaña** o **Cancelar**. Solo puedes seleccionar una pestaña a la vez. Guardar o importar un informe nunca cierra una pestaña.

Guarda antes tu trabajo. Podrías perder los cambios sin guardar. Si tienes dudas sobre qué pestaña aparece en la lista, cancela y compruébalo en el navegador.

- **Revisión manual** indica que la coincidencia se basa en el título, en palabras clave o en información incompleta. La extensión solo ofrece la opción de cierre para dominios de servicios conocidos.
- La marca **Protegida** se aplica a pestañas activas, fijadas, seleccionadas, con sonido, silenciadas, ocultas, descartadas, en proceso de carga o con información incompleta. Las pestañas privadas se excluyen de la revisión.
- Justo antes del cierre, la extensión vuelve a comprobar el identificador de la pestaña, la ventana, la posición, la URL, el título y los criterios de protección. Si la pestaña ha cambiado o ya no está disponible, la extensión omite el cierre. El navegador realiza la lectura y el cierre en dos operaciones separadas. Es posible que se produzca un cambio en ese breve intervalo.
- Tras cada intento, la extensión vuelve a comprobar la lista. Si falla la actualización, revisa el navegador manualmente e inicia otra revisión.

## Privacidad

El [permiso de pestañas](https://developer.mozilla.org/en-US/docs/Mozilla/Add-ons/WebExtensions/API/tabs/query) permite consultar los títulos y las direcciones de las pestañas abiertas. El navegador puede describirlo como acceso al historial de navegación. La extensión solicita la lista al pulsar **Revisar pestañas** y la actualiza después de confirmar un intento de cierre. No ejecuta tareas en segundo plano, no envía solicitudes de red ni guarda datos de forma permanente. Tampoco examina el contenido de las páginas, los mensajes ni el historial de navegación.

Mientras la ventana emergente está abierta, la extensión conserva en memoria los identificadores, las posiciones, las direcciones y los títulos de las pestañas que se pueden cerrar para poder verificarlas. Una revisión nueva sustituye estos datos. Al cerrar la ventana emergente, se borran. El archivo JSON opcional solo contiene la versión del formato, la hora de la revisión con precisión de minutos, nombres de servicios predefinidos, categorías y cantidades. No incluye direcciones, títulos, posiciones ni identificadores de pestañas. El archivo permanece en Descargas hasta que lo elimines.

## Ejemplo de exportación

`scannedMinute` cuenta los minutos completos desde el 1 de enero de 1970 a las 00:00 UTC. Registra el momento de la revisión y conserva ese valor aunque guardes el archivo más tarde. Los informes v1 carecen de marca de tiempo. Para actualizar los resultados, repite la revisión y guarda otro archivo.

```json
{
  "format": "rivercheck-tabs-v2",
  "scannedMinute": 29453760,
  "total": 4,
  "neutral": 1,
  "items": [
    {
      "category": "Close",
      "service": "GTO Wizard",
      "count": 1
    },
    {
      "category": "Review",
      "service": "ChatGPT",
      "count": 1
    },
    {
      "category": "Unknown",
      "service": "Unidentified",
      "count": 1
    }
  ]
}
```

## Pruebas sin conexión

Desde el directorio del código fuente, ejecuta `node extension/test.mjs` con Node.js 18 o posterior. Las pruebas usan una ventana emergente en memoria y simulan las llamadas al navegador. No pueden acceder a pestañas reales.
