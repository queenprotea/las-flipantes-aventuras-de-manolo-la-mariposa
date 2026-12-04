#!/bin/zsh
# Uso: ./probar-linux-mac.sh [mac|linux]   (dónde corre el servidor; por omisión, mac)
# Requiere Docker Desktop encendido y la imagen postgres:17-alpine, que se usa como Linux.
set -u
cd "${0:A:h}"
SERVIDOR_EN=${1:-mac}
IP=$(ipconfig getifaddr en0)
PUERTO=8051
PFX=certificados/torres-server.pfx
CLAVE_PFX=prueba-tls
LINUX_IMAGEN=postgres:17-alpine

dotnet build Torres.TransportTlsSpike.Server -v q -nologo >/dev/null || exit 1
dotnet build Torres.TransportTlsSpike.Client -v q -nologo >/dev/null || exit 1
for p in Server Client; do
  dotnet publish Torres.TransportTlsSpike.$p -c Release -r linux-musl-arm64 --self-contained -o publish-linux/$p -nologo -v q >/dev/null || exit 1
done

[[ -f $PFX ]] || { mkdir -p certificados; dotnet Torres.TransportTlsSpike.Server/bin/Debug/net10.0/Torres.TransportTlsSpike.Server.dll generate $PFX $CLAVE_PFX; }

if [[ $SERVIDOR_EN == linux ]]; then
  docker run --rm -d --name torres-tls-srv -p $PUERTO:$PUERTO -v "$PWD/publish-linux:/app:ro" -v "$PWD/certificados:/certs:ro" \
    --entrypoint /app/Server/Torres.TransportTlsSpike.Server $LINUX_IMAGEN serve $PUERTO tls /certs/torres-server.pfx $CLAVE_PFX >/dev/null
  ver_servidor() { docker logs torres-tls-srv 2>&1 }
  parar_servidor() { docker stop torres-tls-srv >/dev/null }
else
  REGISTRO=$(mktemp)
  dotnet Torres.TransportTlsSpike.Server/bin/Debug/net10.0/Torres.TransportTlsSpike.Server.dll serve $PUERTO tls $PFX $CLAVE_PFX > $REGISTRO 2>&1 &
  PID_SERVIDOR=$!
  ver_servidor() { cat $REGISTRO }
  parar_servidor() { kill $PID_SERVIDOR }
fi

for i in {1..30}; do ver_servidor | grep -q huella && break; sleep 0.5; done
HUELLA=$(ver_servidor | grep -o 'SHA-256 [0-9A-F]*' | cut -d' ' -f2)
echo "Servidor en $SERVIDOR_EN, $IP:$PUERTO, huella $HUELLA"

docker run --rm -v "$PWD/publish-linux:/app:ro" --entrypoint /app/Client/Torres.TransportTlsSpike.Client $LINUX_IMAGEN \
  $IP $PUERTO tls $HUELLA --name linux --peer > publish-linux/cliente-linux.log 2>&1 &
PID_LINUX=$!
sleep 2
dotnet Torres.TransportTlsSpike.Client/bin/Debug/net10.0/Torres.TransportTlsSpike.Client.dll $IP $PUERTO tls $HUELLA --name mac --peer > publish-linux/cliente-mac.log 2>&1
SALIDA_MAC=$?
wait $PID_LINUX
SALIDA_LINUX=$?

sleep 1
parar_servidor
echo "--- cliente Linux";  cat publish-linux/cliente-linux.log
echo "--- cliente Mac";    cat publish-linux/cliente-mac.log
(( SALIDA_MAC == 0 && SALIDA_LINUX == 0 )) && echo "PRUEBA: OK" || { echo "PRUEBA: FALLÓ"; exit 1; }
