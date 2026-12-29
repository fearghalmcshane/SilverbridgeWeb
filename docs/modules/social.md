# Social module

## Purpose / bounded context

Lets the PRO (Communications Officer) describe something once and get a draft for Facebook, Instagram and WhatsApp, then edit, approve or reject each one. AI writes the drafts: Ollama locally, OpenAI in production. The API calls it directly.

**Nothing is published.** Approval is the last step: there is no publishing code, no Meta credential and no publishing workflow. An approved post is copied and posted by hand.

## Projects

`src/Backend/Modules/Social/`: Domain, Application, Infrastructure (composition root [`SocialModule.cs`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Infrastructure/SocialModule.cs)), Presentation, and an empty IntegrationEvents project. The module has no outbox or inbox yet because it neither publishes nor consumes events.

## Domain model

| Entity | Behaviour |
|---|---|
| [`SocialPostRequest`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Domain/Posts/SocialPostRequest.cs) | The type of post, the points to get across (`Brief`), an optional tone and link to share, an optional photo with alt text, who asked, and `SourceType` / `SourceId` (always `Manual` for now). Instagram needs a photo, and a photo needs alt text. |
| [`SocialPost`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Domain/Posts/SocialPost.cs) | One per channel. `Version` goes up whenever the text changes. An approval records who, when and which version, and any change to the text removes it. |

Statuses: `Drafting` → `Drafted` or `DraftFailed`; `Drafted` → `Approved`; any → `Rejected`. Editing by hand works in every state, so the module is usable without AI.

## Endpoints

| Method | Route | Auth |
|---|---|---|
| GET | `social/requests` | `social:read` |
| GET | `social/requests/{id:guid}` | `social:read` |
| GET | `social/requests/{id:guid}/image` | `social:read` |
| POST | `social/requests` (multipart: `type`, `brief`, `channels`, `tone`, `link`, `includeIrish`, `image`, `imageAltText`) | `social:write` |
| PUT | `social/posts/{id:guid}` (`content`, `version`) | `social:write` |
| PUT | `social/posts/{id:guid}/regenerate` (`version`) | `social:write` |
| PUT | `social/posts/{id:guid}/approve` (`version`) | `social:approve` |
| PUT | `social/posts/{id:guid}/reject` | `social:approve` |

Communications Officer and Administrator have all three permissions. The pages are `/admin/social`, `/admin/social/new` and `/admin/social/{id}`.

## Drafting

`GenerateDraftsJob` (Quartz) takes one due post at a time:

1. It saves a new attempt, with a time after which the attempt is presumed lost.
2. [`AiSocialDraftGenerator`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Infrastructure/Drafting/AiSocialDraftGenerator.cs) asks the AI through `IChatClient` (Microsoft.Extensions.AI) and OpenAI's client. No transaction is open during the call.
3. It saves the draft, or the error. There are 3 attempts, 30 and 60 seconds apart; the OpenAI client's own retries are off. Without a key and a model it fails at once with a message to write the post by hand.

A person always wins: if someone edits or rejects the post during the call, the row version (`xmin`) has changed and the AI's reply is dropped.

Only the points, type and tone are sent to the AI. The photo, its alt text, the link and the user's name are not. The code adds the link under Facebook and WhatsApp drafts (links don't work in Instagram captions).

## Prompts and layout (`Infrastructure/Drafting/`)

The person picks the type of post, and the AI gets only that type's instruction, because models miss exceptions buried in long rules. The style follows the club PRO's own Facebook posts: a proud, warm volunteer voice, a block layout for fixtures, events and results, few hashtags, and "Silverbridge Harps abú! 💙💛". [`DraftPrompt`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Infrastructure/Drafting/DraftPrompt.cs) holds the prompts.

