# Reporting Infographic Redesign: Technical Investigation

Issue #5193 (RB-13). Backend baseline: `release/1.0.0` at `971e5fd0`. Frontend baseline:
VictoryCenter-Client `release/1.0.0` at `bb4ac37bc`. This note records the analysis only;
it does not change the schema, the API or the UI.

The backend part was implemented in #5280 (RB-13.1), with one change from this analysis:
administrators enter every statistic, including the distress change and the NPS score and
percentages, and the server stores and returns them as entered without calculating anything.
The implemented contract is in
[reporting-programme-outcomes-api.md](reporting-programme-outcomes-api.md). Where the
sections below describe derived values or raw NPS counts, that document supersedes them.

## Context and Decision

The rebranding replaces the metrics on the public Reports page infographic while keeping
its composition. The customer mockup defines five cells:

- left top: a background image with the number of participants who completed programmes;
- left bottom: the number of events conducted within the programmes;
- centre top: average distress (SUDS) before and after participation, with the change in %;
- centre bottom: promoters, passives and detractors, with the Net Promoter Score;
- right: a background image with the total funds collected to support the programmes.

The redesign is feasible without a new library. The existing grid already has these five
areas, both image cards can be reused, and the two charts are small enough to build with the
same hand-written SVG and CSS as the current ones. The recommended approach is to reuse the
layout and cards, add two dedicated chart components, swap which existing media block feeds
which image card, and store the remaining new metrics in one new singleton entity exposed
through the existing report endpoints.

## Current Implementation

### Public infographic

The frontend entry point is
`src/pages/public/reports-page/components/summary-section/SummarySection.tsx`. It renders a
CSS grid with five areas:

| Area | Component | Technique | Data |
|---|---|---|---|
| `collected` | `StatCard` | Background image, number, caption | `funding.totalUah/Usd`, `mediaSettings.collectedFunds` |
| `expenses` | `ExpensesBreakdownChart` | SVG: four fixed concentric arcs filled with `pathLength` and `strokeDasharray`, labels placed by `useChartGeometry` | `expenses.items` |
| `income` | `FundingSourcesChart` | CSS horizontal bars | `funding.items` |
| `programs` | `ProgramsAllocationChart` | CSS flex treemap for 1 to 4 items | `programs.items` |
| `lives` | `StatCard` | Background image, number, caption | `mediaSettings.changedLives` |

The grid has one column below 768px, two columns up to 1439px, and `2.25fr 2fr 1fr` from
1440px, with `lives` spanning both rows on the right. The last layout matches the mockup.
Chart titles are static i18n keys in `locales/{uk,en}/reportsPage.json`; the two card
captions are edited in the admin panel.

### Admin panel

`src/pages/admin/reports` has two tabs. Media settings edits two blocks, each with a
Ukrainian and an English title and an image; the changed lives block also has an integer.
The collected funds amount is read-only and comes from the public endpoint. Saving publishes
immediately. The report and analytics tab manages income, expenses, programme expenses and
PDF files through a draft, publish and cancel workflow.

### Backend

| Concern | Location |
|---|---|
| Media blocks (singleton rows) | `VictoryCenter.DAL/Entities/CollectedFundsBlock.cs`, `ChangedLivesBlock.cs` |
| Admin API, with `[RequireContentLock]` | `VictoryCenter.WebAPI/Controllers/Admin/ReportController.cs`: `GET` and `PUT /api/Report/report` |
| Update logic | `VictoryCenter.BLL/Commands/Admin/ReportMediaSettings/UpdateReportMediaSettings` |
| Validation | `VictoryCenter.BLL/Validators/ReportMediaSettings/Commands/UpdateReportMediaSettingsCommandValidator.cs` |
| Public API | `GET /api/ReportFundsExpenditures?languageId=`, `GetPublishedReportFundsExpendituresHandler` |
| Publish workflow | `VictoryCenter.BLL/Commands/Admin/ReportFundsExpenditures/Publish` |
| Home page metric sync | `VictoryCenter.BLL/Notifications/ReportFunds/SyncRaisedFundsMetricHandler.cs` |

The public handler combines the published snapshot (funding, expenses, programmes, settings)
with the live media blocks. Saving media settings publishes
`ReportFundsChangedNotification`, which syncs the home page `MetricKind.RaisedFunds` metric
and marks the financial report as having unpublished changes.

