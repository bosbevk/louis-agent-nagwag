using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Hosting;

var camera = new PretendCamera();
var presence = new PretendPresenceSensor();
var thermal = new PretendThermalSensor();
await using var service = DeviceServiceBuilder.Create(args)
    .WithCamera(camera)
    .WithPresenceSensor(presence)
    .WithThermalSensor(thermal)
    .Build();
await service.RunAsync();
