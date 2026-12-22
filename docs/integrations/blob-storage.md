# Blob storage (news media)

News article images and videos are stored in Azure Blob Storage and served to browsers directly by URL.

## Resources

Defined in [AppHost Program.cs](../../src/Aspire/SilverbridgeWeb.AppHost/Program.cs):

- `storage`: local only, the **Azurite** emulator with a data volume and a fixed blob port **10000**.
- `newsMedia`: the **`news-media`** blob container, referenced by the API only. Locally it is `storage.AddBlobContainer("newsMedia", "news-media")`. When deployed it is a connection string to an Azure Storage account, with the account key (see [deployment](../deployment.md#azure-blob-storage-for-news-media)).
- Access is **blob-level** anonymous read: individual blobs are readable by URL, but the container cannot be listed. The storage account must allow anonymous access.

## API wiring

[API Program.cs](../../src/Backend/API/SilverbridgeWeb.Api/Program.cs) calls `builder.AddAzureBlobContainerClient("newsMedia")`, which registers a `BlobContainerClient` for the container. This happens in the API rather than in `AddNewsModule` because the Aspire client integration extends `IHostApplicationBuilder`. It resolves the container-scoped connection string for both Azurite and Azure Storage.

News infrastructure ([FileStorage/](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure/FileStorage)):

- `AzureBlobFileStorageService` implements `IFileStorageService` (Application abstraction). `UploadAsync` stores the blob as `<lower-case ULID><original extension>` with the request's content type and returns the blob's absolute URI. `DeleteAsync` deletes by URL if the blob exists.
- `NewsMediaContainerInitializer` is a hosted service. It creates the container with `PublicAccessType.Blob` and sets the access policy if needed. It matters most for **Azurite**, which creates containers private. A failure is logged as a warning and does not stop the API.

## Upload endpoint

`POST news/articles/{id}/media` ([UploadArticleMedia.cs](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation/Articles/UploadArticleMedia.cs)), multipart form with `file`, `altText` and `displayOrder`, requires the News upload permission:

- max **25 MB**
- allowed extension/content-type pairs: `.jpg`/`.jpeg` `image/jpeg`, `.png` `image/png`, `.gif` `image/gif`, `.webp` `image/webp`, `.mp4` `video/mp4`, `.webm` `video/webm`, `.mov` `video/quicktime`
- the file signature (magic bytes) must match the extension
- if `AddArticleMediaCommand` fails after upload, the blob is deleted

The WebUI's `NewsApiClient` has a 5-minute timeout and opts out of the standard resilience handler, because a streamed upload can't be retried safely.

## Local development

Media URLs point at the local Azurite blob endpoint on port 10000. Because the port is fixed, run only one AppHost per machine at a time.