No entity, field or endpoint stores programme participants, events conducted, distress
levels or NPS. `HippotherapyLandingPageParticipantsSection` is page text and `EventNews` is
news content; neither is a count.

## Mapping to the Mockup

| Mockup field | Area | Proposed component | Data |
|---|---|---|---|
| `obj.photo.1`, `obj.nbr.1` | `collected` | `StatCard`, reused | `ChangedLivesBlock`: title, image and count (the participants count) |
| `obj.nbr.2` | `income` | `StatCard` without image | New events count; caption fixed or localised |
| Distress chart, `obj.%.1` | `expenses` | New `DistressLevelChart` | New before and after averages; change is derived |
| NPS chart, `obj.%.2` | `programs` | New `NpsChart` | New promoter, passive and detractor values; score is derived |
| `obj.photo.2`, `obj.nbr.5` | `lives` | `StatCard`, reused | `CollectedFundsBlock`: title and image; value is the published `funding.totalUah/Usd` |

`ChartLegend` and the arc paths in `chart.config.ts` can be reused. `ChartGraphic` and
`useChartGeometry` are not a good fit: they are typed to expense items, always print a
percentage and a currency amount, and solve label collisions for up to four arcs. Two arcs
with fixed label positions are simpler. `FundingSourcesRow` provides the bar technique for
the NPS chart, but its 20px minimum width would show a bar for 0%.

## Distress Level Chart

Superseded in part by #5280: the change percentage is entered by an administrator, not
calculated.

The chart draws two concentric arcs, before (outer) and after (inner). Each arc is filled to
`value / scaleMax`, clamped to the range 0 to 1. The SUDS scale is either 0 to 10 or 0 to
100 and must be confirmed with the customer.

The change is `(after - before) / before * 100`. A reduction is negative, as the mockup
shows. Calculate it on the server and return `null` when `before` is 0. Show the sign
explicitly; a value of 0 is shown as `0%`. Hide the block, or show a placeholder, while the
averages are not entered.

## NPS Chart

Superseded in part by #5280: the three percentages and the score are entered by an
administrator. Raw counts are not stored, and nothing is calculated.

`NPS = promoters % - detractors %`, in the range -100 to +100. The score is not a
percentage: show `+60`, `0` or `-15`, not `60%` as the mockup label `obj.%.2` suggests.

Storing raw counts is preferred. The server then derives each percentage as
`count / total * 100` and the score from those, and the values cannot disagree. If the
customer wants percentages instead, validate that each is between 0 and 100 and that the
three add up to 100, allowing for rounding. In both cases the score is derived, never
entered.

## Data Model and API

Superseded in part by #5280: the entity stores percentages and an entered change instead
of NPS counts, and the public JSON has a different shape. See
[reporting-programme-outcomes-api.md](reporting-programme-outcomes-api.md).

Swap which existing media block feeds which image card:

- `CollectedFundsBlock` feeds the right card, the funds card. It keeps its title and image,
  and its value still comes from the published funding total.
- `ChangedLivesBlock` feeds the left card, the participants card. Its `ChangedLivesCount`
  becomes the participants count, so the value stays on the card's own block as it does
  today.

Both entity names keep matching what they show, and the schema needs no renames or dropped
columns for the two cards. The two cards have different image sizes (600×500 on the left,
280×890 on the right), so the frontend image limits swap with the blocks and administrators
re-upload both images. If the customer confirms that "participants who completed the
programmes" is a different number from "changed lives", rename `ChangedLivesCount` in the
same change.

Add one singleton entity for the remaining metrics, like the other singletons in the
reports module (`CollectedFundsBlock`, `ChangedLivesBlock`,
`ReportFundsExpendituresSettings`):

```csharp
[Auditable]
public class ReportProgramOutcomes : BaseEntity
{
    [Audited]
    public int? EventsConductedCount { get; set; }

    [Audited]
    public decimal? AvgDistressBefore { get; set; }

    [Audited]
    public decimal? AvgDistressAfter { get; set; }

    [Audited]
    public int? NpsPromotersCount { get; set; }

    [Audited]
    public int? NpsPassivesCount { get; set; }

    [Audited]
    public int? NpsDetractorsCount { get; set; }
}
```

