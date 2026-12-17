# Despliegue en un servidor

Esta guía instala el sistema en un servidor propio (un VPS) con **HTTPS automático**, **base de datos con respaldos diarios** y
**actualizaciones de un solo comando**. Todo corre en contenedores con Docker.

```
Internet ──► Caddy (HTTPS, puertos 80/443) ──► API + aplicación web (.NET) ──► PostgreSQL
                                                                      └──► respaldos diarios (carpeta ./respaldos)
```

Solo Caddy es visible desde internet. La API y la base de datos **no** tienen puertos abiertos al exterior.

## Qué necesitas

| Qué | Detalles |
|---|---|
| **Un servidor (VPS)** | Linux **Ubuntu 24.04**, **2 GB de RAM** como mínimo (compilar la aplicación consume memoria; con 1 GB puede fallar salvo que agregues *swap*). Elige un centro de datos cercano a México. |
| **Un dominio** | Por ejemplo `tienda.midominio.com`. El HTTPS **requiere** un dominio: el sistema no funciona por HTTP plano porque la cookie de sesión es segura. |
| **Acceso por SSH** | Usuario y llave o contraseña del servidor. |

Los precios de los servidores y dominios cambian; compáralos antes de contratar.

## 1. Apuntar el dominio al servidor

En el panel donde compraste el dominio, crea un registro **A** del dominio (o subdominio) con la **IP pública de tu servidor**.
Comprueba que ya responde antes de seguir (puede tardar unos minutos):

```
ping tienda.midominio.com
```

## 2. Preparar el servidor

Entra por SSH y ejecuta:

```bash
# Actualizar el sistema
sudo apt update && sudo apt upgrade -y

# Firewall: solo SSH, HTTP y HTTPS
sudo ufw allow OpenSSH
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw allow 443/udp
sudo ufw enable

# Instalar Docker (incluye "docker compose")
curl -fsSL https://get.docker.com | sudo sh
sudo usermod -aG docker $USER      # cierra la sesión SSH y vuelve a entrar para que surta efecto
```

Recomendado: entrar por **llave SSH** y desactivar el acceso por contraseña, y activar las actualizaciones de seguridad automáticas
(`sudo apt install unattended-upgrades`).

## 3. Descargar el sistema

```bash
git clone https://github.com/TU_USUARIO/CervezaERP.git
cd CervezaERP
```

## 4. Configurar

```bash
cp .env.example .env
chmod 600 .env          # solo tú puedes leerlo
nano .env
```

Llena, como mínimo:

- `DOMINIO`: tu dominio (por ejemplo `tienda.midominio.com`).
- `POSTGRES_PASSWORD`: una contraseña larga **solo con letras y números**. Genera una con `openssl rand -hex 24`.
- `INICIAL_USUARIO`, `INICIAL_NOMBRE_COMPLETO` e `INICIAL_CONTRASENA`: tu usuario **dueño**. La contraseña debe tener 8 caracteres o más.

El archivo `.env` tiene contraseñas: **nunca lo subas a git** (ya está en `.gitignore`).

## 5. Arrancar

```bash
docker compose up -d --build
```

La primera vez tarda varios minutos (descarga imágenes y compila). Qué ocurre, en orden:

1. Se crea la base de datos.
2. **Se aplican las migraciones** (`schema.sql` y `db/0*.sql`). Cada una se aplica una sola vez.
3. Arranca la API y se crea tu usuario dueño.
4. Caddy pide el certificado HTTPS a Let's Encrypt.

Revisa que todo esté bien:

```bash
docker compose ps                  # api debe decir "healthy"
docker compose logs -f api         # Ctrl+C para salir
```

Abre `https://tienda.midominio.com` e inicia sesión con tu usuario dueño.

### Después de entrar por primera vez

Borra `INICIAL_CONTRASENA` de `.env` (deja la línea vacía) y recrea la API:

```bash
nano .env
docker compose up -d
```

> El producto de ejemplo "Modelo Especial 355 ml lata" viene en el esquema inicial. Ajústalo o desactívalo desde **Catálogo**.

## Operación diaria

```bash
docker compose ps                       # estado de los servicios
docker compose logs --tail 100 api      # últimos mensajes de la API
docker compose restart api              # reiniciar la API
docker compose down                     # apagar todo (los datos se conservan en volúmenes)
```

## Actualizar a una versión nueva

```bash
sh deploy/actualizar.sh
```

Hace un **respaldo de la base**, descarga los cambios (`git pull`), reconstruye y reinicia. Las migraciones nuevas se aplican solas.
Las sesiones abiertas se conservan (las llaves de la cookie están en un volumen).

## Respaldos

El servicio `respaldos` guarda una copia comprimida de la base **cada 24 horas** en la carpeta `./respaldos` y conserva los
últimos 14 días (se cambia con `INTERVALO_HORAS` y `RETENCION_DIAS` en `.env`). Cada respaldo se **verifica** después de hacerse.

Respaldo manual:

```bash
docker compose exec respaldos sh /scripts/respaldar.sh una-vez
```

### ⚠️ Saca una copia fuera del servidor

Un respaldo guardado en el mismo servidor **no te protege** si el servidor se daña o se pierde. Copia la carpeta `respaldos/`
a otro lugar con regularidad. Opciones:

- **Desde tu computadora**, cada vez que quieras: `scp -r usuario@tu-servidor:CervezaERP/respaldos ./respaldos-tienda`
- **Automático**, con `rclone` hacia Google Drive u otro almacenamiento (`rclone sync ~/CervezaERP/respaldos remoto:respaldos-tienda`) en un `cron` diario.
- Activar los **snapshots/copias** que ofrece tu proveedor de servidores (como segunda capa).

### Restaurar un respaldo