| Type | How the draft is made |
|---|---|
| Greeting, Congratulations, News | Written fresh from the points, with example notes and posts to set the voice. The examples are about other things, so their facts are easy to spot if they leak. |
| Fixture, Event | The AI picks out the facts and [`UpcomingPostLayout`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Infrastructure/Drafting/UpcomingPostLayout.cs) lays them out. A fixture gets `FIXTURE`, 🏆 competition, 🏐 teams, 📅 date, ⏱️ throw-in, 📍 venue (or Away / Home), 👤 referee, then the sign-off. An event gets its title in capitals, then 📅 🕒 📍 🎟️. Any line whose words are not in the points is dropped, and a number needs the same neighbours, so "12.30am" is not accepted from "12 October at 10.30am". |
| TeamLineout | `TEAM NEWS`, the match details, the players, the subs. [`TeamLineoutLayout`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Infrastructure/Drafting/TeamLineoutLayout.cs) refuses a full name that isn't in the points or comes twice, a numbered player left out, and starters mixed up with those under a "Subs:" heading. Players keep the numbers the points give them, if any. |
| Result | `RESULT`, the competition, each team with its score, then a short report. [`ResultPostLayout`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Infrastructure/Drafting/ResultPostLayout.cs) refuses teams or scores that aren't in the points or are in a different order, so a wrong or swapped score fails the attempt. Without two scores it is written as news. |
| Cancellation, Bereavement | Plain or formal notices. Emoji and hashtags are removed in code and the tone is ignored. |

With `IncludeIrish`, a second AI call translates the finished English draft, and the Irish goes above it with "—" between them. The sign-off and hashtags are not repeated. A translation is refused, and the attempt fails, unless it has the same numbers, each as often as the English, turns no score around, and leaves numbered players' lines unchanged. The wording is not checked, so an Irish speaker should read it. The small local model's Irish is not usable: test this with OpenAI.

The tone (happy, excited, neutral, sombre) changes only the wording, and a sombre post has its emoji removed. A freely written post is refused, and tried again, if it has a number that isn't in the points, such as a made-up year. Its other wording, reports and closing lines are not checked, so read them. Hashtags are added only on Instagram.

What worked when tuning a small model: tell it what to do, not what to avoid ("never mention X" makes X more likely), and don't name details it might add ("say when training is back on" made it invent a date). Fix in code what the model keeps getting wrong, as with emoji on bad news. A prompt that is all about sticking to the facts makes it hand the notes back, so types that are mostly wording ask for fresh sentences and show examples.

## Running the AI locally

Off by default. With Ollama, the first start downloads about 3 GB (the image and the `gemma3:4b` model):

```bash
dotnet user-secrets set SocialDrafts ollama --project src/Aspire/SilverbridgeWeb.AppHost
```

The AppHost then starts `ollama` and points the API at its `/v1` address. It is never deployed.

To try OpenAI locally instead, set `SocialDrafts` to `openai` and store the key and model as user secrets `Parameters:social-ai-api-key` and `Parameters:social-ai-model`. Briefs are then sent to OpenAI.

If Ollama is limited to fewer CPUs than its host has, set `num_thread` on the model. It otherwise starts a thread per host core and slows to about one token a second.

## Persistence

Schema `social`: `social_post_requests`, `social_posts`, `social_post_images`. Photos are JPEG, at most 5 MB, and kept in PostgreSQL rather than Blob storage, so unpublished photos are never at a public URL. The browser converts photos before uploading, which also removes location data. Publishing to Instagram would need a public URL.

## Configuration

`Social:Drafting` in `modules.social.json`: `IntervalInSeconds`, `TimeoutInSeconds`, `MaxOutputTokens` (default 4000, which leaves reasoning models room to think) and `Temperature` (empty by default, because some newer OpenAI models refuse one).

From the AppHost, as environment variables: `ApiKey` and `Model`, plus `Endpoint` for anything but OpenAI. On Dokploy they come from the optional `ASPIRE_SOCIAL_AI_API_KEY` secret and `SOCIAL_AI_MODEL` variable (see [deployment](../deployment.md)).

## Tests

- Unit: approval, versions and attempts, the prompts, the upcoming, lineout and result layouts and the AI client (with a fake `IChatClient`).
- Integration (Testcontainers): upload, drafting, approval and permissions, and an edit made while the AI is writing.
- Component: `SocialPostPagesTests` in the WebUI component tests.

## Gotchas

- Drafts from a small local model still need a careful read. In testing, scores were right, but a post sometimes left out a detail from the brief or used an odd emoji.
- `Approved` does not mean posted. Nothing records whether someone posted it by hand.
