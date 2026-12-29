namespace SilverbridgeWeb.Modules.Users.Domain.Users;

public sealed class Permission
{
    public static readonly Permission GetUser = new("users:read");
    public static readonly Permission ModifyUser = new("users:update");
    public static readonly Permission ModifyRoles = new("users:roles:update");
    public static readonly Permission ManageCoaches = new("users:coaches:manage");
    public static readonly Permission GetEvents = new("events:read");
    public static readonly Permission SearchEvents = new("events:search");
    public static readonly Permission ModifyEvents = new("events:update");
    public static readonly Permission GetArticles = new("news:read");
    public static readonly Permission SearchArticles = new("news:search");
    public static readonly Permission CreateArticles = new("news:create");
    public static readonly Permission UpdateArticles = new("news:update");
    public static readonly Permission PublishArticles = new("news:publish");
    public static readonly Permission DeleteArticles = new("news:delete");
    public static readonly Permission UploadArticleMedia = new("news:media:upload");
    public static readonly Permission ModifyNewsCategories = new("news:categories:update");
    public static readonly Permission GetTicketTypes = new("ticket-types:read");
    public static readonly Permission ModifyTicketTypes = new("ticket-types:update");
    public static readonly Permission GetCategories = new("categories:read");
    public static readonly Permission ModifyCategories = new("categories:update");
    public static readonly Permission GetCart = new("carts:read");
    public static readonly Permission AddToCart = new("carts:add");
    public static readonly Permission RemoveFromCart = new("carts:remove");
    public static readonly Permission GetOrders = new("orders:read");
    public static readonly Permission CreateOrder = new("orders:create");
    public static readonly Permission GetTickets = new("tickets:read");
    public static readonly Permission CheckInTicket = new("tickets:check-in");
    public static readonly Permission GetEventStatistics = new("event-statistics:read");
    public static readonly Permission ViewBookings = new("bookings:read");
    public static readonly Permission AddFacilities = new("bookings:facilities:create");
    public static readonly Permission CreateBookings = new("bookings:create");
    public static readonly Permission ApproveBookings = new("bookings:approve");
    public static readonly Permission UpdateBookings = new("bookings:update");
    public static readonly Permission DeleteBookings = new("bookings:delete");
    public static readonly Permission ReadPayments = new("payments:read");
    public static readonly Permission RefundPayments = new("payments:refund");
    public static readonly Permission ManagePayments = new("payments:manage");
    public static readonly Permission ReadSocialPosts = new("social:read");
    public static readonly Permission WriteSocialPosts = new("social:write");
    public static readonly Permission ApproveSocialPosts = new("social:approve");
    public static readonly Permission ReadCoachingLibrary = new("coaching:read");
    public static readonly Permission WriteCoachingLibrary = new("coaching:write");
    public static readonly Permission ManageCoachingLibrary = new("coaching:manage");

    public Permission(string code)
    {
        Code = code;
    }

    public string Code { get; }
}
