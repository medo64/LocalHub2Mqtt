#!/bin/sh
set -e

OS_DESCRIPTION="$( cat /etc/os-release | grep 'PRETTY_NAME' | cut -d'"' -sf2 | xargs )"
OS_ARCHITECTURE="$(uname -m )"
echo "$(date +"%F $(nmeter -d0 '%3t' | head -n1)") <I> Init: $OS_DESCRIPTION ($OS_ARCHITECTURE)"

if [ "$LOCALHUB_HOST" = "" ]; then
    export LOCALHUB_HOST=$( jq -r '.localhub_host' /data/options.json 2>/dev/null )
fi
if [ "$LOCALHUB_NET" = "" ]; then
    export LOCALHUB_NET=$( jq -r '.localhub_net' /data/options.json 2>/dev/null )
fi
if [ "$LOCALHUB_CLIENT" = "" ]; then
    export LOCALHUB_CLIENT=$( jq -r '.localhub_client' /data/options.json 2>/dev/null )
fi
if [ "$LOCALHUB_SECRET" = "" ]; then
    export LOCALHUB_SECRET=$( jq -r '.localhub_secret' /data/options.json 2>/dev/null )
fi

if [ "$HA_MQTT_HOST" = "" ]; then
    export HA_MQTT_HOST=$( jq -r '.ha_mqtt_host // core-mosquitto' /data/options.json 2>/dev/null || echo "core-mosquitto" )
fi
if [ "$HA_MQTT_PORT" = "" ]; then
    export HA_MQTT_PORT=$( jq -r '.ha_mqtt_port // 1883' /data/options.json 2>/dev/null || echo 1883 )
fi
if [ "$HA_MQTT_USERNAME" = "" ]; then
    export HA_MQTT_USERNAME=$( jq -r '.ha_mqtt_user' /data/options.json 2>/dev/null )
fi
if [ "$HA_MQTT_PASSWORD" = "" ]; then
    export HA_MQTT_PASSWORD=$( jq -r '.ha_mqtt_password' /data/options.json 2>/dev/null )
fi

if [ "$LOG_LEVEL" = "" ]; then
    export LOG_LEVEL=$( jq -r '.log+level' /data/options.json 2>/dev/null )
fi

exec ./lh2mqtt                             \
    --localhub-host   "$LOCALHUB_HOST"     \
    --localhub-net    "$LOCALHUB_NET"      \
    --localhub-client "$LOCALHUB_CLIENT"   \
    --localhub-secret "$LOCALHUB_SECRET"   \
    --mqtt-host       "$HA_MQTT_HOST"      \
    --mqtt-port       "$HA_MQTT_PORT"      \
    --mqtt-username   "$HA_MQTT_USERNAME"  \
    --mqtt-password   "$HA_MQTT_PASSWORD"  \
    --log-level       "$LOG_LEVEL"
