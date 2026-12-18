using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.GetPostRequests;

/// <summary>The most recent requests, newest first.</summary>
public sealed record GetPostRequestsQuery : IQuery<IReadOnlyCollection<SocialPostRequestResponse>>;
