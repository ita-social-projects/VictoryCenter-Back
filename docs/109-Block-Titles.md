# Block Titles

This document describes how admins change the titles of content blocks without a code change or a redeploy: what is stored, how the API works, where the default titles live, and how to add a new block.

## How it works

- Each block has a stable **key**. The supported keys are listed in `BlockTitleConstants.SupportedKeys`.
- The database stores **only titles that an admin has saved**. Nothing is seeded, so a block that was never edited has no row.
- **Default titles live in the frontend.** The client shows its own default when the API returns no title for a block.
- The first save creates the row, and later saves update it.
- Blocks cannot be created or deleted through the API.

| Key | Block on the Publications page |
|---|---|
| `publications-reviews` | Participant reviews |
| `publications-video-reviews` | Video reviews |

The Ukrainian title is stored in `BlockTitles`, and the other languages in `BlockTitleLocalizations`. Changes are recorded in the audit trail ([108-Audit-Trail.md](108-Audit-Trail.md)).

## API

| Endpoint | Access | Result |
|---|---|---|
| `GET /api/BlockTitles` | Admin | All saved titles |
| `PUT /api/BlockTitles/{key}` | Admin | Saves the title of one block |
| `GET /api/BlockTitles/public` | Public | All saved titles, without `id` |

Both `GET` endpoints return an empty list when nothing has been saved.

### Saving a title

The key is read only from the URL. The Ukrainian title and its translations are saved together:

```http
PUT /api/BlockTitles/publications-reviews
Content-Type: application/json

{
  "title": "Відгуки",
  "localizations": [{ "languageId": 2, "title": "Reviews" }]
}
```

Take `languageId` from `GET /api/LocalizationLanguage`, because it can differ between environments.

- Titles are plain text. HTML is not interpreted: `<b>Reviews</b>` is stored exactly as typed, so clients must render titles as text.
- Spaces at the start and end are removed.
- A new translation, or one whose text changed, is saved and becomes `Relevant`.
- A translation that is left out of the request, or sent with the same text, is kept. It becomes `Outdated` if the Ukrainian title changed; otherwise its status stays the same.
- Sending the same text again does not make an `Outdated` translation `Relevant`.

| Status | Reason |
|---|---|
| `400` | A title is empty, longer than 100 characters, or contains line breaks or control characters. Also returned when `localizations` repeats a language or contains the primary language (Ukrainian). |
| `401` | No valid admin token |
| `404` | The key is not supported, or the language does not exist |
| `409` | Another request saved the same title or its translations while this one was being processed. Nothing from this request is saved. |
| `423` | Content lock enforcement is enabled and the request has no valid lock |

Each save changes `BlockTitles.Version`, a concurrency token that covers the title and all its translations. If two requests overlap, the first save wins and the other returns `409`.

The version is not part of the API, so `409` does not detect an outdated form: if another admin saved after the form was opened, saving it still replaces their title. Use the content lock to prevent this, and reload the titles after acquiring the lock.

The lock resource is `BlockTitle` with id `1`, shared by all blocks. See [admin-content-locking.md](admin-content-locking.md).

### Reading titles

`GET /api/BlockTitles/public` returns:

```json
[
  {
    "key": "publications-reviews",
    "title": "Відгуки",
    "localizations": [
      {
        "language": { "id": 2, "code": "en" },
        "title": "Reviews",
        "translationStatus": 1
      }
    ]
  }
]
```

`translationStatus` is `0` for `Outdated` and `1` for `Relevant`.

## Choosing the title on the client

| Situation | Title to show |
|---|---|
| A title is saved for the current language | The saved title |
| The block is missing from the response | The default for the current language |
| The block is saved, but has no English translation | On the English page, the **English default**, not the saved Ukrainian title |
| The request failed | The default for the current language |

## Adding a block

1. Add the key to `BlockTitleConstants` and to `SupportedKeys`. Use the `page-block` format, for example `publications-media-coverage`.
2. Add the same key and the default titles for every language to the client.
3. Add the block to the table in [How it works](#how-it-works).

No migration or new endpoint is needed. Do not rename a key that is already in use: the saved title would no longer match its block.
