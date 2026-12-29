<p align="center"><img src="home/logo.png" alt="Wisconium" width="260"></p>

# Wisconium

Un navegador ligero para Windows, sin bloatware: pestañas, buscador de Google, accesos rápidos personalizables, bloqueador de anuncios, gestor de contraseñas cifrado y VPN. Con aspecto de refugio de montaña: madera, pinos y montañas en tintas planas, sin animaciones que gasten.

![Wisconium](docs/inicio.png)

## Descargar

1. Ve a **[Releases](../../releases/latest)** y descarga `Wisconium-windows.zip`.
2. Descomprímelo donde quieras.
3. Abre `Wisconium.exe`.

No hace falta instalar nada: funciona en Windows 10 y 11 (usa el motor WebView2 que ya trae Windows).

> Windows puede avisar con "Windows protegió su PC" porque el programa no está firmado. Pulsa **Más información → Ejecutar de todas formas**.

### Si ya tenías RazzbarOS

Wisconium es el nuevo nombre de RazzbarOS. Desde la 2.0, pulsa **Actualizar** cuando el navegador te avise. Si tienes una versión anterior, descarga el `.zip` y ábrelo. Tus contraseñas, sesiones y accesos rápidos pasan solos a Wisconium.

## Qué tiene

- **Pestañas**: `Ctrl+T` nueva, `Ctrl+W` cerrar (o clic con la rueda), `Ctrl+Shift+T` recuperar la que acabas de cerrar, `Ctrl+Tab` cambiar.
- **Todas las pestañas a la vista**: se estrechan para caber en la ventana. Si aun así no caben, muévelas con la rueda del ratón o elige una en la lista de la flecha **⌄**.
- **Abrir sin moverte**: pulsa un enlace con la rueda y se abre en otra pestaña mientras sigues en la página donde estabas.
- **Recargar**: `F5` o `Ctrl+R`.
- **Pestañas que se duermen**: las que no usas en 10 minutos se descargan de la memoria (su nombre se ve en gris) y se recargan al pulsarlas. Nunca se duerme la que estás viendo, una que esté sonando ni ninguna mientras haya una descarga en curso.
- **Barra de direcciones**: escribe una web (`youtube.com`) o lo que quieras buscar en Google. `Ctrl+L` para ir a ella.
- **Pantalla de inicio** con accesos rápidos: pulsa **+** para añadir cualquier web por su URL y la **✕** para quitarla.
- **Barra de marcadores**: pulsa la estrella o `Ctrl+D` para guardar la página que estás viendo. Clic derecho en un marcador para quitarlo, y `Ctrl+Shift+B` para ocultar o mostrar la barra.
- **Importa tu barra de otro navegador**: clic derecho en la barra → **Importar marcadores…** y elige Chrome, Edge, Brave, Vivaldi u Opera (también Opera GX). Llega entera, con sus carpetas. Para los demás, como Firefox, expórtala a `.html` y elige **Desde un archivo .html…**. Se importa solo cuando tú lo pides.
- **Bloqueador de anuncios y rastreadores** (botón ⊘ de la barra), apagado hasta que tú lo enciendas. Puedes permitir los anuncios en las webs que quieras. Usa los dominios de las listas EasyList, y no quita todos los anuncios: los de YouTube, por ejemplo, salen del mismo sitio que los vídeos.
- **Gestor de contraseñas** (botón de la llave): guarda sitio, usuario y contraseña, genera contraseñas seguras y las copia con un clic. Se guardan cifradas con la protección de Windows (DPAPI): solo tu usuario de Windows puede abrirlas, y las webs no tienen acceso.
- **Rellena tus contraseñas**: si entras en una web que tienes en el gestor, te ofrece **Rellenar** y pone el usuario y la contraseña con un clic. La web no recibe nada hasta que lo pulsas, y nunca se ofrece en páginas sin cifrar (`http`).
- **Importa tus contraseñas** de Opera, Chrome o Edge: expórtalas a `.csv` desde ese navegador y pulsa **Importar** en el gestor. Borra el `.csv` después, porque guarda las contraseñas sin cifrar.
- Además, al iniciar sesión en una web te ofrece guardar la contraseña para rellenarla la próxima vez. Esas se guardan aparte, en el propio motor del navegador.

![Contraseñas](docs/contrasenas.png)

- **Historial** (botón del reloj o `Ctrl+H`): las páginas que has visitado, por días y con buscador. Puedes quitar una o borrarlo todo. Se guarda solo en tu PC.
- **Forzar página oscura**: clic derecho en cualquier web → **Forzar página oscura**. Se recuerda para ese sitio; repítelo para quitarlo.
- **Actualizaciones**: si hay una versión nueva, te avisa al abrir el navegador. Pulsa **Actualizar** y se descarga, se instala y se reinicia solo.
- **Descargas** (la flecha ↓ de la barra): a su alrededor, una rueda se va rellenando a medida que avanzan tus descargas, gira si no se sabe el tamaño y se pone verde al terminar. Al pulsarla ves las descargas **en curso** (porcentaje, velocidad y cuánto queda, con pausar, reanudar y cancelar) y las **completadas** (abrir, mostrar en la carpeta y quitar del historial).

![Descargas](docs/descargas.png)

- **VPN para todo el PC** (botón del escudo): activa una VPN que cubre todo el ordenador, no solo el navegador. Funciona con [WireGuard](https://www.wireguard.com/install/) (gratis) y un archivo de conexión de tu proveedor de VPN. Con [Proton VPN](https://account.protonvpn.com/downloads), incluida la cuenta gratis: **Downloads → WireGuard configuration**, elige Windows y un servidor, descarga el `.conf` e impórtalo en la página de la VPN. El escudo se pone verde mientras está activada. Al activarla o desactivarla, Windows pide permiso de administrador. Wisconium rechaza los archivos que intentan ejecutar comandos.

![VPN](docs/vpn.png)

## Usarlo como navegador predeterminado

Para que los enlaces de otras aplicaciones (Discord, el correo…) y los PDF se abran en Wisconium:

1. En la carpeta descomprimida, haz clic derecho en `instalar-wisconium.ps1` → **Ejecutar con PowerShell**. Lo copia a `AppData\Local\Programs\Wisconium`, le pone acceso en el menú Inicio y lo registra en Windows. No necesita permisos de administrador.
2. Se abre **Configuración → Aplicaciones predeterminadas**: pulsa **Explorador web** y elige **Wisconium**.
3. Para los PDF: **Elegir aplicaciones predeterminadas por tipo de archivo** → **.pdf** → **Wisconium**.

Los enlaces y archivos se abren en una pestaña nueva de la ventana que ya tienes abierta. Para quitarlo todo, ejecuta `desinstalar-wisconium.ps1` (tus datos se conservan).

## Compilar desde el código

Necesitas el [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet run
```

`python scripts/actualizar-lista.py` vuelve a descargar los dominios del bloqueador.

La lista de `blocklist.txt` se genera a partir de [EasyList, EasyPrivacy y EasyList Spanish](https://easylist.to), de The EasyList authors, con licencia [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/).

---

Hecho por [@adri_rgmez](https://www.instagram.com/adri_rgmez/)
