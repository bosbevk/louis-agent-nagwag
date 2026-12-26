using Nagwag.Devices.Service.FailingHost;

// Built and run as the service's own program does, on the part the test asked to fail.
await using var service = FailingComposition.Compose(args).Build();
await service.RunAsync();
