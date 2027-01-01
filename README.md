LocalHub to MQTT
================

Bridge between Home Assistant MQTT and YoLink Local Hub.
Notice this won't work without Local Hub.

While the existing YoLink integration works perfectly, it does not work if Internet works down.
As an alternative, YoLink allows for local control with its [Local Hub (YS1606)](https://shop.yosmart.com/products/ys1606) device.
This application will use Local Hub and MQTT integration to push YoLink sensors to Home Assistant.

The following sensors are supported:

| Category         | Device                                                                                 | Comment      |
|------------------|----------------------------------------------------------------------------------------|--------------|
| Door sensor      | [Door Sensor](https://shop.yosmart.com/products/ys7704)                                |              |
| Leak sensor      | [Water Leak Sensor 1](https://shop.yosmart.com/products/ys7903)                        |              |
|                  | [Water Leak Sensor 2](https://shop.yosmart.com/products/ys7904g)                       | (not tested) |
| Motion sensor    | [Indoor Motion Sensor](https://shop.yosmart.com/products/ys7804)                       |              |
| Outlet           | [Energy Plug, 15A](https://shop.yosmart.com/products/ys6614)                           | (not tested) |
|                  | [Smart Plug with Power Monitoring](https://shop.yosmart.com/products/ys6602)           |              |
| Switch           | [Dimmer Switch](https://shop.yosmart.com/products/ys5707)                              |              |
|                  | [FlexSwitch](https://shop.yosmart.com/products/ys5709)                                 |              |
|                  | [In-Wall Switch 2](https://shop.yosmart.com/products/ys5708)                           |              |
| TH sensor        | [Temperature & Humidity Sensor](https://shop.yosmart.com/products/ys8003)              |              |
|                  | [Temperature Sensor YS8017](https://shop.yosmart.com/products/ys8017)                  | (not tested) |
|                  | [Weatherproof Temperature & Humidity Sensor](https://shop.yosmart.com/products/ys8005) |              |
| Vibration sensor | [Vibration Sensor](https://shop.yosmart.com/products/ys7201)                           |              |


## Installation

1. Assumption is that you have SSL configured in Home Assistant with port 443
used for HTTTPS access and nothing running on port 80.

2. Go back to the **Settings**, **Apps**, **Install App**, click on "hamburger
menu" (⋮) and select click **Repositories**. Fill in `https://github.com/Medo64/LocalHub2Mqtt`
and click **Add**. Once repository is added, go back to **Install App** and
select **HA Redirect**.

[![Open your Home Assistant instance and show the add app repository dialog with a specific repository URL pre-filled.](https://my.home-assistant.io/badges/supervisor_add_addon_repository.svg)](https://my.home-assistant.io/redirect/supervisor_add_addon_repository/?repository_url=https%3A%2F%2Fgithub.com%2FMedo64%2FLocalHub2Mqtt)

3. Click on the app and press **Install** and wait till the app is installed.

4. Adjust ports if needed (default is port 80 redirecting to 443).

5. Start the app by going to Info and click **Start**.

Now, when you access HTTP port, you should be redirected to HTTPS.


## Configuration

The following variables have to be set:
~~~sh
LOCALHUB_HOST=<localhub-host>
LOCALHUB_NET=<localhub-netid>
LOCALHUB_CLIENT=<localhub-clientid>
LOCALHUB_SECRET=<localhub-secret>

HA_MQTT_HOST=<homeassistant-mqtt-host>
HA_MQTT_PORT=<homeassistant-mqtt-port>
HA_MQTT_USERNAME=<homeassistant-mqtt-username>
HA_MQTT_PASSWORD=<homeassistant-mqtt-password>
~~~

Or alternatively, you need to use the program arguments:
~~~sh
lh2mqtt                                              \
    --localhub-host   <localhub-host>                \
    --localhub-net    <localhub-netid>               \
    --localhub-client <localhub-clientid>            \
    --localhub-secret <localhub-secret>              \
    --mqtt-host       <homeassistant-mqtt-host>      \
    --mqtt-port       <homeassistant-mqtt-port>      \
    --mqtt-username   <homeassistant-mqtt-username>  \
    --mqtt-password   <homeassistant-mqtt-password>
~~~


### Where to Find YoLink Local Hub Configuration

The following YoLink configuration is needed, all found under Local Hub device:
* `<localhub-host>` is found under "three-dot" menu as "IP Address"
* `<localhub-netid>` is in "Local Network"/"General" under "Net Id"
* `<localhub-clientid>` is in "Local Network"/"Integrations" under "Client Id"
* `<localhub-secret>` is in "Local Network"/"Integrations" under "Client Secret"

For this integration to work, both "HTTP Protocol" and "MQTT Protocol" have to be enabled ("Local Network"/"Integrations").


### Where to Find Home Assistant MQTT Configuration

The following MQTT configuration is needed for integration to work:
* `<homeassistant-mqtt-host>` is IP address of your MQTT broker, for Mosquitto broker this is the same address as for Home Assistant
* `<homeassistant-mqtt-port>` is at "Settings"/"Apps"/"Mosquitto broker"/"Configuration" under "Network"/"Normal MQTT"
* `<homeassistant-mqtt-username>` is at "Settings"/"Apps"/"Mosquitto broker"/"Configuration" under "Logins"
* `<homeassistant-mqtt-password>` is at "Settings"/"Apps"/"Mosquitto broker"/"Configuration" under "Logins"

Here I assume you have Mosquitto broker app installed as Home Assistant app.
You can use any other MQTT too, but I assume you know where to find this information if you successfully integrated it with Home Assistant.


## Docker

If you are running Home Assistant in the docker, you can also get [LocalHub2MQTT docker image](https://hub.docker.com/r/medo64/localhub2mqtt).
