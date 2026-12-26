# Roadmap

**Latest release** [`1.0.0-preview.1`](../CHANGELOG.md#v1-0-0-preview-1) · **On dev** [`1.0.0-preview.2`](../CHANGELOG.md#v1-0-0-preview-2), unreleased · [Changelog](../CHANGELOG.md) · [Decisions](../DECISIONS.md) · [Requests](../REQUESTS.md) · [Catalog](catalog.md) · [Features status, retired](https://github.com/FormaUI/DOMQL.NET/blob/3ed66159a980178efbd44dbff35246f0f7e21b2f/docs/features-status.md)

DOMQL.NET `1.0.0-preview.1` is released on nuget.org, and `1.0.0-preview.2` is [on dev](#progress), on DOMQL's `1.0.0-preview.5`. [The nightly run and the release workflow's fill](#outstanding-work) start once that release brings `dev`'s workflows to `main`. Of the open work, [a reaction's result](#5-a-reactions-result-reaching-the-subscriptions-handler) and [a watch's `reportOn`](#6-a-watchs-reporton) wait on what they build on, and [the monthly and long-term releases](#9-the-monthly-release-and-the-long-term-releases) on DOMQL.NET's `1.0.0`.

## Progress

| # | Work | Release | Model time | Status |
| --- | --- | --- | --- | --- |
| 1 | [The first preview: DOMQL from a .NET application, over DOMQL's connection](../CHANGELOG.md#v1-0-0-preview-1) | `1.0.0-preview.1` | 1.4 h | ☑ Released |
| **Released** | | | **1.4 h** | |
| 2 | Modules loaded on request, a subscription's reactions, a watch's resampled refresh, answers streamed beyond the budget, and the browser checks | `1.0.0-preview.2` | 1.1 h | ☑ On dev |
| 3 | Dev-Workflows from `1.0.0-preview.8` to `1.0.0-rc.3`: CI on its occasions, the SDK taker, and the release workflow and its fill | `1.0.0-preview.2` | 7.3 h | ☑ On dev |
| 4 | Dev-Workflows `1.0.0-rc.6`, and the records to its documentation standard | `1.0.0-preview.2` | 0.3 h | ☑ On dev |
| 5 | A reaction's result reaching the subscription's handler | — | ~0.5–2 h | ☐ Later · Blocked |
| 6 | A watch's `reportOn` | — | ~0.5–2 h | ☐ Later · Blocked |
| 7 | A Linux tier on the development machine | — | ~1–3 h | ☐ Later |
| 8 | The runs' budgets | — | ~1–3 h | ☐ Later |
| 9 | The monthly release and the long-term releases | `1.0.0` | ~1–3 h | ☐ Later · Blocked |
| 10 | Dev-Workflows `1.0.0-rc.7` | — | ~0.5–2 h | ☐ Later · Blocked |

## Needs a decision

| Question | Recommendation | What it affects |
| --- | --- | --- |
| Who decided the entries before D23, whose status lines name no one, now that the record form names who decided each entry | The maintainer where the entry's kind says the owner approved or directed it, and a session otherwise, since the kind is where those entries mark the owner's word | [Dev-Workflows `1.0.0-rc.7`](#10-dev-workflows-100-rc7) |

## The work

### 5. A reaction's result reaching the subscription's handler

A reaction's result reaches the subscription's handler beside its event, each mapped onto a type the host names. It's blocked until DOMQL's connection delivers each reaction's result, since it delivers a subscription's event alone and leaves each reaction's result in the browser, as [D6](../DECISIONS.md#d6) records.

### 6. A watch's `reportOn`

A watch's `reportOn` names the parts of its result whose change alone has a snapshot reported, which DOMQL's connection takes among a watch's options. It's blocked until DOMQL.NET has a type for a path into a result, its field names and list indices. [Watches](../spec/README.md#dotnet-watches)

### 7. A Linux tier on the development machine

A failure only Linux shows is found before CI, as [platforms](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/verification.md#platforms) sets out. It needs a container image holding the .NET SDK `global.json` pins, Node 24, PowerShell and Chromium's system libraries, and a command that runs `./build.ps1 -Browser` in it on the working tree. [D9](../DECISIONS.md#d9) planned it.

### 8. The runs' budgets

Each gate's disk and memory, stated in [contributing](../CONTRIBUTING.md#versions-and-releases), with each run checked against them, so a run that outgrows CI's runner fails on the development machine first, as [resources](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/verification.md#resources) sets out. It needs each gate measured on CI's runner. [D9](../DECISIONS.md#d9) planned it.

### 9. The monthly release and the long-term releases

The monthly release and, once a year, a long-term release on a branch of its own, `release/X.Y`, whose push runs the full gate and keeps the package, as Dev-Workflows' [kinds of release](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/versions.md#kinds-of-release) set out. It's blocked until DOMQL.NET's `1.0.0`, as [D11](../DECISIONS.md#d11) records.

### 10. Dev-Workflows `1.0.0-rc.7`

DOMQL.NET takes `1.0.0-rc.7` once it's released, on its own branch, so `Measure-WorkTime` measures it, as [R2](../REQUESTS.md#r2-measure-worktime-measures-a-take-made-in-one-commit) records.

- **Link checks:** `scripts/Test-Documents.ps1` drops the link checks the tooling's take over, as [R3](../REQUESTS.md#r3-the-tooling-checks-every-link-a-projects-documents-give) records. DOMQL's checkout is given at the version the package project references.
- **Per-package versions:** a release that changes nothing in the package publishes nothing, so the README's opening line names the package's own version. The pack passes `PACKAGE_PROPERTIES` to `dotnet pack`, which keeps the commit out of the package.
- **Record form:** `Convert-RecordForm` brings the five root records to the template form, in a commit before the take's.

## Outstanding work

| Gap | What closes it | Dependency |
| --- | --- | --- |
| The nightly run: GitHub runs a schedule from the default branch's workflow alone, and `main`'s `ci.yml`, at `1.0.0-preview.1`, has none. Until that release, a run dispatched on `dev` checks it | The nightly run checks `dev` on its schedule | The next release, which brings `dev`'s `ci.yml` to `main` |
| The release workflow's fill, which publishes a released version to a destination that `publishing` adds after that release, from a dispatch on `main`, which the `release` environment admits, as [D25](../DECISIONS.md#d25) and [D26](../DECISIONS.md#d26) record | A fill dispatched on `main` publishes | The next release, which brings `dev`'s `release.yml` to `main` |

## Proposed

None.

## Deferred

None.

## Rejected proposals

- [Publishing daily builds before `1.0.0`](../DECISIONS.md#d11)
