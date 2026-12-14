LocalHub to MQTT
================

Bridge between Home Assistant MQTT and YoLink Local Hub.


## Configuration

The following variables have to be set:
~~~sh
LOCALHUB_IP=<localhub-ip>
LOCALHUB_NET=<localhub-netid>
LOCALHUB_CLIENT=<localhub-clientid>
LOCALHUB_SECRET=<localhub-secret>

HA_MQTT_IP=<homeassistant-mqtt-ip>
HA_MQTT_USERNAME=<homeassistant-mqtt-username>
HA_MQTT_PASSWORD=<homeassistant-mqtt-password>
~~~

Or alternatively, you need to use the program arguments:
~~~sh
lh2mqtt                                              \
    --localhub-ip     <localhub-ip>                  \
    --localhub-net    <localhub-netid>               \
    --localhub-client <localhub-clientid>            \
    --localhub-secret <localhub-secret>              \
    --mqtt-ip         <homeassistant-mqtt-ip>        \
    --mqtt-username   <homeassistant-mqtt-username>  \
    --mqtt-password   <homeassistant-mqtt-password>
~~~
