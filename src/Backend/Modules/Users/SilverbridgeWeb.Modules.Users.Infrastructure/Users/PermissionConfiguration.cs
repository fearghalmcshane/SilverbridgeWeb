using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SilverbridgeWeb.Modules.Users.Domain.Users;

namespace SilverbridgeWeb.Modules.Users.Infrastructure.Users;

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permissions");

        builder.HasKey(p => p.Code);

        builder.Property(p => p.Code).HasMaxLength(100);

        builder.HasData(
            Permission.GetUser,
            Permission.ModifyUser,
            Permission.ModifyRoles,
            Permission.GetEvents,
            Permission.SearchEvents,
            Permission.ModifyEvents,
            Permission.GetArticles,
            Permission.SearchArticles,
            Permission.CreateArticles,
            Permission.UpdateArticles,
            Permission.PublishArticles,
            Permission.DeleteArticles,
            Permission.UploadArticleMedia,
            Permission.ModifyNewsCategories,
            Permission.GetTicketTypes,
            Permission.ModifyTicketTypes,
            Permission.GetCategories,
            Permission.ModifyCategories,
            Permission.GetCart,
            Permission.AddToCart,
            Permission.RemoveFromCart,
            Permission.GetOrders,
            Permission.CreateOrder,
            Permission.GetTickets,
            Permission.CheckInTicket,
            Permission.GetEventStatistics,
            Permission.ViewBookings,
            Permission.AddFacilities,
            Permission.CreateBookings,
            Permission.ApproveBookings,
            Permission.UpdateBookings,
            Permission.DeleteBookings,
            Permission.ReadPayments,
            Permission.RefundPayments,
            Permission.ManagePayments,
            Permission.ReadSocialPosts,
            Permission.WriteSocialPosts,
            Permission.ApproveSocialPosts,
            Permission.ManageCoaches,
            Permission.ReadCoachingLibrary,
            Permission.WriteCoachingLibrary,
            Permission.ManageCoachingLibrary);

        builder
            .HasMany<Role>()
            .WithMany()
            .UsingEntity(joinBuilder =>
            {
                joinBuilder.ToTable("role_permissions");

                joinBuilder.HasData(
                    // Member permissions
                    CreateRolePermission(Role.Member, Permission.GetUser),
                    CreateRolePermission(Role.Member, Permission.ModifyUser),
                    CreateRolePermission(Role.Member, Permission.SearchEvents),
                    CreateRolePermission(Role.Member, Permission.GetTicketTypes),
                    CreateRolePermission(Role.Member, Permission.GetCart),
                    CreateRolePermission(Role.Member, Permission.AddToCart),
                    CreateRolePermission(Role.Member, Permission.RemoveFromCart),
                    CreateRolePermission(Role.Member, Permission.GetOrders),
                    CreateRolePermission(Role.Member, Permission.CreateOrder),
                    CreateRolePermission(Role.Member, Permission.GetTickets),
                    CreateRolePermission(Role.Member, Permission.CheckInTicket),
                    // Communications Officer permissions
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.GetArticles),
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.SearchArticles),
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.CreateArticles),
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.UpdateArticles),
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.PublishArticles),
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.DeleteArticles),
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.UploadArticleMedia),
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.ModifyNewsCategories),
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.ReadSocialPosts),
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.WriteSocialPosts),
                    CreateRolePermission(Role.CommunicationsOfficer, Permission.ApproveSocialPosts),
                    // Booking Administrator permissions
                    CreateRolePermission(Role.BookingAdministrator, Permission.ViewBookings),
                    CreateRolePermission(Role.BookingAdministrator, Permission.AddFacilities),
                    CreateRolePermission(Role.BookingAdministrator, Permission.CreateBookings),
                    CreateRolePermission(Role.BookingAdministrator, Permission.ApproveBookings),
                    CreateRolePermission(Role.BookingAdministrator, Permission.UpdateBookings),
                    CreateRolePermission(Role.BookingAdministrator, Permission.DeleteBookings),
                    CreateRolePermission(Role.BookingAdministrator, Permission.GetUser),
                    // Treasurer permissions
                    CreateRolePermission(Role.Treasurer, Permission.ReadPayments),
                    CreateRolePermission(Role.Treasurer, Permission.RefundPayments),
                    CreateRolePermission(Role.Treasurer, Permission.ManagePayments),
                    // Coach permissions
                    CreateRolePermission(Role.Coach, Permission.ReadCoachingLibrary),
                    CreateRolePermission(Role.Coach, Permission.WriteCoachingLibrary),
                    // Coaching Officer permissions
                    CreateRolePermission(Role.CoachingOfficer, Permission.ReadCoachingLibrary),
                    CreateRolePermission(Role.CoachingOfficer, Permission.WriteCoachingLibrary),
                    CreateRolePermission(Role.CoachingOfficer, Permission.ManageCoachingLibrary),
                    CreateRolePermission(Role.CoachingOfficer, Permission.ManageCoaches),
                    // Admin permissions
                    CreateRolePermission(Role.Administrator, Permission.GetUser),
                    CreateRolePermission(Role.Administrator, Permission.ModifyUser),
                    CreateRolePermission(Role.Administrator, Permission.ModifyRoles),
                    CreateRolePermission(Role.Administrator, Permission.GetEvents),
                    CreateRolePermission(Role.Administrator, Permission.SearchEvents),
                    CreateRolePermission(Role.Administrator, Permission.ModifyEvents),
                    CreateRolePermission(Role.Administrator, Permission.GetArticles),
                    CreateRolePermission(Role.Administrator, Permission.SearchArticles),
                    CreateRolePermission(Role.Administrator, Permission.CreateArticles),
                    CreateRolePermission(Role.Administrator, Permission.UpdateArticles),
                    CreateRolePermission(Role.Administrator, Permission.PublishArticles),
                    CreateRolePermission(Role.Administrator, Permission.DeleteArticles),
                    CreateRolePermission(Role.Administrator, Permission.UploadArticleMedia),
                    CreateRolePermission(Role.Administrator, Permission.ModifyNewsCategories),
                    CreateRolePermission(Role.Administrator, Permission.GetTicketTypes),
                    CreateRolePermission(Role.Administrator, Permission.ModifyTicketTypes),
                    CreateRolePermission(Role.Administrator, Permission.GetCategories),
                    CreateRolePermission(Role.Administrator, Permission.ModifyCategories),
                    CreateRolePermission(Role.Administrator, Permission.GetCart),
                    CreateRolePermission(Role.Administrator, Permission.AddToCart),
                    CreateRolePermission(Role.Administrator, Permission.RemoveFromCart),
                    CreateRolePermission(Role.Administrator, Permission.GetOrders),
                    CreateRolePermission(Role.Administrator, Permission.CreateOrder),
                    CreateRolePermission(Role.Administrator, Permission.GetTickets),
                    CreateRolePermission(Role.Administrator, Permission.CheckInTicket),
                    CreateRolePermission(Role.Administrator, Permission.GetEventStatistics),
                    CreateRolePermission(Role.Administrator, Permission.ViewBookings),
                    CreateRolePermission(Role.Administrator, Permission.AddFacilities),
                    CreateRolePermission(Role.Administrator, Permission.CreateBookings),
                    CreateRolePermission(Role.Administrator, Permission.ApproveBookings),
                    CreateRolePermission(Role.Administrator, Permission.UpdateBookings),
                    CreateRolePermission(Role.Administrator, Permission.DeleteBookings),
                    CreateRolePermission(Role.Administrator, Permission.ReadPayments),
                    CreateRolePermission(Role.Administrator, Permission.RefundPayments),
                    CreateRolePermission(Role.Administrator, Permission.ManagePayments),
                    CreateRolePermission(Role.Administrator, Permission.ReadSocialPosts),
                    CreateRolePermission(Role.Administrator, Permission.WriteSocialPosts),
                    CreateRolePermission(Role.Administrator, Permission.ApproveSocialPosts),
                    CreateRolePermission(Role.Administrator, Permission.ManageCoaches),
                    CreateRolePermission(Role.Administrator, Permission.ReadCoachingLibrary),
                    CreateRolePermission(Role.Administrator, Permission.WriteCoachingLibrary),
                    CreateRolePermission(Role.Administrator, Permission.ManageCoachingLibrary));
            });
    }

    private static object CreateRolePermission(Role role, Permission permission)
    {
        return new
        {
            RoleName = role.Name,
            PermissionCode = permission.Code
        };
    }
}
