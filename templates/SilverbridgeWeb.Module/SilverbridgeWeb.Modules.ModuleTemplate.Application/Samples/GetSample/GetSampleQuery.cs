using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Application.Samples.GetSample;

public sealed record GetSampleQuery(Guid SampleId) : IQuery<SampleResponse>;
