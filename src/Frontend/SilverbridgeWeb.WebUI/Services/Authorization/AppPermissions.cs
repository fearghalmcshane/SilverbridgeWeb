namespace SilverbridgeWeb.WebUI.Services.Authorization;

internal static class AppPermissions
{
    public const string ViewBookings = "bookings:read";
    public const string AddFacilities = "bookings:facilities:create";
    public const string CreateBookings = "bookings:create";
    public const string ApproveBookings = "bookings:approve";
    public const string UpdateBookings = "bookings:update";
    public const string DeleteBookings = "bookings:delete";
    public const string ReadPayments = "payments:read";
    public const string RefundPayments = "payments:refund";
    public const string ManagePayments = "payments:manage";
    public const string ReadSocialPosts = "social:read";
    public const string WriteSocialPosts = "social:write";
    public const string ApproveSocialPosts = "social:approve";
    public const string ReadCoachingLibrary = "coaching:read";
    public const string WriteCoachingLibrary = "coaching:write";
    public const string ManageCoachingLibrary = "coaching:manage";
    public const string ManageCoaches = "users:coaches:manage";
}
