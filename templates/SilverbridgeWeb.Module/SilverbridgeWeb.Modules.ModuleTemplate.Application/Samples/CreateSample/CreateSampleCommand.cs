using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Application.Samples.CreateSample;

public sealed record CreateSampleCommand(string Name) : ICommand<Guid>;
