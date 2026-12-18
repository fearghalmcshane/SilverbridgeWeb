# Social module

## Purpose / bounded context

Lets the PRO (Communications Officer) describe something once and get a draft for Facebook, Instagram and WhatsApp, then edit, approve or reject each one. AI writes the drafts: Ollama locally, OpenAI in production. The API calls it directly.

**Nothing is published.** Approval is the last step: there is no publishing code, no Meta credential and no publishing workflow. An approved post is copied and posted by hand.

## Projects

`src/Backend/Modules/Social/`: Domain, Application, Infrastructure (composition root [`SocialModule.cs`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Infrastructure/SocialModule.cs)), Presentation, and an empty IntegrationEvents project. The module has no outbox or inbox yet because it neither publishes nor consumes events.

## Domain model

| Entity | Behaviour |
|---|---|
| [`SocialPostRequest`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Domain/Posts/SocialPostRequest.cs) | The brief, an optional photo with alt text, who asked, and `SourceType` / `SourceId` (always `Manual` for now). Instagram needs a photo, and a photo needs alt text. |
| [`SocialPost`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Domain/Posts/SocialPost.cs) | One per channel. `Version` goes up whenever the text changes. An approval records who, when and which version, and any change to the text removes it. |

Statuses: `Drafting` → `Drafted` or `DraftFailed`; `Drafted` → `Approved`; any → `Rejected`. Editing by hand works in every state, so the module is usable without AI.

## Endpoints

| Method | Route | Auth |
|---|---|---|
| GET | `social/requests` | `social:read` |
| GET | `social/requests/{id:guid}` | `social:read` |
| GET | `social/requests/{id:guid}/image` | `social:read` |
| POST | `social/requests` (multipart: `brief`, `channels`, `image`, `imageAltText`) | `social:write` |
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

Only the brief is sent to the AI. The photo, its alt text and the user's name are not.

## Prompts and layout (`Infrastructure/Drafting/`)

The code decides what kind of post a brief needs and gives the AI only that instruction, because small models miss exceptions buried in long rules. The style follows the club PRO's own Facebook posts: a proud, warm volunteer voice, a block layout for fixtures, events and results, few hashtags, and "Silverbridge Harps abú! 💙💛". All of it has unit tests.

[`DraftPrompt`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Infrastructure/Drafting/DraftPrompt.cs) holds the prompts and sorts each brief, in this order:

| Kind | Brief | Post |
|---|---|---|
| Sad news | mentions a death, funeral, condolences, RIP | A formal notice ("Silverbridge GFC: Name RIP"). Emoji and hashtags are removed in code. |
| Result | has a score such as 2-11 | `RESULT`, the competition, each team with its score, then the AI's short report. [`ResultPostLayout`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Infrastructure/Drafting/ResultPostLayout.cs) refuses teams or scores that aren't in the brief, or that come in a different order from the brief, so the attempt fails rather than post a wrong or swapped score. Cancellations are sorted out before results, and dates such as 2026-12-18 are not read as scores. |
| Called off | cancelled, postponed, called off | A few plain sentences. Emoji and hashtags are removed in code. |
| Upcoming | has a time | A match (two teams with "v") gets `FIXTURE`, then 🏆 competition, 🏐 teams, 📅 date, ⏱️ throw-in, 📍 venue (or Away / Home), 👤 referee, then the sign-off. An event gets its title in capitals, then 📅 🕒 📍 🎟️. [`UpcomingPostLayout`](../../src/Backend/Modules/Social/SilverbridgeWeb.Modules.Social.Infrastructure/Drafting/UpcomingPostLayout.cs) drops any line whose words are not in the brief. A number must also have the same neighbours as in the brief, so "12.30am" is not accepted from "12 October at 10.30am". |
| General | anything else | A few sentences for the channel. |

For results and upcoming posts the AI only picks out the facts, as JSON with a schema, and the code lays them out. Its own sentences (the report and the closing line) are not checked, so read them. Hashtags are added only on Instagram.

What worked when tuning a small model: tell it what to do, not what to avoid ("never mention X" makes X more likely), and don't name details it might add ("say when training is back on" made it invent a date). Fix in code what the model keeps getting wrong, as with emoji on bad news.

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

`Social:Drafting` in `modules.social.json`: `IntervalInSeconds`, `TimeoutInSeconds`, `MaxOutputTokens` (default 1000, which leaves reasoning models room to think) and `Temperature` (empty by default, because some newer OpenAI models refuse one).

From the AppHost, as environment variables: `ApiKey` and `Model`, plus `Endpoint` for anything but OpenAI. On Dokploy they come from the optional `ASPIRE_SOCIAL_AI_API_KEY` secret and `SOCIAL_AI_MODEL` variable (see [deployment](../deployment.md)). The Azure deploy passes none, so drafting is off there.

## Tests

- Unit: approval, versions and attempts, the prompts, the upcoming and result layouts and the AI client (with a fake `IChatClient`).
- Integration (Testcontainers): upload, drafting, approval and permissions, and an edit made while the AI is writing.
- Component: `SocialPostPagesTests` in the WebUI component tests.

## Gotchas

- Drafts from a small local model still need a careful read. In testing, scores were right, but a post sometimes left out a detail from the brief or used an odd emoji.
- `Approved` does not mean posted. Nothing records whether someone posted it by hand.
