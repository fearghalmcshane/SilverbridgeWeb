# Glossary

Terms you'll meet in code, issues and UI copy. GAA and club terms come first, then domain terms per module, then technical terms that are easy to confuse.

## GAA and club terms

| Term | Meaning |
|---|---|
| **GAA** | Gaelic Athletic Association, the governing body for Gaelic football, hurling, camogie and handball in Ireland and abroad. |
| **GFC / GAC** | Gaelic Football Club / Gaelic Athletic Club. The club is "Silverbridge Harps GFC". Some page titles use "Silverbridge Harps GAC". Treat them as the same club. |
| **Silverbridge Harps** | The club: a GAA club in Silverbridge, County Armagh. Brand colours are blue `#263C9F` and yellow `#FCCF02`. |
| **County / Armagh** | GAA clubs belong to a county board. Silverbridge is in **Armagh**, which runs the club's county competitions. "Armagh" in fixtures or test data (e.g. "Armagh Harps") is usually another club or the county. |
| **Ulster / provincial** | Armagh belongs to the Ulster province of the GAA. |
| **Gaelic football, hurling, camogie, ladies' football** | GAA sports. Team Tally's `sport` field and Foireann's `activity` filter identify which one. |
| **Grade** | Age or ability level of a team or competition, for example Senior, Intermediate, Junior, Minor (under-18), or underage grades such as U14. Foireann filters by `grade`. |
| **Championship / League** | The two main competition types: knockout or group **championship** and the season-long **league**. |
| **Fixture** | A scheduled match. **Result**: a played fixture with a score (Foireann `isResult=true`). The site's `/fixtures` page shows both. |
| **Competition** | A named tournament (e.g. "Armagh Senior Football Championship") in Foireann. Fixtures belong to a competition. |
| **Goals and points** | GAA scoring: a **goal** (into the net) is worth 3 points, and a **point** (over the bar) is worth 1. A score is written `goals-points`, e.g. **2-10** = 2×3 + 10 = **16** total. Team Tally payloads carry `goals`, `points`, `total` and a display `score`. News match reports store goals and points per team. |
| **Scoreline** | The written result, e.g. "Silverbridge 2-10 Armagh Harps 1-12". |
| **Home / away / neutral venue** | Where the match is played. The Team Tally venue type (`VenueType` in the snapshot) decides which team is "home" in match reports (`away` → the opponent is home; `home`, neutral or missing → the club is home). |
| **H1 / H2** | First and second half. The ScoreConnect `period` field uses these. |
| **AGM** | Annual General Meeting of the club. The AGM booklet is a Markdown club document (`Content/Documents/agm-2026.md`) served by the WebUI, with a QR code page. |
| **Committee** | The club's elected officers (chairperson, secretary, treasurer, etc.). There is a `/committee` page. |
| **Treasurer** | Club officer responsible for money. Also an app role with payments permissions. |
| **Communications Officer** | Club officer for news and social media. Also an app role with news permissions. |
| **Club Keeley** | The club's monthly benefactor scheme (suggested £20/month). It has a `/clubkeeley` page. |
| **Foireann** | The GAA's national online platform for membership, registration and competitions. The site reads its open-data API. See [foireann.md](integrations/foireann.md). |
| **Team Tally** | Third-party match-scoring app. It sends `match.completed` webhooks. See [team-tally.md](integrations/team-tally.md). |
| **FSL ScoreConnect** | The internet-connected box on the club's pitchside scoreboard (by FSL), which publishes the live score. See [fsl-scoreconnect.md](integrations/fsl-scoreconnect.md). |
| **Match report** | A News article about a match. Draft reports are created automatically from Team Tally results. |

## Domain terms by module

| Module | Term | Meaning |
|---|---|---|
| Users | **User**, **Role**, **Permission** | A local copy of a Clerk user (`identity_id` = Clerk user id). Roles: `Administrator`, `Booking Administrator`, `Communications Officer`, `Treasurer`, `Member` (default for new users). Permissions are codes like `events:update` used as authorization policies. |
| Events | **Event** | A club event (social night, fundraiser, etc.), **not** a domain or integration event. Status: `Draft`, `Published`, `Completed`, `Canceled`. Events have a **Category** and **TicketTypes**. |
| Ticketing | **Customer**, **Order**, **OrderItem**, **Ticket**, **Payment** | Ticket sales. Customer is Ticketing's copy of a user. Order status: `Pending`, `Paid`, `Refunded`, `Canceled`. A ticket has a code `tc_<ULID>`. Ticketing's own `Payment` is separate from the Payments module. Its `IPaymentService` implementation (`Infrastructure/Payments/PaymentService`) is a stub that doesn't charge anyone. |
| Attendance | **Attendee**, **Ticket**, **check-in** | Admission at the door. Attendance keeps copies of users (attendees), events and issued tickets, and records check-ins, including duplicate or invalid attempts. |
| Bookings | **Facility**, **Booking** | Club facilities (seeded: Top Field, Big Field, Wee Field, Hall, Bowls Room, ...) and requests to book them. Booking status: `Pending`, `Confirmed`, `Cancelled`. Approval needs the `bookings:approve` permission. |
| News | **Article**, **ArticleMedia**, **Category** | Article status: `Draft`, `Published`, `Archived`. Type: `Standard` or `MatchReport` (with `MatchReportDetails`). Media are images or videos in Blob storage. **System author** "Team Tally" is used for generated reports. |
| Matches | **MatchCompletion**, **snapshot** | One stored Team Tally completion per provider match. The snapshot is the typed, queryable copy of the payload that is sent in `MatchCompletedIntegrationEvent`. |
| Payments | **PaymentRequest**, **Payer**, **Refund**, **Subscription**, **Source / SourceReference** | A requesting module's request for money (kind `OneOff` or `MonthlySubscription`, lines in GBP pence). Payer is Payments' copy of a user. `Source`/`SourceReference` identify which module and record asked, so outcome events can be routed. |
| Foireann | **Competition**, **Fixture** | Read-only data from Foireann (no local storage). |

## Technical terms that are easy to confuse

| Term | Meaning |
|---|---|
| **Domain event** | Raised inside a module's aggregate (`XDomainEvent`). Never leaves the module. |
| **Integration event** | Published to other modules (`XIntegrationEvent`) through `IEventBus` and the inbox. |
| **Outbox / inbox** | Per-module tables (`outbox_messages`, `inbox_messages`) that make event delivery reliable. See [messaging.md](architecture/messaging.md). |
| **Relay** | A WebUI class that forwards a public webhook to the private API. See [ADR 0007](decisions/0007-webui-relays-webhooks.md). |
| **Migrator** | The one-shot service that applies EF migrations before the API starts. See [persistence.md](architecture/persistence.md#the-migrator). |
| **ClubTime** | WebUI helper that converts between UTC and `Europe/Dublin` for display. |
| **MTP** | Microsoft Testing Platform, the `dotnet test` mode used here. See [testing.md](testing.md). |
