using System.Net;
using System.Text;
using System.Text.Json;
using System.Web;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using SilverbridgeWeb.WebUI.Components.Bookings;
using SilverbridgeWeb.WebUI.Pages;
using SilverbridgeWeb.WebUI.Services;
using SilverbridgeWeb.WebUI.Services.ApiClients;
using SilverbridgeWeb.WebUI.Services.Bookings;

namespace SilverbridgeWeb.WebUI.ComponentTests;

public sealed class FacilityBookingsTests : IAsyncDisposable
{
    private static readonly Guid Hall = Guid.Parse("0198a000-0000-7000-8000-000000000001");
    private static readonly Guid TopField = Guid.Parse("0198a000-0000-7000-8000-000000000002");

    private readonly BunitContext _context = new();
    private readonly FakeApi _api = new();
    private readonly HttpClient _client;

    public FacilityBookingsTests()
    {
        _client = new HttpClient(_api) { BaseAddress = new Uri("http://api.test/") };
        _context.Services.AddMudServices();
        _context.Services.AddSingleton(new BookingsApiClient(_client));
        _context.Services.AddSingleton(new UsersApiClient(_client));
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Render<MudPopoverProvider>();
    }

    [Fact]
    public void WeekShowsEachBookingInItsFacilityRow()
    {
        _api.Bookings = [Booking("Bingo", Hall, ClubTime.Today.AddHours(20))];

        IRenderedComponent<FacilityBookings> cut = _context.Render<FacilityBookings>();

        IReadOnlyList<AngleSharp.Dom.IElement> rows = cut.FindAll(".facility-week tbody tr");
        rows.Should().HaveCount(2);
        rows[0].TextContent.Should().Contain("Hall").And.Contain("20:00–21:00").And.Contain("Bingo");
        rows[1].TextContent.Should().Contain("Top Field").And.NotContain("Bingo");
    }

    [Fact]
    public void BookingFromTheWeekStartsWithThatFacility()
    {
        IRenderedComponent<MudDialogProvider> dialogs = _context.Render<MudDialogProvider>();
        IRenderedComponent<FacilityBookings> cut = _context.Render<FacilityBookings>();

        cut.FindAll(".facility-week__add")[^1].Click();

        dialogs.WaitForAssertion(() => dialogs.Find(".booking-availability").TextContent.Should().Contain("Top Field is free"));
    }

    [Fact]
    public void RequestOutsideTheWeekIsListedAndCanBeApproved()
    {
        BookingItemResponse request = Booking("Summer camp", Hall, ClubTime.Today.AddDays(90).AddHours(10), BookingStatus.Pending);
        _api.Bookings = [request, Booking("Confirmed event", Hall, ClubTime.Today.AddDays(91).AddHours(10))];

        IRenderedComponent<FacilityBookings> cut = _context.Render<FacilityBookings>();

        cut.Find(".pending-bookings").TextContent.Should().Contain("Summer camp").And.NotContain("Confirmed event");
        Button(cut.Find(".pending-bookings"), "Approve").Click();

        _api.Puts.Should().Equal($"/bookings/{request.Id}/approve");
    }

    [Fact]
    public void RequestsCannotBeApprovedWithoutPermission()
    {
        _api.Permissions = ["bookings:read"];
        _api.Bookings = [Booking("Summer camp", Hall, ClubTime.Today.AddDays(90), BookingStatus.Pending)];

        IRenderedComponent<FacilityBookings> cut = _context.Render<FacilityBookings>();

        cut.Find(".pending-bookings").TextContent.Should().Contain("Summer camp").And.NotContain("Approve");
        cut.FindAll(".facility-week__add").Should().BeEmpty();
    }

    [Fact]
    public void FailedLoadIsNotShownAsFree()
    {
        _api.FailBookings = true;

        IRenderedComponent<FacilityBookings> cut = _context.Render<FacilityBookings>();

        cut.FindAll(".facility-week").Should().BeEmpty();
        cut.Markup.Should().Contain("Bookings unavailable").And.Contain("Pending requests could not be loaded");
    }

    [Fact]
    public void FailedPermissionCheckOffersARetryInsteadOfRefusing()
    {
        _api.FailPermissions = true;
        IRenderedComponent<FacilityBookings> cut = _context.Render<FacilityBookings>();

        cut.Markup.Should().Contain("Something went wrong").And.NotContain("Access unavailable");

        _api.FailPermissions = false;
        Button(cut.Find(".page-container"), "Try again").Click();

        cut.WaitForAssertion(() => cut.FindAll(".facility-week").Should().ContainSingle());
    }

