# Scoped Sonar Findings and Analysis Policy

Tracking issue: [#5074](https://github.com/ita-social-projects/VictoryCenter-Back/issues/5074).
Baseline: `release/1.0.0` at `dccf75ce`; reviewed on 2026-11-29.

## Findings addressed

| Rule | Location | Baseline finding | Change |
| --- | --- | --- | --- |
| S3776, Critical | `SwaggerBasicAuthMiddleware.InvokeAsync` | Cognitive complexity 22 exceeds 15. Issue `AaINHJaMHzP_EbVHtEx3`. | Separate HTTP dispatch, credential parsing and account verification; use early returns. |
| S1541, Critical | `SwaggerBasicAuthMiddleware.InvokeAsync` | Cyclomatic complexity 12 exceeds 10. Issue `AaINHJaMHzP_EbVHtEx4`. | Keep each authentication responsibility in a bounded method. |
| S134, Critical | `SwaggerBasicAuthMiddleware` | More than three nested control-flow statements. Issue `AaGRuuz4WV1cgC4smTEy`. | Flatten account checks while preserving their order and failure handling. |
| S1192 | `ServicesConfiguration` | Four copies of `Local`. Issue `AZ681fT4gFzlK7-PKJ04`. | Use a shared named constant for provider selection and options binding. |
| S1192 | `ServicesConfiguration` | Four copies of `Azure`. Issue `AZ681fT4gFzlK7-PKJ05`. | Use a shared named constant for provider selection and options binding. |

These are maintainability findings, not confirmed security vulnerabilities.
S1192 concerns duplicated string literals, not the separate duplicated-block metric.
No broader repository-wide cleanup is included.

## Behavior preserved

Swagger routing, HTTPS enforcement and the Basic challenge are unchanged.
Unknown and locked accounts still perform a dummy password check. Locked accounts
do not reach the real password check. Incorrect passwords record failed access;
valid credentials grant access only after the failed-access count is reset.
Identity failures retain their existing logs and deny access. The existing
FormatException handling boundary is preserved.

Storage still accepts the exact `Local` and `Azure` values. Local options use the
host web root; Azure options retain the configured root. Implementations, service
lifetimes, configuration keys, endpoints and database schema do not change.

## Rule configuration

`VictoryCenter/.editorconfig` contains file-scoped error severities:

- `S3776`, `S1541` and `S134` for `SwaggerBasicAuthMiddleware.cs`.
- `S1192` for `ServicesConfiguration.cs`.

The intent is to prevent renewed complexity in authentication decisions and
drift in provider identifiers. Thresholds are not increased and no findings,
files or additional coverage areas are excluded. Other rule settings are unchanged.

EditorConfig supplies formatting and diagnostic settings; it does not install
analyzers. Sonar analyzers are supplied by the existing CI scanner, or by an IDE
with Sonar analysis enabled. A plain local `dotnet build` without Sonar analyzers
does not evaluate these rules. There is no application NuGet dependency on
`SonarAnalyzer.CSharp`.

SonarCloud's quality profile remains the source of rule activation and parameters
for server analysis. Scanner integration manages the build ruleset and disables
`WarningsAsErrors`; cloud execution and reporting must be verified in CI rather
than inferred solely from a standalone compiler result.

## Existing CI integration

The existing `.github/workflows/build.yml` runs SonarScanner around the solution
build and publishes analysis and coverage. This refactor does not change the
workflow, scanner installation, cache, authentication or Quality Gate waiting.
Gate thresholds and the new-code definition are unchanged. Uploading analysis
alone is not confirmation that the cloud Quality Gate passed; inspect the
separate SonarCloud result after the PR analysis completes.

## Verification

The standalone diagnostic comparison used SonarAnalyzer 10.37.0.15768, without
retaining it as a project dependency. The pre-refactor source produced S3776,
S1541 and S134 with the same file-scoped settings as the refactored source.
The earlier full-file baseline also reproduced both S1192 diagnostics.
The refactored WebAPI produced no S3776, S1541, S134 or S1192 diagnostics.
This is local verification, not published SonarCloud resolution.

Local reports are in `.tmp/sonar-five-before.log`,
`.tmp/sonar-quality-before.sarif`, `.tmp/sonar-five-after.sarif` and
`.tmp/sonar-five-after.log`. These machine-specific diagnostic files are not
required repository artifacts.

Regression verification covers malformed/missing credentials, HTTPS, Swagger
JSON, non-Swagger path boundaries, Basic scheme casing, UTF-8 and colon/empty
password parsing, lockout, failed-access recording and reset failures. Storage
tests cover both provider sections, root paths, registration lifetimes and
unsupported/missing/case-mismatched provider values.

After removing the project analyzer dependency, locked-mode solution restore
passed, and the full unit suite passed with 4309 passed, six skipped and none
failed. Skipped tests are not counted as successful checks. The focused subset
contains 31 cases. The refactored WebAPI also passed the temporary standalone
analyzer build with all selected diagnostics enabled.

The final Swagger HTTP integration rerun passed all seven tests after removing
the analyzer dependency. Its report is `.tmp/sonar-quality-http/swagger-final.trx`.
These tests use TestServer, not a deployed site. No database or container changes
are needed.

Required CI follow-up after pushing:

1. Confirm analysis executes with the selected rules and the existing profile.
2. Check that all five listed findings are resolved and no regressions appear.
3. Inspect the published Quality Gate result.

## Noise review

The release snapshot has 351 IDE0028, 118 IDE0305 and 45 IDE0300 findings about
collection syntax. These are candidates for a separate team decision on style,
not established false positives. They are not disabled by this change.

Do not disable all imported Roslyn diagnostics: that would also hide useful
warnings such as nullable dereferences. Do not suppress complexity rules globally
or exclude production modules to obtain a passing analysis.

The JSON parsing finding on `appsettings.Production.json` points to a comment
accepted by the .NET configuration provider. If addressed separately, move the
comment into documentation rather than excluding the whole configuration file
from syntax analysis. Other historical findings may already be absent from the
current source; confirm the analyzed revision before changing code.

Existing unrelated dependency advisories and legacy StyleCop analyzer warnings
remain outside this scoped refactor.

## References

- [SonarScanner for .NET behavior](https://docs.sonarsource.com/sonarqube-cloud/analyzing-source-code/scanners/sonarscanner-for-dotnet/using).
- [EditorConfig code-analysis configuration](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/configuration-files).
