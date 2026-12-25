# Contributing to DOMQL.NET

## Set up

DOMQL.NET builds and tests against a DOMQL checkout, so clone both side by side:

```powershell
git clone https://github.com/FormaUI/DOMQL.git formaui-net.DOMQL
git clone https://github.com/FormaUI/DOMQL.NET.git formaui-net.DOMQL.NET
```

To build against a checkout elsewhere, set `DOMQL_SOURCE` to its path.

The documents' check reads the commit the workflows pin Dev-Workflows' actions to, and runs Dev-Workflows' documentation standard's check, from a checkout of [Dev-Workflows](https://github.com/AlonSoft-net/Dev-Workflows) at the release DOMQL.NET follows, `<tag>` as `CLAUDE.md` names it: the one `DEV_WORKFLOWS_SOURCE` names, or the one its tooling installs, `~/.dev-workflows/<tag>`, which this makes:

```powershell
git clone --branch <tag> https://github.com/AlonSoft-net/Dev-Workflows.git ~/.dev-workflows/<tag>
```

You need:

- The .NET SDK `global.json` pins, or a later patch of its feature band. A later patch rewrites the lock files it reaches as it restores, a change that stays out of every commit, since the SDK taker's commit for that patch carries it, as [D15](DECISIONS.md#d15) records. CI holds every commit's lock files to a restore with the pin, through Dev-Workflows' `sdk-locks`, so a commit that carries such a rewrite fails there.
- Node.js 24, for the browser module's tests and for DOMQL's sources they read.
- PowerShell 7, for `build.ps1`.

## Layout

| Path | What it holds |
| --- | --- |
| `src/Forma.DOMQL.NET/` | The library, and its browser module in `wwwroot/` |
| `tests/Forma.DOMQL.NET.Tests/` | The library's tests |
| `tests/scripts/` | The browser module's tests |
| `tests/Forma.DOMQL.NET.Browser.Host/` | The application the browser checks drive |
| `tests/Forma.DOMQL.NET.Browser.Tests/` | The browser checks |
| `scripts/` | The documents' check, and the package's file list |
| `spec/`, `docs/` | The specification, the roadmap and the catalog, and the accepted design in `docs/accepted/` |

## Before opening a pull request

Run `./build.ps1 -Browser` from the repository root. It checks the links the documents give and holds the documents to Dev-Workflows' documentation standard, runs the browser module's tests, builds the solution with no warnings, runs the library's tests, checks the formatting, and runs the browser checks, which start the host application and drive its page in headless Chromium, installed through Playwright the first time. Run `./build.ps1 -Full -Browser` where a change reaches the package: it also packs the package and checks it holds exactly the files `scripts/packages/nuget.files` lists.

In your pull request, explain the problem, the resulting behavior and how you verified the change.

## Commit messages

Commits follow [Dev-Workflows' commits](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/commits.md): one purpose per commit, passing the gate on its own, a title under 50 characters, lowercase and imperative, and no attribution trailer. A commit's scope names the area of DOMQL.NET the change belongs to, as `fix(connection): …`, and is left out where the change spans DOMQL.NET, as [D22](DECISIONS.md#d22) records.

<a id="versions-and-releases"></a>

## Versions and releases

DOMQL.NET follows [Dev-Workflows `v1.0.0-rc.6`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md), the rules it versions, branches, commits, verifies, releases and packages its work by, and keeps its records by. DOMQL.NET states here what those rules leave to a project.

**The public contract,** which the [stages](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/versions.md#stages)' promises cover, is DOMQL.NET's API, as its [specification](spec/README.md) states it. The connection it speaks is DOMQL's contract, and the language a query is written in is Nexo's.

**The version** is the package version, declared once, as `<Version>` in `src/Forma.DOMQL.NET/Forma.DOMQL.NET.csproj`. The package and the release's tag carry it, and the [changelog](CHANGELOG.md) records what each release changed in the API.

**The gates.** The fast gate, `./build.ps1 -Browser`, runs the documents' check, `scripts/Test-Documents.ps1`, the browser module's tests, the build with no warnings, the library's tests, the format check and the browser checks. The full gate, `./build.ps1 -Full -Browser`, runs it, then packs the package and its symbols into `artifacts/` and checks the package holds exactly the files `scripts/packages/nuget.files` lists. A gate that passes ends by writing each step's time, which CI adds to the job's summary.

**The affected set** of a change is worked out from the paths it changes, as the nightly run's parts are in `ci.yml`, and it runs before the change is pushed:

- **The documents alone,** Markdown files other than `README.md`, which the package carries, and the workflows, reach the documents' check, `./scripts/Test-Documents.ps1`.
- **Every other file a check reads** reaches the fast gate: the library and its browser module, the tests, the scripts, the solution and `Directory.Build.props`, `global.json`, `build.ps1`, `.editorconfig` and `.gitattributes`.
- **What every check rests on, and what the package holds,** reach the full gate: `build.ps1`, `global.json`, `Directory.Build.props`, the package project, `scripts/packages/`, and the files the package carries beside the library: `README.md`, `LICENSE` and `NOTICE`.

**The platforms.** DOMQL.NET is developed on Windows and checked on Linux, ubuntu-24.04, in CI, each with the .NET SDK `global.json` pins, Node 24, and the Chromium Playwright installs for the browser checks. Windows' tier is the gate on the development machine, and Linux's is CI's; a Linux tier on the development machine is [planned](docs/roadmap.md#7-a-linux-tier-on-the-development-machine).

**SDK patches** come through Dev-Workflows' [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md#the-sdk-taker). The taker runs in Dev-Workflows' automation and reads `dev-workflows.json` at DOMQL.NET's root, as [D20](DECISIONS.md#d20) and [D21](DECISIONS.md#d21) record. The taker commits each newer patch of the pinned feature band to `integration/sdk-<version>`, with the lock files the patch moves, and fast-forwards `dev` once `ci.yml` passes there. `dev-workflows.json` also turns on Dev-Workflows' [CI watcher](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md#the-ci-watcher), which reports each failed run of `ci.yml` once, naming its failed jobs, and a nightly run that's overdue, in an issue labeled `ci-watch`.

**What its runs take,** each gate's disk and memory, is [planned](docs/roadmap.md#8-the-runs-budgets).

**The workflows.** `ci.yml` cancels its run in progress on a ref once a newer run of the same event starts there, and `release.yml` never cancels its run in progress: a newer run waits for it to end:

| Workflow | Runs on | What it does |
| --- | --- | --- |
| `ci.yml` | [CI's triggers](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/verification.md#when-ci-runs-each-gate) alone: a push of an integration branch, `integration/<name>`; a push of `candidate` or of a long-term line's branch, `release/X.Y`; the nightly schedule, which checks `dev` where it moved since the gate last passed on it; a run dispatched by hand, which states its reason; and an outside contributor's pull request. A push to `dev` or to a fix or feature branch runs nothing, its gate having run before the push | The full gate, through `checks.yml`, on the commit the run checks; an outside contributor's pull request runs the fast gate. The nightly run checks `dev` with `dev`'s own `checks.yml`, and only the parts `dev`'s change reaches, which Dev-Workflows' `reach` works out from the commit its last passing run checked: the documents' check alone where the change reaches the documents alone. It checks each commit once: it skips a commit an earlier nightly run failed on, and checks one again only where that run was cancelled or failed in the infrastructure. Its last job, `Gate`, gives the run's one status, and Dev-Workflows' CI watcher reports a run that fails |
| `checks.yml` | A call from `ci.yml`, given the commit and the parts that run | The full gate's parts, each a job of its own, against DOMQL checked out at the release the package depends on: `Documents`, the documents' check alone, and `Library`, the gate. Before the gate, Dev-Workflows' `sdk-locks` restores, evaluating every package afresh, with the patch on an SDK taker's branch, `integration/sdk-<version>`, and with the pin elsewhere; where that moves a lock file, it keeps the moved lock files as its `sdk-locks` artifact and fails the run. The run of a push to `candidate` or to a long-term line's branch keeps the package and its symbols as its `packages` artifact, and its record of the commit, the version and each file's digest as its `gate-record` artifact, through Dev-Workflows' `gate-record`. Each job ends at 10 minutes, as `ci.yml`'s do, a deadline only a run that stopped making progress meets |
| `release.yml` | A `v*` tag's push, in the `release` environment, which only `v*` tags and `main` deploy to. Its fill runs from a dispatch on `main`, once a release brings this workflow to `main` | Dev-Workflows' [release workflow](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md#the-release-workflow), which the install command renders from `dev-workflows.json`'s `release`, and which the release check holds to the template. The [release check](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/releases.md#the-release-check), then the full gate's package and its symbols attached to the tag's GitHub release with their digests, and published to nuget.org through trusted publishing, the one destination `dev-workflows.json`'s `publishing` names. The fill publishes a released version to a destination that `publishing` adds after that release. Each job ends at 120 minutes, the release workflow's default |

`dev` and `main` require `ci.yml`'s `Gate`, and only the admins update `main`, as the [rulesets](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md#the-rulesets-command) Dev-Workflows defines hold them. A push to `dev` meets `Gate` through the admins' bypass, its gate having run before the push, and the release command moves `main`.

**The package:**

| Package | What it holds | Its targets | Its feed | Depends on |
| --- | --- | --- | --- | --- |
| NuGet, `formaui-net.DOMQL.NET` | The library and its documentation file, and the browser module it serves at `_content/domql.net/`, with the README, license and notice, as `scripts/packages/nuget.files` lists them, and its symbols beside it | `net11.0` applications | nuget.org | `formaui-net.DOMQL`, the DOMQL release DOMQL.NET builds against, whose bundle the browser module imports, and Microsoft.JSInterop |

The package declares DOMQL's release as the lowest version it works with. DOMQL.NET builds with that release exactly, as with every package it takes: each project's lock file, `packages.lock.json`, pins each package's version, and CI restores in locked mode, so a lock out of step with the references fails the restore. Taking another release of DOMQL changes the reference and the locks in a commit of their own, restored with `--force-evaluate`: a locked restore accepts the lines the old version leaves in the locks, and `sdk-locks` fails the run on them.

**The records,** each committed here:

| Record | Where DOMQL.NET keeps it |
| --- | --- |
| Each release | The [changelog](CHANGELOG.md) |
| Its decisions | The [decisions](DECISIONS.md) |
| Where it stands, and what comes next | The [roadmap](docs/roadmap.md) |
| What it implements | The [catalog](docs/catalog.md) |
| Its requests, filed with another project or answered for one | The [requests](REQUESTS.md) |

<a id="cut-a-release"></a>

## Cut a release

A release is the candidate DOMQL.NET's known consumers tested, moved to `main` and tagged there, as [Dev-Workflows' releases](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/releases.md#releasing-a-candidate) set out. Publishing its package is the step after it. The maintainer starts a release, and runs Dev-Workflows' commands from the checkout of the release DOMQL.NET follows, in a clone of DOMQL.NET on `dev`, while work goes on landing on `dev`:

1. **Set the release on `dev`.** Check that the package project declares the release's version, `<Version>`, and the DOMQL release it depends on, with DOMQL's documents linked at that release and the README's links into DOMQL.NET at `v<version>`, and that the changelog's newest entry names the release.
2. **Select the candidate.** The [candidate command](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md#the-candidate-command) dates the changelog's newest entry by the day of the release, in a commit on `dev`, and moves `candidate` to `dev`'s tip, where `ci.yml` runs the full gate, against DOMQL checked out at the release the package depends on, and records it. Run again, it says whether the gate has passed.

   ```powershell
   pwsh -NoProfile -File ~/.dev-workflows/v1.0.0-rc.6/commands/New-Candidate.ps1 -Repository FormaUI/DOMQL.NET -Version <version> -Path .
   ```

3. **Test it.** Each known consumer tests the candidate's commit, as [pre-testing a candidate](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/requests.md#pre-testing-a-candidate) sets out. A fix lands on `dev`, and the candidate command, run again with `-Replace` and `dev`'s tip, makes that tip the candidate, which runs its own gate and its own round of tests.
4. **Release it.** The [release command](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md#the-release-command), given the tested commit, holds the release to the gate's record and the release's other checks, signs the release's annotated tag, `v<version>`, and pushes it with `main` moved to that commit, in one atomic push. A pushed tag is never moved or deleted.

   ```powershell
   pwsh -NoProfile -File ~/.dev-workflows/v1.0.0-rc.6/commands/New-Release.ps1 -Repository FormaUI/DOMQL.NET -Version <version> -Commit <the tested commit> -Path .
   ```

5. **Publish it.** The tag's push runs `release.yml`, which publishes the package and its symbols to nuget.org through trusted publishing. A run that fails runs again for the same tag, and publishes what the feed lacks.

After a release, the next change a caller can notice opens the changelog's next entry.