    [Fact]
    public void MonthNamesTheFacilityAndMarksPrivateAndPendingBookings()
    {
        _api.Bookings = [Booking("Birthday", Hall, ClubTime.Today.AddHours(20), BookingStatus.Pending) with { IsPublic = false }];
        IRenderedComponent<FacilityBookings> cut = _context.Render<FacilityBookings>();

        Button(cut.Find(".booking-views"), "Month").Click();

        cut.Find(".calendar-grid .booking-block").TextContent.Should()
            .Contain("Hall").And.Contain("Private").And.Contain("Pending").And.NotContain("Birthday");
    }

    [Fact]
    public void BookingFormAsksForAnEndDateOnlyWhenItDiffers()
    {
        IRenderedComponent<MudDialogProvider> dialogs = _context.Render<MudDialogProvider>();
        IRenderedComponent<FacilityBookings> cut = _context.Render<FacilityBookings>();
        cut.FindAll(".facility-week__add")[0].Click();

        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Ends on a different day").And.NotContain("End Date"));
        dialogs.FindAll("input[type=checkbox]")[0].Change(true);

        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("End Date"));
    }

    [Fact]
    public void NewFacilityStartsWithAColourThatIsNotInUse()
    {
        _api.Permissions = ["bookings:read", "bookings:facilities:create"];
        IRenderedComponent<MudDialogProvider> dialogs = _context.Render<MudDialogProvider>();
        IRenderedComponent<FacilityBookings> cut = _context.Render<FacilityBookings>();
        Button(cut.Find(".page-container"), "Add Facility").Click();

        dialogs.FindAll("input")[0].Change("Gym");
        dialogs.Find("textarea").Change("Weights room");
        Button(dialogs.Find(".mud-dialog"), "Add Facility").Click();

        // The Hall already has the first suggested colour, so the second one is offered.
        cut.WaitForAssertion(() => _api.PostedFacility.Should().Contain("Gym").And.ContainEquivalentOf("\"#C62828\""));
    }

    [Theory]
    [InlineData(19, true)]
    [InlineData(20, false)]
    public void AvailabilityWarnsOnlyWhenTimesOverlap(int startHour, bool isClash)
    {
        // Bingo runs 18:00 to 20:00, so a booking from 20:00 is fine.
        DateTime day = new(2027, 7, 6, 0, 0, 0, DateTimeKind.Unspecified);
        _api.Bookings = [Booking("Bingo", Hall, day.AddHours(18), hours: 2)];

        IRenderedComponent<BookingAvailability> cut = RenderAvailability(day.AddHours(startHour));

        cut.Markup.Should().Contain(isClash ? "Hall is already booked" : "Hall is free at this time");
        cut.Markup.Should().Contain("18:00–20:00: Bingo");
    }

    [Fact]
    public void AvailabilityIgnoresTheBookingBeingEdited()
    {
        DateTime start = new(2027, 7, 6, 18, 0, 0, DateTimeKind.Unspecified);
        BookingItemResponse booking = Booking("Bingo", Hall, start);
        _api.Bookings = [booking];

        RenderAvailability(start, booking.Id).Markup.Should().Contain("Hall is free").And.NotContain("Bingo");
    }

    [Fact]
    public void RepeatsKeepTheirClubTimeAcrossAClockChange()
    {
        // Irish clocks go forward on 28 March 2027.
        DateTime start = new(2027, 3, 23, 19, 0, 0, DateTimeKind.Unspecified);

        IReadOnlyList<BookingSlot> slots = BookingSchedule.GetSlots(start, start.AddHours(1), [DayOfWeek.Tuesday], start.Date.AddDays(7));

        slots.Select(slot => slot.StartsAtUtc.Hour).Should().Equal(19, 18);
    }

    [Fact]
    public void IncompleteOrImpossibleTimesGiveNoSlots()
    {
        DateTime skippedHour = new(2027, 3, 28, 1, 30, 0, DateTimeKind.Unspecified);

        BookingSchedule.GetSlots(null, skippedHour).Should().BeEmpty();
        BookingSchedule.GetSlots(skippedHour, skippedHour).Should().BeEmpty();
        BookingSchedule.GetSlots(skippedHour, skippedHour.AddHours(2)).Should().BeEmpty();

        // The API refuses a whole series when one of its dates can't exist.
        DateTime weekBefore = skippedHour.AddDays(-7);
        BookingSchedule.GetSlots(weekBefore, weekBefore.AddHours(2), [DayOfWeek.Sunday], weekBefore.Date.AddDays(14)).Should().BeEmpty();
    }

    [Fact]
    public void AvailabilityLoadsAgainWhenTimesAreClearedWhileLoading()
    {
        DateTime start = new(2027, 7, 6, 18, 0, 0, DateTimeKind.Unspecified);
        IReadOnlyList<BookingSlot> slots = BookingSchedule.GetSlots(start, start.AddHours(1));
        var pending = new TaskCompletionSource();
        _api.BeforeBookings = pending.Task;
        IRenderedComponent<BookingAvailability> cut = RenderAvailability(start);
        cut.Markup.Should().Contain("Checking availability");

        cut.Render(parameters => parameters.Add(component => component.Slots, []));
        pending.SetResult();
        _api.BeforeBookings = Task.CompletedTask;
        cut.Render(parameters => parameters.Add(component => component.Slots, slots));

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Hall is free"));
    }

    public async ValueTask DisposeAsync()
    {
        await _context.DisposeAsync();
        _client.Dispose();
        _api.Dispose();
    }

    private IRenderedComponent<BookingAvailability> RenderAvailability(DateTime start, Guid? excludeBookingId = null) =>
        _context.Render<BookingAvailability>(parameters => parameters
            .Add(component => component.FacilityId, Hall)
            .Add(component => component.FacilityName, "Hall")
            .Add(component => component.ExcludeBookingId, excludeBookingId)
            .Add(component => component.Slots, BookingSchedule.GetSlots(start, start.AddHours(1))));

    private static AngleSharp.Dom.IElement Button(AngleSharp.Dom.IElement parent, string text) =>
        parent.QuerySelectorAll("button").Single(button => button.TextContent.Trim() == text);

    private static BookingItemResponse Booking(
        string title, Guid facilityId, DateTime start, BookingStatus status = BookingStatus.Confirmed, int hours = 1) => new()
        {
            Id = Guid.NewGuid(),
            FacilityId = facilityId,
            Title = title,
            BookerName = "Pat",
            ContactName = "Pat",
            StartsAtUtc = ClubTime.ToUtc(start),
            EndsAtUtc = ClubTime.ToUtc(start.AddHours(hours)),
            IsPublic = true,
            Status = status
        };

    private sealed class FakeApi : HttpMessageHandler
    {
        public string[] Permissions { get; set; } = ["bookings:read", "bookings:create", "bookings:approve"];

        public IReadOnlyList<BookingItemResponse> Bookings { get; set; } = [];

        public Task BeforeBookings { get; set; } = Task.CompletedTask;

        public bool FailBookings { get; set; }

        public bool FailPermissions { get; set; }

        public List<string> Puts { get; } = [];

        public string? PostedFacility { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Put)
            {
                Puts.Add(path);
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            if (request.Method == HttpMethod.Post)
            {
                PostedFacility = await request.Content!.ReadAsStringAsync(cancellationToken);
                return Json(Guid.NewGuid());
            }

            if (path == "/bookings")
            {
                await BeforeBookings;
            }

            return path switch
            {
                "/bookings" when FailBookings => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
                "/bookings" => Json(GetBookings(request.RequestUri)),
                "/bookings/facilities" => Json(new[]
                {
                    new FacilityBookingResponse { Id = Hall, Name = "Hall", Description = "Hall", Color = "#00897B" },
                    new FacilityBookingResponse { Id = TopField, Name = "Top Field", Description = "Pitch", Color = "#006633" }
                }),
                "/users/permissions" when FailPermissions => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
                "/users/permissions" => Json(new { permissions = Permissions }),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            };
        }

        private IEnumerable<BookingItemResponse> GetBookings(Uri uri)
        {
            System.Collections.Specialized.NameValueCollection query = HttpUtility.ParseQueryString(uri.Query);
            DateTime from = DateTimeOffset.Parse(query["fromUtc"]!, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime;
            DateTime to = DateTimeOffset.Parse(query["toUtc"]!, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime;
            return Bookings.Where(booking => booking.StartsAtUtc < to && booking.EndsAtUtc > from);
        }

        private static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(body, JsonSerializerOptions.Web), Encoding.UTF8, "application/json")
        };
    }
}