```bash
docker compose stop api                                   # 1. detener la API
ls respaldos                                              # 2. elegir el archivo
docker compose run --rm -e CONFIRMAR=SI respaldos \
    sh /scripts/restaurar.sh /respaldos/cerveza_2026-12-11_030000.dump   # 3. restaurar (REEMPLAZA los datos actuales)
docker compose start api                                  # 4. volver a arrancar
```

**Servidor nuevo (desastre):** instala Docker, clona el repositorio, crea el `.env` (con la **misma** `POSTGRES_PASSWORD` o una nueva),
copia tu carpeta `respaldos/` y ejecuta `docker compose up -d --build`; luego restaura como arriba.

## Llevar al servidor los datos que ya tienes (opcional)

Si quieres conservar los datos de tu computadora, haz un respaldo de tu base local y restáuralo en el servidor.
Tu base local debe tener aplicadas todas las migraciones (`db/002` a `db/006`).

```bash
# En tu computadora
pg_dump -U postgres -Fc beerbusiness > mis_datos.dump
scp mis_datos.dump usuario@tu-servidor:CervezaERP/respaldos/
# En el servidor: detén la API y restaura como en "Restaurar un respaldo"
```

Para empezar **sin** datos de prueba, usa `db/utilidades/limpiar_datos_excepto_usuarios.sql` en tu base local antes del respaldo
(lee primero el encabezado del archivo: borra datos de forma irreversible).

## Seguridad: lista de revisión

- [ ] HTTPS funcionando (candado en el navegador). Es obligatorio.
- [ ] `.env` con permisos `600` y fuera de git. `INICIAL_CONTRASENA` borrada después del primer acceso.
- [ ] Contraseñas largas y distintas para el dueño y cada empleado. El sistema bloquea la cuenta 15 minutos tras 5 intentos fallidos y limita los intentos por IP.
- [ ] Firewall activo (solo 22, 80 y 443). La base de datos y la API no se publican.
- [ ] Acceso al servidor por llave SSH; actualizaciones automáticas de Ubuntu.
- [ ] **Respaldos copiados fuera del servidor** y **una restauración de prueba** hecha al menos una vez.
- [ ] Revisa de vez en cuando la bitácora (accesos fallidos, anulaciones, cambios de precio).

## Avisos de caída

Crea una cuenta gratuita en un servicio de monitoreo (por ejemplo UptimeRobot) y vigila `https://tienda.midominio.com/api/salud`:
te avisará por correo si el sistema deja de responder.

## Probarlo primero en tu computadora (Windows con Docker Desktop)

Es la mejor forma de comprobar que todo funciona antes de gastar en un servidor. Es **idéntico** al despliegue real, solo que con el
dominio `localhost` y un certificado de prueba.

1. **Abre Docker Desktop** y espera a que diga *Engine running*.
2. En PowerShell, dentro de la carpeta del proyecto, crea el archivo de configuración:

   ```powershell
   Copy-Item .env.example .env
   notepad .env
   ```

3. Llena el `.env` (guárdalo como **UTF-8**; sin comillas ni espacios alrededor del `=`):

   ```
   DOMINIO=localhost
   HSTS_MAX_AGE=0
   POSTGRES_PASSWORD=unaContrasenaSoloConLetrasYNumeros123
   INICIAL_USUARIO=sergio
   INICIAL_NOMBRE_COMPLETO=Sergio Juárez
   INICIAL_CONTRASENA=una-contrasena-larga-123
   ```

   Si los puertos 80 o 443 de tu PC están ocupados (puedes comprobarlo con `netstat -ano | findstr ":443"`), agrega también
   `HTTP_PORT=8080` y `HTTPS_PORT=8443`, y entra después por `https://localhost:8443`.

4. Arranca (la primera vez tarda varios minutos: descarga imágenes y compila):

   ```powershell
   docker compose up -d --build
   docker compose ps
   ```

   Todo debe quedar en `running`/`healthy` (el servicio `migraciones` aparece como `exited (0)`: es correcto, solo corre una vez).
   Para ver qué pasa mientras arranca: `docker compose logs -f api`.

5. Abre **https://localhost**. El navegador avisará que la conexión no es privada: es el certificado de prueba de Caddy.
   Acepta la excepción (*Avanzado → Continuar a localhost*) e inicia sesión con tu usuario dueño.

Qué conviene probar:

- Registrar una compra, una venta, un gasto y hacer un corte de caja.
- `docker compose down` y luego `docker compose up -d`: los datos **se conservan**.
- Un respaldo y una restauración (ver "Respaldos"): `docker compose exec respaldos sh /scripts/respaldar.sh una-vez` y revisa la carpeta `respaldos`.

Para empezar de cero **borrando todos los datos de prueba** (¡irreversible!): `docker compose down -v`.

## Problemas frecuentes

| Síntoma | Qué revisar |
|---|---|
| El sitio no abre o el navegador dice "no es seguro" | El dominio debe apuntar a la IP del servidor y los puertos 80 y 443 deben estar abiertos. Mira `docker compose logs caddy`. |
| `api` no llega a "healthy" | `docker compose logs api`. Casi siempre es la cadena de conexión o la contraseña de la base. |
| Dice "No hay usuarios…" en el log | Faltan `INICIAL_USUARIO` / `INICIAL_CONTRASENA` en `.env`. Agrégalos y ejecuta `docker compose up -d`. |
| `migraciones` termina con error | `docker compose logs migraciones`. Si dice que la base ya tiene tablas sin historial, estás usando una base que no es nueva: restaura un respaldo en lugar de migrar. |
| "Demasiados intentos seguidos" | Es el límite de inicio de sesión por IP: espera un minuto. |
| El servidor se queda sin memoria al compilar | Usa un servidor de 2 GB o agrega *swap*. |
