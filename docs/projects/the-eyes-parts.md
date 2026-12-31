# The Eye's parts and their drivers

> **Reference.** Every part of the Eye: what it is, where it is wired, which code drives it and how far it is.
> **Elsewhere:** how a driver works is in [the drivers' page](Nagwag.Devices.Drivers.md), and every pin, for the
> finished Eye and for the bench, is in [the pin plan](../../hardware/eye/electronics/pins.md).

![The Eye's parts at a glance: nothing is proved on the bench yet; the camera, the PIR and the LD2410C radar have real adapters and one bench run; the head's motors with their switch, the angle reader and the motors' two probes have real adapters with no bench run; the speaker, the thermal sensor and the white light with its current sensor run only as pretend; and the LD2450 radar, the ReSpeaker, the mute switch, the top light and the rest have no driver](diagrams/the-eyes-parts.svg)

Find the part in your hand in the first column, or a name from the code in the fourth. A driver is the class that runs a
part and protects it. Its port is the small interface it reaches the hardware through, its adapter is the class that
fills that port on the real board, and its pretend twin stands in where there is no hardware.

After a part's name, **ordered** means it is on [the order list][order] and nobody has written down there that it
arrived, and **not bought** means what it says. A part with neither is one Louis already has, or sits on the part named
beside it. The pins are the pin plan's, so that page is right if the two ever differ.

"How far" is one of four. **Proved** is real code shown to work on the bench. **Not proved** is a part with a real
adapter that no bench run has proved, even where no program makes it yet. **Pretend only** is a part with a pretend twin
and no real adapter, so only the twin can stand for it. **No driver** is a part no code of ours touches. No part is
proved yet. The camera, the PIR and the LD2410C have had [one run with our drivers][run24], which left many of their
cases open. A script, [not our driver][waves24], has timed the PIR's highs and lows.
The camera has since taken photos [from inside the printed front half][half27], with the Pi's own program, and a
script saw both sensors still answer; no driver of ours ran.
[The bench's index](../../hardware/eye/bench/README.md) lists every run.

A setting is one of the device service's, written as its section and its key. Where it says "none, always pretend", the
program has no choice to make.

## Seeing and sensing

| Part, as bought | What it does | Pins or bus | Driver, port, adapter | Pretend twin | Setting | Data sheet, wiring | How far |
|---|---|---|---|---|---|---|---|
| Raspberry Pi Camera Module 3, standard, 76° | takes the pictures | the camera's ribbon, no header pin | `CameraDriver`, over `ICameraHardware`, filled by `RpicamCameraHardware`; health `camera_module`; a second port, `ICameraFeedPort`, for a camera kept open, is filled by `RpicamFeedPort`, and `FedCameraHardware`, which fills `ICameraHardware` over it, is made only with `CameraFeed:KeepOpen` on; a third, `ICameraPower`, whether it has its power, is filled by `SysfsCameraPower`, which the driver's `HeatWatch` asks every 10 seconds | `PretendCamera`; under the real driver, `PretendCameraHardware`; for the camera kept open, `PretendCameraFeedPort`; for its power, `PretendCameraPower`, in the tests alone | `Composition:Camera` picks real or pretend; the `CameraStill` section has the picture's numbers, and `Mounting`, for a camera that sits upside down; `Retries:CameraLookPeriod`, how often a failed one is looked at | no sheet listed; [camera guide][cam] | not proved; [first run][run24] |
| HC-SR501 PIR (Louis has one, and a second is ordered) | notices warm movement | [GPIO23][pins] | `PresenceSensorDriver`, with `HeatSensorWatch`, over `ISensorLine`, each line handed out by `GpioLines`, which fills `ISensorLines`; health `heat_sensor` | `PretendPresenceSensor`; under the real driver, `PretendSensorLine` | `Composition:Presence`; `PresenceWiring:HeatSensorPin`; `PresenceSensors:LinesPeriod`, `:FaultsToLatch`, `:FaultWindow` and `:UnreadableNoteGap`; `Retries:LongestPinRelease` | [sheets][ds-r]; [wiring][pir] | not proved; [first run][run24] |
| Hi-Link LD2410C radar, on the bench until the LD2450 takes its place | says someone is there, and how far away | [GPIO24 for its OUT line, GPIO15 for its reports][pins] | `PresenceSensorDriver`, with `RadarWatch`, over `ISensorLine`, each line handed out by `GpioLines`, which fills `ISensorLines`, and over `IRadarSerialPort`, filled by `SerialRadarPort`; health `radar` | `PretendPresenceSensor`; under the real driver, `PretendSensorLine` and `PretendRadarPort` | `Composition:Presence`; `PresenceWiring:RadarOutPin` and `PresenceWiring:RadarPortName`; `PresenceSensors:LinesPeriod`, `:LinkSilenceBound`, `:ReopenFirstDelay`, `:ReopenMaxDelay` and `:UnreadableNoteGap`; `Retries:LongestPinRelease` | [sheets][ds-r]; [wiring][pir] | not proved; [first run][run24] |
| Hi-Link LD2450 tracking radar (ordered) | says where someone is, so the camera can turn there | [GPIO14 and 15][pins] | none yet, it is N7.11; it has no OUT line, which today's radar driver reads | none | none | [sheets][ds-r]; no wiring guide yet | no driver |
| Thermal sensor, 80 by 62 (not bought; our pick, which Louis hasn't confirmed) | sees warmth as a grid | [SPI on GPIO7, 9, 10 and 11, ready on 5, reset on 16; I2C 0x40][pins] | none; its contract is `IThermalSensor`, whose grid is 32 by 24, so this sensor doesn't fit it yet; health `thermal_sensor` | `PretendThermalSensor` | none, always pretend | no sheet listed; no wiring guide yet | pretend only |

## Turning the head

**The head's driver is written, but the program doesn't use it yet.** `HeadDriver` runs in the tests alone, over pretend
motors, pretend probes and a pretend switch. The device service has no way to pick it, so an aim there only ever reaches
`PretendCamera`. The real adapters are written: one for a motor's pulse, one for
the angle reader, one for a probe, and one for each of the switch's two wires. None has run on the board, and nothing in
the program makes any of them.

**The service can also run an Eye without motors.** With `Composition:Head` set to `None` its head reads as not fitted,
which is no fault, and it never turns. Its camera is `PretendCamera.WithoutMotors()`, or the real one, `CameraDriver`,
which runs only that way. The real one has run so in the tests alone, over pretend camera hardware.

| Part, as bought | What it does | Pins or bus | Driver, port, adapter | Pretend twin | Setting | Data sheet, wiring | How far |
|---|---|---|---|---|---|---|---|
| DFRobot SER0047 servo with angle feedback, two (ordered) | turn and nod the camera | [GPIO12 turns, GPIO13 nods][pins] | `HeadDriver`, over `IPulseOutput` for each motor's pulse, filled by `PwmPulseOutput`, and over `IVoltageInput` for its angle, the next row; health `head_position`, which reads as not fitted while the real camera runs, since that is an Eye without motors | the aim of `PretendCamera`; under the real driver, in the tests alone, `PretendServo` | `Composition:Head` picks the aim of `PretendCamera`, or at `None` leaves the head out, as the real camera needs; none picks `HeadDriver` | [sheets][ds-m]; [motor kit][kit] | not proved |
| ADS1115 angle reader (ordered) | reads both motors' angles, and later the mute switch | [I2C 0x48][i2c]; [the motors' angles on AIN0 and AIN1][ain] | `HeadDriver`, over `IVoltageInput`, one for each motor, filled by an input of `Ads1115`; nothing reads the mute switch yet | the angle wire of `PretendServo`, in the tests alone | none | [sheets][ds-b]; [motor kit][kit] | not proved |
| The motors' switch, our own circuit (not built) | cuts the motors' 5 V when the head's driver stops | [GPIO8 taps it, GPIO25 reads it back][pins] | `HeadDriver`, over `IHeartbeatLine`, which taps it, filled by `GpioHeartbeatLine`, and `ISupplySense`, which reads it back, filled by `GpioSupplySense`, both on pins `GpioLines` owns; health `servo_supply`, which the device service doesn't watch yet | `PretendSupplySwitch`, in the tests alone | none | [sheets][ds-s]; [the switch][sw] | not proved |
| TowerPro MG90S servo, two (ordered) | nothing our software uses | none | none, on purpose: it reports no angle, and [record 0004][r4] lets our software turn only a motor whose angle it can read | none | none | [sheets][ds-m]; [why not][kit-may] | no driver |

## Sound

Everything here but the speaker and the mute switch sits on one board, the ReSpeaker.
[Record 0004][r4] names N7.12.1 to N7.12.3 as the work that builds its drivers.

| Part, as bought | What it does | Pins or bus | Driver, port, adapter | Pretend twin | Setting | Data sheet, wiring | How far |
|---|---|---|---|---|---|---|---|
| Seeed ReSpeaker 2-Mics Pi HAT (ordered); PiShop also calls it a "Pi pHAT" | carries the sound chip, the speaker's amplifier, the microphones, three LEDs and a button | [I2S on GPIO18 to 21; I2C 0x1A][pins] | none yet; planned for version 1, with the WM8960 chip | none | none | [sheets][ds-b]; no wiring guide yet | no driver |
| Speaker, 8 ohm 5 W (ordered) | speaks | the ReSpeaker's speaker socket | none yet; its contract is `ISpeaker`, which takes words; a finished sound for it is a `SpeechSound`, which only the pretend twin plays; health `speaker` | `PretendSpeaker`, whose sounds take as long as they last | `Speech:MaxCharacters`, `:Deadline`, `:Cooldown` and `:VolumePercent`, which the service holds; always pretend | no sheet listed; no wiring guide yet | pretend only |
| The ReSpeaker's two microphones | listen | [GPIO20 brings their sound in][pins] | none yet; health `microphones` | none | none | [sheets][ds-b]; no wiring guide yet | no driver |
| The ReSpeaker's three LEDs | nothing yet | [GPIO10 and 11, shared with the thermal sensor][pins] | none yet | none | none | [sheets][ds-b] | no driver |
| The ReSpeaker's button | nothing yet | [GPIO17][pins] | none yet | none | none | [sheets][ds-b] | no driver |
| Mute switch, 8011PCB-SH (not bought) | cuts the microphones, and says so | [the ADS1115's input AIN2][ain] | none yet | none | none | [its read-back][mute]; no wiring guide yet | no driver |

**Check which ReSpeaker came before anything rests on it.** Seeed also sells a version 2 of the same board, with another
sound chip, the TLV320AIC3104, and PiShop's page gives no version number. On the bench, `i2cdetect -y 1` lists what
answers on the I2C bus: [0x1A is version 1, and 0x18 is version 2][gpio17]. If it is version 2, stop there. The data
sheet and the speaker's volume limits we worked out are for version 1's chip, and don't fit it.

**Count the speakers too.** The maker's photos show two boxes on one 4-pin plug, though its text says one. That plug
doesn't fit the ReSpeaker's 2-pin socket. The Eye uses one box, and how it is joined is in
[the parts list](../../hardware/eye/electronics/parts.md).

## Light and heat

| Part, as bought | What it does | Pins or bus | Driver, port, adapter | Pretend twin | Setting | Data sheet, wiring | How far |
|---|---|---|---|---|---|---|---|
| The white light in the ball: one 3 W LED, its LDD-700H driver and its KSD-60 heat switch (not bought; its circuit isn't drawn) | lights what the camera looks at | [command GPIO27, heartbeat 22, inhibit 26][pins]; [read back on the second ADS1115's AIN0 and AIN1][ain] | `InfraredLightsDriver`, over `ILightsHardware`, with no adapter; health `infrared_lights`. Both names are from the infrared light the Eye no longer has | `PretendLightsHardware`, under the real driver | none, always pretend; `Lights:HistoryFolder` is where the driver keeps its history | no sheet listed; no wiring guide yet | pretend only |
| INA219 current sensor for that light (not bought) | proves the light is on | [I2C 0x41][i2c] | the current read through `ILightsHardware`, with no adapter | `PretendLightsHardware` | none, always pretend | [sheets][ds-b]; no wiring guide yet | pretend only |
| DS18B20 temperature probes (not bought, none of the five; the motors' two are to be the maker's own DS18B20+, since the driver refuses copies whose fixed bytes are wrong) | on the bench, both motors' cases; in the finished Eye five: both motors' cases, the light's plate, the air by the camera and the air by the turning motor | [1-Wire][w1]: on the bench, GPIO4 at 12 bits; in the finished Eye at 10 bits, the plate's, the camera air's and the nodding motor's on GPIO4, and the body air's and the turning motor's on GPIO24 once the LD2410C is gone | for the motors' two, `HeadDriver`, over `ITemperatureProbe`, filled by `OneWireTemperatureProbe`; for the other three, none yet | for the motors' two, `PretendTemperatureProbe`, in the tests alone; the light's own temperature is one of `PretendLightsHardware`'s readings | none | [sheet, an old copy][ds-t]; [motor kit][kit] | the motors' two not proved, the other three no driver |
| The top light, on the body, with an INA219 of its own (not bought; it comes last, as N7.10) | a strong light | [command GPIO6, the ball light's heartbeat and inhibit][pins]; [I2C 0x44][i2c]; [read back on the second ADS1115's AIN2 and AIN3][ain] | none | none | none | [sheets][ds-b] for the INA219; no wiring guide yet | no driver |
| A second ADS1115 (not bought) | reads back each light's latch and 24 V switch | [I2C 0x49][i2c]; [the ball light on AIN0 and AIN1, the top light on AIN2 and AIN3][ain] | none yet | none | none | [sheets][ds-b]; no wiring guide yet | no driver |

The Pi, the supplies, the converter, the cables and the resistors need no driver, so they have no row. They are in
[the parts list](../../hardware/eye/electronics/parts.md) and [the order list][order]. The Pi's chip has a
thermometer in it, which needs no wire. `PiTemperatureReader` reads that over `IPiThermometer`, filled by
`SysfsPiThermometer`, with `PretendPiThermometer` as its pretend twin. The device's health says what it reads, at
`nagwag://health`, and the real camera's driver has it read every 10 seconds. It isn't proved on a Pi.

---
[Docs index](../README.md) · Related: [The drivers](Nagwag.Devices.Drivers.md) · [The pretend devices](Nagwag.Devices.Emulators.md) · [The device service](Nagwag.Devices.Service.md) · [Projects](README.md)

[pins]: ../../hardware/eye/electronics/pins.md#the-40-pin-header
[i2c]: ../../hardware/eye/electronics/pins.md#the-i2c-bus
[ain]: ../../hardware/eye/electronics/pins.md#the-angle-readers-four-inputs
[w1]: ../../hardware/eye/electronics/pins.md#the-1-wire-lines-and-their-probes
[ds-t]: ../../hardware/eye/electronics/records/datasheets.md#the-temperature-probes-the-thermal-board-and-the-screw-terminals
[mute]: ../../hardware/eye/electronics/pins.md#the-mutes-read-back
[order]: ../../hardware/eye/electronics/order-list.md
[cam]: ../../hardware/eye/guides/connect-the-bench-camera.md
[pir]: ../../hardware/eye/electronics/connect-the-pir-and-radar.md
[run24]: ../../hardware/eye/bench/2026-12-24-camera-pir-radar/README.md
[waves24]: ../../hardware/eye/bench/2026-12-24-pir-highs-and-lows/README.md
[half27]: ../../hardware/eye/bench/2026-12-27-camera-in-the-front-half/README.md
[kit]: ../../hardware/eye/electronics/bench-motor-kit.md
[kit-may]: ../../hardware/eye/electronics/bench-motor-kit.md#what-may-turn-a-motor-here
[sw]: ../../hardware/eye/electronics/motor-switch/README.md
[ds-r]: ../../hardware/eye/electronics/records/datasheets.md#the-motion-sensor-and-the-radars
[ds-b]: ../../hardware/eye/electronics/records/datasheets.md#the-pi-its-sound-board-and-the-bus
[ds-m]: ../../hardware/eye/electronics/records/datasheets.md#the-motors
[ds-s]: ../../hardware/eye/electronics/records/datasheets.md#the-motors-switch
[r4]: ../adr/0004-a-devices-limits-live-in-the-device.md#exceptions
[gpio17]: ../../hardware/eye/electronics/pins.md#gpio17-is-really-taken
