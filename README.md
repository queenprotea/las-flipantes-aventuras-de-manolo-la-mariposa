# Torres

Juego de mesa por turnos en C#. Cliente de escritorio en MonoGame, servidor con CoreWCF
duplex sobre net.tcp.

## Estructura

| Carpeta | Contenido |
|---|---|
| `src/Torres.Client/` | Cliente de escritorio |
| `src/Game.Contracts/` | Contratos del servidor; el cliente no los referencia, genera los suyos a partir de ellos |
| `src/Game.Server/` | Host del servidor: arranca, configura y abre net.tcp |
| `src/Game.Services/` | Atiende las llamadas del cliente |
| `src/Game.Match/` | Partida en curso (por construir) |
| `src/Game.Domain/` | Reglas del juego (por construir) |
| `src/Game.Persistence/` | Acceso a PostgreSQL con EF Core |
| `tools/` | Utilidades de desarrollo |
| `database/` | Modelo y scripts de la base de datos |
| `examples/` | Proyectos de prueba, fuera del producto |
| `docs/` | Documentacion del proyecto |

## Documentacion

| Ruta | Que es |
|---|---|
| `docs/STACK.md` | Stack, decisiones e instalacion del entorno |
| `docs/ARQUITECTURA.md` | Como se organizan los proyectos, como se comunican y como se amplian |
| `docs/estandar/` | Estandar de codificacion del equipo |
| `docs/reglas/` | Reglas del juego |
| `docs/documentos/` | Casos de uso, historias de usuario, arquitectura y base de datos |
| `docs/analisis/` | Analisis previos a cada documento |
| `docs/i18n/` | Diccionario de internacionalizacion y sus guias |
| `docs/prototipo/` | Prototipo interactivo de pantallas |

## Soluciones

| Solucion | Proyectos |
|---|---|
| `Torres.Server.sln` | Servidor: Game.Server, Game.Services, Game.Match, Game.Domain, Game.Persistence, Game.Contracts |
| `Torres.Client.sln` | Cliente: Torres.Client |

El cliente no depende del servidor para compilar ni para arrancar: no referencia ningun proyecto del
servidor y tiene sus propios `Directory.Build.props`, `.editorconfig` y `CodeMetricsConfig.txt`.
Los ejemplos de `examples/` se abren por su propio `.csproj`.

## Ejecutar el servidor

```
dotnet run --project src/Game.Server
```

## Certificado del servidor

La conexión entre cliente y servidor va cifrada con TLS. El servidor necesita un certificado privado
(`.pfx`) y cada cliente su parte pública (`torres-server.cer`), que no es secreta.

1. Generarlo una vez para todo el equipo (funciona en Windows, macOS y Linux):

   ```
   dotnet run tools/generar-certificado.cs -- certificados <contraseña del .pfx>
   ```

   Deja `certificados/torres-server.pfx` y `certificados/torres-server.cer`. La carpeta la ignora
   Git. El `.pfx` se comparte entre los integrantes igual que el `.env`, nunca en el repositorio.
2. Añadir al `.env` la ruta completa del `.pfx` y su contraseña:

   ```
   TORRES_SERVER_CERTIFICATE_PATH=/ruta/completa/certificados/torres-server.pfx
   TORRES_SERVER_CERTIFICATE_PASSWORD=contraseña del .pfx
   ```

   Sin ellas, o con una contraseña equivocada, el servidor no arranca.
3. Copiar `certificados/torres-server.cer` a `src/Torres.Client/torres-server.cer`. Si un cliente
   guarda el `.cer` en otro lugar, pone su ruta en `appsettings.Local.json` como
   `"ServerCertificatePath"`.

Si se regenera el certificado, hay que repartir el `.cer` nuevo a todos los clientes. Un cliente con
otro `.cer` muestra al arrancar que el servidor no es el esperado.

## Correo del servidor

El servidor envía correos (código para crear la cuenta, código para recuperar el acceso e invitaciones
a una sala). Por defecto los entrega a **Mailpit**, un servidor de correo local que no los manda a
nadie y los muestra en `http://localhost:8025`.

1. Instalar Mailpit una vez: Windows `winget install axllent.mailpit`, macOS `brew install mailpit`,
   Linux el binario de los releases de `axllent/mailpit`.
2. Abrirlo en una terminal antes del servidor:

   ```
   mailpit
   ```

Para que los correos lleguen a buzones de verdad por Gmail, añadir al `.env` (no hace falta tocar
`appsettings.json`):

```
Email__UsesRealServer=true
Email__SenderAddress=cuenta-del-proyecto@gmail.com
TORRES_SMTP_USER=cuenta-del-proyecto@gmail.com
TORRES_SMTP_PASSWORD=contrasenadeaplicacion
```

`Email__SenderAddress` y `TORRES_SMTP_USER` son la misma cuenta: si el remitente es otro, Gmail lo
reescribe o marca el correo como sospechoso. La contraseña es una **contraseña de aplicación** de
Google (requiere la verificación en dos pasos), escrita sin espacios. Nunca va en el repositorio.
Con `Email__UsesRealServer=true` y sin esas variables, el servidor no arranca. Para volver a Mailpit,
`Email__UsesRealServer=false`. Detalles en `docs/STACK.md` y `docs/CAMBIOS-CORREO.md`.

## Ejecutar el cliente

```
dotnet run --project src/Torres.Client
```

## Jugar en red local

1. En el equipo servidor, ver su IP (en macOS: `ipconfig getifaddr en0`).
2. En cada cliente, crear `src/Torres.Client/appsettings.Local.json` con la direccion del servidor:

   ```
   {
     "ServerAddress": "net.tcp://192.168.1.79:8000"
   }
   ```

   Git lo ignora y, si existe, sustituye a la direccion de `appsettings.json`. Se copia junto al
   ejecutable al compilar; si se borra, hay que borrar tambien la copia de `bin/`.
3. Si el servidor corre en Windows, abrir el puerto 8000 de entrada en su firewall.

Las redes que aislan a los equipos entre si, como suele pasar en el Wi-Fi de la universidad, no
sirven; el punto de acceso de un celular si.

## Regenerar los contratos del cliente

El cliente usa `src/Torres.Client/Contracts/GameContracts.cs`, generado con `dotnet-svcutil` a partir
de la descripcion que publica el servidor. Se guarda en el repositorio junto con esa descripcion
(`Contracts/Metadata/`), para compilar con el servidor apagado. **Cada cambio de contrato se
regenera en el mismo commit**: si no, el error no sale al compilar, sale al jugar.

1. Arrancar el servidor con la descripcion publicada:

   ```
   Server__PublishesServiceMetadata=true dotnet run --project src/Game.Server
   ```

2. Generar:

   ```
   python3 tools/generar-contratos-cliente.py
   ```

La herramienta esta fijada en `dotnet-tools.json`. El puerto de la descripcion es
`Server:MetadataHttpPort` (8001) y solo escucha en `localhost`. Si un servicio es nuevo, su ruta se
anade tambien a `ServicePaths` en el `appsettings.json` del cliente.

## Regenerar los recursos de internacionalizacion

Los textos salen de `docs/i18n/Diccionario-i18n-Torres.xlsx`, que manda sobre los `.resx`.
Tras cambiar el diccionario:

```
python3 tools/generar-recursos.py
```

Requiere Python 3 con openpyxl. Los archivos que produce no se editan a mano.
