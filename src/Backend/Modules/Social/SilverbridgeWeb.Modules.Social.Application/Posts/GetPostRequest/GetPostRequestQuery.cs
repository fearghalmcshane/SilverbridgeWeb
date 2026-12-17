using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.GetPostRequest;

public sealed record GetPostRequestQuery(Guid RequestId) : IQuery<SocialPostRequestResponse>;
