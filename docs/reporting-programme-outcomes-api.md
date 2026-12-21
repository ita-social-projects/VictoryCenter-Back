# Reporting Programme Outcomes API (#5280)

Issue #5280 (RB-13.1) stores the programme outcome metrics for the redesigned Reports
page infographic and exposes them through the existing report endpoints. Administrators
enter every value; the server stores and returns each one as entered and calculates
nothing. The analysis behind this design is in
[reporting-infographic-redesign.md](reporting-infographic-redesign.md).

## Storage

- Participants count: the existing `ChangedLivesBlock.ChangedLivesCount`. Unlike the other
  metrics it is required, so it is never `null`: startup seeding sets it to 205, the old
  changed lives value, until an administrator replaces it.
- Every other metric: the singleton `ReportProgramOutcomes` (one row, `Id = 1`, enforced by
  a check constraint). Every column is nullable: `null` means "not entered" and is never
  confused with 0. Decimals are stored as `decimal(5,1)`.
- The metrics go live on save, like the media settings. Saving them does not mark the
  financial report as having unpublished changes and does not touch the home page metrics.

## Admin API: `GET` and `PUT /api/Report/report`

Authentication, authorisation and the content lock are unchanged. Both endpoints add a
`programOutcomes` object next to the existing blocks:

```json
{
  "collectedFundsBlock": { "title": "...", "titleEn": "...", "imageId": 1 },
  "changedLivesBlock": { "title": "...", "titleEn": "...", "changedLives": 120, "imageId": 2 },
  "programOutcomes": {
    "eventsConductedCount": 34,
    "avgDistressBefore": 6.8,
    "avgDistressAfter": 4.1,
    "distressChangePercent": -39.7,
    "npsPromotersPercent": 70.0,
    "npsPassivesPercent": 20.0,
    "npsDetractorsPercent": 10.0,
    "npsScore": 60.0
  }
}
```

The example shows the `PUT` body; `GET` returns the blocks with `image` objects instead of
`imageId`.

- `GET` always returns `programOutcomes`. Before the first save, every field is `null`.
- In `PUT`, `programOutcomes` is optional. If it is omitted or `null`, the stored metrics
  are left unchanged, so clients that do not know about it keep working. If it is sent,
  every field is saved as sent: a `null` field clears that value.
- The blocks and the metrics are saved in one transaction.

## Validation

Each rule applies only to a value that is not `null`. A failure returns 400 with the
usual validation errors, and nothing is saved.

| Field | Allowed values |
|---|---|
| `eventsConductedCount` | Integer, 0 or more |
| `avgDistressBefore`, `avgDistressAfter` | 0 to 10 (SUDS 0-10 scale) |
| `distressChangePercent` | -100 to 999.9; negative, zero and positive values are valid |
| `npsPromotersPercent`, `npsPassivesPercent`, `npsDetractorsPercent` | 0 to 100 |
| `npsScore` | -100 to 100 |
| All decimal fields | At most one digit after the decimal point |
| `changedLivesBlock.title`, `titleEn` | 10 to 50 characters (was 10 to 20) |

The server does not check that the NPS percentages add up to 100 or that the score
matches them, and it does not compare the distress change with the before and after
values.

## Public API: `GET /api/ReportFundsExpenditures?languageId=`

The response gains an `outcomes` object. All existing fields are unchanged, and the
participants count stays in `mediaSettings.changedLives.value`.

```json
"outcomes": {
  "eventsConducted": 34,
  "distress": { "before": 6.8, "after": 4.1, "changePercent": -39.7, "scaleMin": 0, "scaleMax": 10 },
  "nps": { "promotersPercent": 70.0, "passivesPercent": 20.0, "detractorsPercent": 10.0, "score": 60.0 }
}
```

- `outcomes`, `distress` and `nps` are always present. A value that has not been entered
  is `null`; use that to hide the block or show a placeholder.
- `scaleMin` and `scaleMax` are always set, so the frontend does not need to hard-code the
  SUDS scale.
- `outcomes` is returned whether or not a financial report has been published.
- The new fields are numbers and need no translation; `languageId` still applies to the
  existing texts.
- Deploy the backend first: the change is additive, and the current frontend ignores the
  new fields.
