# Blob storage (news media and coaching files)

News article images and videos are stored in Azure Blob Storage and served to browsers directly by URL. Coaches' files are in a separate, private container: see [Coaching files](#coaching-files). The rest of this page is about news media.

## Resources

Defined in [AppHost Program.cs](../../src/Aspire/SilverbridgeWeb.AppHost/Program.cs):

- `storage`: local only, the **Azurite** emulator with a data volume and a fixed blob port **10000**.
- `newsMedia`: the **`news-media`** blob container, referenced by the API only. Locally it is `storage.AddBlobContainer("newsMedia", "news-media")`. When deployed it is a connection string to an Azure Storage account, with the account key (see [deployment](../deployment.md#azure-blob-storage-for-news-media)).
- Access is **blob-level** anonymous read: individual blobs are readable by URL, but the container cannot be listed. The storage account must allow anonymous access.

## API wiring

[API Program.cs](../../src/Backend/API/SilverbridgeWeb.Api/Program.cs) calls `builder.AddKeyedAzureBlobContainerClient("newsMedia")`, then registers that client again without a key, which is the one News uses. The order matters: Aspire's keyed registration also adds a null client without a key, so a new container must be added above that line. This happens in the API rather than in `AddNewsModule` because the Aspire client integration extends `IHostApplicationBuilder`. It resolves the container-scoped connection string for both Azurite and Azure Storage.

News infrastructure ([FileStorage/](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure/FileStorage)):

- `AzureBlobFileStorageService` implements `IFileStorageService` (Application abstraction). `UploadAsync` stores the blob as `<lower-case ULID><original extension>` with the request's content type and returns the blob's absolute URI. `DeleteAsync` deletes by URL if the blob exists.
- `NewsMediaContainerInitializer` is a hosted service. It creates the container with `PublicAccessType.Blob` and sets the access policy if needed. It matters most for **Azurite**, which creates containers private. It runs in the background, and a failure is logged as a warning, so a storage problem neither stops nor delays the API.

## Upload endpoint

`POST news/articles/{id}/media` ([UploadArticleMedia.cs](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation/Articles/UploadArticleMedia.cs)), multipart form with `file`, `altText` and `displayOrder`, requires the News upload permission:

- max **25 MB**
- allowed extension/content-type pairs: `.jpg`/`.jpeg` `image/jpeg`, `.png` `image/png`, `.gif` `image/gif`, `.webp` `image/webp`, `.mp4` `video/mp4`, `.webm` `video/webm`, `.mov` `video/quicktime`
- the file signature (magic bytes) must match the extension
- if `AddArticleMediaCommand` fails after upload, the blob is deleted

The WebUI's `NewsApiClient` has a 5-minute timeout and opts out of the standard resilience handler, because a streamed upload can't be retried safely.

## Coaching files

The [Coaching module](../modules/coaching.md) keeps its files in the **private** container `coaching-files` (connection name `coachingFiles`), which can be in the same storage account.

- [API Program.cs](../../src/Backend/API/SilverbridgeWeb.Api/Program.cs) registers it as a **keyed** `BlobContainerClient`, so it can't be confused with the news container, and only when the connection string has a value.
- At startup the API creates the container if it is missing, and removes public access if someone has turned it on. **Coaching files stay off until that has worked** (`AzureBlobCoachingFileStorage.IsAvailableAsync`). A failed check is logged as an error and tried again the next time a file is used.
- The API streams a file after checking that the person may see it, and the WebUI passes it on at `/coaching/files/{id}`. The blob name and URL never leave the API.

## Local development

Media URLs point at the local Azurite blob endpoint on port 10000. Because the port is fixed, run only one AppHost per machine at a time.