Nullable values let the public page tell "not entered" from 0. The entity holds no text if
the events caption, chart titles and SUDS note are fixed texts: they then belong in the
frontend i18n files, like the current chart titles.

If the customer wants the events caption to be editable, store it the way the project
stores other translated content: the default-language text on the entity, and other
languages in a localisation table keyed by language. In the reports module,
`ReportFundsExpendituresSettings` already does this for `DisclaimerTitle`:

```csharp
[Auditable]
public class ReportProgramOutcomes : BaseEntity, ITranslatedEntity<ReportProgramOutcomesLocalization>
{
    // metric properties as above

    [Audited]
    public string EventsTitle { get; set; } = "";

    public ICollection<ReportProgramOutcomesLocalization> Localizations { get; set; } = [];
}

public class ReportProgramOutcomesLocalization : LocalizationBase<ReportProgramOutcomes>
{
    [Audited]
    public string EventsTitle { get; set; } = null!;
}
```

The localisation needs create and update commands, as in
`Commands/Admin/Localization/ReportFundsExpendituresSettings`, and a translation dialog in
the admin panel. Do not add inline `TitleEn` columns. Only `CollectedFundsBlock` and
`ChangedLivesBlock` use them, and they cannot support a third language. Moving those two
blocks to the localisation pattern is a separate cleanup.

Extend the admin `GET` and `PUT /api/Report/report` with a `programOutcomes` object, so the
form keeps one publish action and one content lock. Extend the public response additively:

```json
"outcomes": {
  "eventsConducted": 34,
  "distress": { "before": 6.8, "after": 4.1, "scaleMax": 10, "changePercent": -40 },
  "nps": { "promotersPercent": 70, "passivesPercent": 20, "detractorsPercent": 10, "score": 60 }
}
```

If the events caption is editable, add an `eventsTitle` field with the translation for the
requested `languageId`, falling back to the default-language text.

The participants count stays in `mediaSettings.changedLives.value`; the frontend shows it on
the left card instead of the right. Deploy the additive backend change first, then switch
the frontend.

Media settings go live on save, while funds data goes through the publish workflow with
snapshot and backup tables. Treat the new metrics like media settings unless the customer
needs them published together with the financial report; that would add published and
backup columns and changes to the publish and cancel handlers.

Save the new metrics through `UpdateReportMediaSettingsHandler`. This depends on #5212, which
stops that handler from publishing `ReportFundsChangedNotification`, so that saving the new
metrics does not mark the financial report as having unpublished changes.

## Validation

Superseded by the validation rules in
[reporting-programme-outcomes-api.md](reporting-programme-outcomes-api.md).

| Field | Rule |
|---|---|
| Participants, events and NPS counts | Integer, at least 0, at most 10 digits (`ValidationHelpers.HaveMaximumDigitsInt`) |
| NPS counts | Set all three or none; their total is greater than 0 |
| Distress averages | Decimal from 0 to the scale maximum, one decimal place, checked with FluentValidation `PrecisionScale` as in `BaseReportFundsExpendituresSettingsValidator`; set both or neither |
| Card titles and, if editable, the events caption | Required, with the same limits on the frontend and backend |

The change percentage, NPS percentages and NPS score are always calculated on the server.
The admin form may preview them with the same formulas.

## Alternatives

| Approach | Assessment |
|---|---|
| Adapt the existing chart components in place | Similar effort, but generalising `ChartGraphic` and `useChartGeometry` for scale values is awkward and leaves legacy branches in shared code |
| Reuse the layout and cards, add two chart components | Recommended. Small single-purpose components, no new dependency, low regression risk |
| Replace the section, possibly with a chart library | Most effort; adds a dependency of about 50 to 100 KB gzipped for two static charts with two or three values each |

## Estimate

Estimates are for the recommended approach, in developer hours. They are expert judgement
based on the code analysis above, checked against the git history of comparable work: the
current public report charts and the programme expenditures entity and API. The history
shows calendar time and commits, not hours, so it confirms the relative size of the tasks
rather than the exact numbers.

