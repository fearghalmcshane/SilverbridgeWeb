# Coaching module

## Purpose / bounded context

A library for the club's coaches: drills they can draw and play back, and resources (guides, links and files) on coaching, nutrition, player development and so on. The Coaching Officer decides what every coach sees.

It holds nothing about players. Squads, players and their profiles belong in a separate module, so that this one never holds children's details. The forms remind coaches to leave out names and anything personal.

## Projects

`src/Backend/Modules/Coaching/`: Domain, Application, Infrastructure (composition root [`CoachingModule.cs`](../../src/Backend/Modules/Coaching/SilverbridgeWeb.Modules.Coaching.Infrastructure/CoachingModule.cs)), Presentation, and an empty IntegrationEvents project. The module has no outbox or inbox because it neither publishes nor consumes events.

## Domain model

| Type | Behaviour |
|---|---|
| [`Drill`](../../src/Backend/Modules/Coaching/SilverbridgeWeb.Modules.Coaching.Domain/Drills/Drill.cs) | Part of session, setting, focus (flags, at least one), time, numbers, equipment, instructions, and an optional drawing. A copy is a new draft that belongs to whoever made it. |
| [`DrillDiagram`](../../src/Backend/Modules/Coaching/SilverbridgeWeb.Modules.Coaching.Domain/Drills/DrillDiagram.cs) | A pitch and up to 12 steps, each with tokens (players, opponents, balls, cones…), lines (run, pass, solo, shot) and a note. Positions are percentages of the pitch. A token keeps its ID from step to step, which is how it is animated. Cones can have a colour. |
| [`Resource`](../../src/Backend/Modules/Coaching/SilverbridgeWeb.Modules.Coaching.Domain/Resources/Resource.cs) | A `Guide` (Markdown), a `Link` or a `File`, with a category. The kind and the file can't be changed later. |
| [`Publication`](../../src/Backend/Modules/Coaching/SilverbridgeWeb.Modules.Coaching.Domain/Library/Publication.cs) | Status, author and version of a drill or resource, and **every rule about who may see or do what**. |
| [`Audience`](../../src/Backend/Modules/Coaching/SilverbridgeWeb.Modules.Coaching.Domain/Library/Audience.cs) | Code, group and an age range. 21 stands for every adult team. |

| Status | Who sees it | What can happen |
|---|---|---|
| `Draft` | Its author | The author edits, deletes or submits it. A manager's own draft is published directly. |
| `Submitted` | Its author and managers | The author withdraws it. A manager edits it, publishes it, or returns it with a note. |
| `Published` | Every coach | A manager edits or archives it. |
| `Archived` | Its author and managers | A manager restores or deletes it. |

A manager is anyone with `coaching:manage`. `Version` goes up with every change, and a change made from an old version is refused.

## Endpoints

| Method | Route | Auth |
|---|---|---|
| GET | `coaching/drills`, `coaching/drills/{id:guid}` | `coaching:read` |
| POST | `coaching/drills`, `coaching/drills/{id:guid}/duplicate` | `coaching:write` |
| PUT | `coaching/drills/{id:guid}` | `coaching:write` |
| PUT | `coaching/drills/{id:guid}/status` (`action`, `note`, `version`) | `coaching:write` |
| DELETE | `coaching/drills/{id:guid}` | `coaching:write` |
| GET | `coaching/resources`, `coaching/resources/{id:guid}`, `coaching/resources/{id:guid}/file` | `coaching:read` |
| POST | `coaching/resources` (multipart, with an optional `file`) | `coaching:write` |
| PUT | `coaching/resources/{id:guid}` | `coaching:write` |
| PUT | `coaching/resources/{id:guid}/status` (`action`, `note`, `version`) | `coaching:write` |
| DELETE | `coaching/resources/{id:guid}` | `coaching:write` |

`coaching:write` only lets someone try: `Publication` then checks the author and `coaching:manage`. An item someone may not see is reported as not found.

## Roles

| Role | Permissions |
|---|---|
| Coach | `coaching:read`, `coaching:write` |
| Coaching Officer | The same, plus `coaching:manage` and `users:coaches:manage` |
| Administrator | All of them |

The Coaching Officer adds and removes coaches at `/coaching/coaches`. `users:coaches:manage` covers only the Coach role, so they can't give anyone, themselves included, any other role. An administrator makes someone Coaching Officer at `/admin/users`. The endpoints are in the [Users module](users.md).

## Events published and consumed

None.

## Persistence

Schema `coaching`: `drills` and `resources`. Drawings are JSON in the drill's row. Queries read with Dapper, and lists leave out the long texts.

## Files

Files go to a **private** Blob container, `coaching-files`. Nobody gets a storage URL: the browser asks the WebUI for `/coaching/files/{id}`, which passes the request to the API with the coach's own token. See [blob storage](../integrations/blob-storage.md#coaching-files).

- At most 20 MB: PDF, Word, Excel, PowerPoint, JPEG, PNG and WebP. The first bytes must match the extension. Videos are linked, not uploaded.
- Without the `coachingFiles` connection string, or while the container can't be confirmed as private, the site still runs. Guides, links and drills work, and uploading a file gives a message that storage isn't available.

## Configuration

The connection string `coachingFiles` (optional) is all there is, so the module has no `modules.coaching.json`. See [deployment](../deployment.md#private-storage-for-coaching-files).

## WebUI usage

Pages are in `Pages/Coaching/`: `/coaching/drills`, `/coaching/resources` (each with `/new`, `/{id}` and `/{id}/edit`) and `/coaching/coaches`. The Coaching menu shows only to people with the permissions.

- [`drillBoard.js`](../../src/Frontend/SilverbridgeWeb.WebUI/wwwroot/js/drillBoard.js) draws, edits and plays the drawings as SVG. Drawing happens in the browser, and .NET reads the drawing once, when the coach saves.
- [`GuideRenderer`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Coaching/GuideRenderer.cs) turns Markdown into HTML with raw HTML off and only safe links and images.
- [`CoachingFilters`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Coaching/CoachingFilters.cs) remembers the coach's team on their device.

## Tests

- Unit: publication rules, drawings, file types and handlers.
- Integration (Testcontainers): the endpoints with a fake file store, as coaches and as a manager.
- Component: `CoachingPagesTests`. Browser: `DrillBoardBrowserTests`, against `Harness/drill-board.html`.

## Gotchas

- The limits on a drawing, and the cone colours, are in both the Domain (`DrillDiagram`, `ConeColour`) and `drillBoard.js`. Change them together.
- Enums are stored as text, except `DrillFocus`, which is stored as a number because it is a set of flags. Don't renumber it.