| Task | Hours |
|---|---|
| Frontend layout: rewire `SummarySection`, events card variant, public types and API client, uk and en i18n keys, remove the obsolete charts | 8-12 |
| `DistressLevelChart`: arcs, normalisation, labels, change percentage, legend, SUDS note, empty states | 12-20 |
| `NpsChart`: bars, signed score, zero and negative values, responsive layout | 10-14 |
| Backend data model: `ReportProgramOutcomes`, EF configuration, migration, constants | 6-10 |
| API: admin DTOs, mapping and handler, public `outcomes` object with derived values | 8-12 |
| Admin panel: swap the two card blocks and their image limits, events, distress and NPS blocks | 16-24 |
| Validation and calculation: FluentValidation and frontend rules, shared formulas | 8-12 |
| Automated tests: frontend Jest within the coverage thresholds, backend unit and integration tests | 16-24 |
| Manual testing: admin to public flow, uk and en, UAH and USD, empty states | 4-6 |
| Responsive and accessibility checks at 375px, 768px and 1440px | 6-8 |
| Fixes after merge: bugs found in testing and review of the merged feature | 8-16 |
| Total | 102-158 (about 13 to 20 days at 8 hours a day) |

The estimate assumes that administrators enter aggregated values, that one set of values is
shown without yearly history, that the events caption, chart titles and SUDS note are fixed
texts, that the current image sizes are kept, and that #5212 is fixed separately
beforehand. It does not include an editable events caption with a localisation table (8-12
more hours), publishing the metrics through the funds snapshot (16-24 more hours),
admin-editable chart titles and SUDS note (4-6 more hours), changes after the final visual
design (8-16 more hours), or code review.

## Open Questions

These need the customer's answer before implementation. Update this section with the
decisions as they are made.

1. Are the participants and events counts entered manually by an administrator? Are they
   cumulative or for the reporting year?
   - Working assumption (#5280): entered manually by an administrator. Whether they are
     cumulative or for the reporting year is still open; one value is stored, with no history.
2. Is "participants who completed the programmes" the same number as the current "changed
   lives" count?
   - Working assumption (#5280): yes; the count is `ChangedLivesBlock.ChangedLivesCount`.
3. Is the SUDS scale 0 to 10 or 0 to 100, and how many decimal places do the averages have?
   - Working assumption (#5280): 0 to 10, one decimal place. Changing it only needs new
     values in `ReportProgramOutcomesConstants`.
4. Do administrators enter the before and after averages directly, rather than individual
   assessments?
   - Working assumption (#5280): yes; the change percentage is entered as well, not
     calculated.
5. Should the distress change be shown as "-40%" under the caption "Зниження...", as in the
   mockup, or as "40%" with the word "reduction"? What should be shown if distress increases?
6. Is NPS entered as raw counts of promoters, passives and detractors, or as percentages?
   - Working assumption (#5280): as percentages, with the score entered separately.
7. Is the NPS shown as a score, such as `+60`, rather than a percentage?
   - Working assumption (#5280): the score is a signed number from -100 to 100.
8. Are the expenses breakdown, funding sources and programme allocation charts removed from
   the public site? Is the programme expenses tab in the admin panel still needed?
9. Is the funds amount the same total as today: the published income total, in UAH for
   Ukrainian and USD for English?
10. Should the new metrics go live on save, like media settings, or be published together
    with the financial report?
    - Working assumption (#5280): live on save.
11. Are the events caption, chart titles and SUDS note fixed texts, or editable in the admin
    panel?
12. Should a block that has no data yet be hidden, or show a placeholder?
13. Do the cards keep the current image sizes: 600×500 for participants and 280×890 for
    funds?

## Risks

- The business rules for the SUDS scale, NPS input, the sign of the change and publish
  timing are still open (see Open Questions). Keep the formulas in one place so later
  answers do not spread across the code.
- Title limits already differ between the frontend and the backend. The frontend allows 2
  to 50 characters; the backend requires 10 to 50 for `CollectedFundsBlockConstants` and 10
  to 20 for `ChangedLivesBlockConstants`. After the swap, the participants caption,
  "учасників, які вже пройшли програми", has 35 characters and would be rejected by
  `ChangedLivesBlock`. The frontend also reports a minimum of 2 digits for changed lives,
  while the backend checks a value of at least 0. Align these limits as part of the
  redesign. #5280 raised the backend maximum for `ChangedLivesBlock` titles to 50; the
  minimums (2 on the frontend, 10 on the backend) still differ.
- The centre column gets more content than today. Check the fixed card and chart heights at
  768px and 1440px once the final design is available.
