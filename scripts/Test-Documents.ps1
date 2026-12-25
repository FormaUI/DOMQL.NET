#!/usr/bin/env pwsh
#Requires -Version 7

<#
.SYNOPSIS
Checks DOMQL.NET's documents: they meet Dev-Workflows' documentation standard, and every link they give reaches its
document and anchor, at the release it names.

.DESCRIPTION
Reads each of the repository's Markdown documents, outside its code blocks and inline code, and each of its workflows,
and checks that:

- a link to another of DOMQL.NET's documents, relative or into FormaUI/DOMQL.NET, names a file that's there, and an
  anchor that file gives. A relative link, or one at main, reads the working tree, and so does one at the tag of the
  version the package project declares, v<version>, until that tag is cut. A link at any other ref, a commit or a cut
  tag, reads the file and its anchors from that ref in DOMQL.NET's history. A link's query, such as an image's
  ?raw=true, is left out;
- the README, which the package ships and a reader reads where it's installed, links into DOMQL.NET only by its
  address, at v<version>, and relatively only to an anchor of its own;
- a link into DOMQL names the release DOMQL.NET builds against, the version of formaui-net.DOMQL the package project
  references, and a file and an anchor that release holds;
- every link into Dev-Workflows outside the decisions and the changelog names one release, and every action a workflow
  calls from it is pinned to the commit that release's tag names, with the tag beside it, and no workflow calls an
  action of FormaUI Versioning, which Dev-Workflows was. A link in a decision or a changelog entry keeps its release
  where its sentence tells what happened or it belongs to a superseded decision, and moves with each take where it
  states what holds now, which the take's review holds rather than this check;
- the documents meet the documentation standard of that release, as its Test-DocumentStandard checks them, and each
  document in docs/accepted or docs/rejected has a decision that links it.

Each problem is listed, and any problem fails the check. The standard's advisory findings are listed too, and fail
nothing.

.NOTES
DOMQL.NET's history is read from this repository, so a checkout for the check holds the history and the tags, as a
clone does.

DOMQL's documents are read from the history of a DOMQL checkout: the one DOMQL_SOURCE names, or formaui-net.DOMQL beside
this repository. The release's tag is fetched where the checkout lacks it.

The commit a Dev-Workflows release's tag names is read from the history of a checkout at that release: the one
DEV_WORKFLOWS_SOURCE names, or the one the tooling installs, ~/.dev-workflows/<tag>.

.EXAMPLE
./scripts/Test-Documents.ps1
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
# Each native command's exit code is checked where it runs, so one that fails is never thrown for first.
$PSNativeCommandUseErrorActionPreference = $false

$root = Split-Path $PSScriptRoot -Parent
$domql = if ($env:DOMQL_SOURCE) { (Resolve-Path -LiteralPath $env:DOMQL_SOURCE).Path } else { Join-Path (Split-Path $root -Parent) 'formaui-net.DOMQL' }
$project = Get-Content -LiteralPath (Join-Path $root 'src' 'Forma.DOMQL.NET' 'Forma.DOMQL.NET.csproj') -Raw
$domqlTag = 'v' + [regex]::Match($project, 'Include="formaui-net\.DOMQL" Version="([^"]+)"').Groups[1].Value
$problems = [System.Collections.Generic.List[string]]::new()

# The release being made, by the version the package project declares, and whether its tag is cut: until it is, a link
# at that tag reads the working tree, as one at main does.
$release = 'v' + [regex]::Match($project, '<Version>([^<]+)</Version>').Groups[1].Value
git -C $root rev-parse --verify --quiet "refs/tags/$release^{commit}" *> $null
$releaseCut = $LASTEXITCODE -eq 0

# The documents the package ships, which a reader reads where they're installed.
$shipped = 'README.md'

# The folders that hold no document of DOMQL.NET's: Git's, the sandbox Git ignores, and what builds and installs write.
$skipped = '.git', '.sandbox', '.playwright', '.vs', '.idea', 'artifacts', 'bin', 'obj', 'node_modules'

# The lines of a Markdown text outside its fenced code blocks, each with its number.
function Get-ProseLine {
    param([Parameter(Mandatory)] [AllowEmptyString()] [string] $Text)

    $fenced = $false
    $number = 0

    foreach ($line in $Text -split '\r?\n') {
        $number++

        if ($line -match '^\s*(```|~~~)') {
            $fenced = -not $fenced
        }
        elseif (-not $fenced) {
            [pscustomobject]@{ Line = $line; Number = $number }
        }
    }
}

# The anchors GitHub gives a Markdown text: each heading's, a repeated heading's numbered from its second, and each
# explicit id.
function Get-Anchor {
    param([Parameter(Mandatory)] [AllowEmptyString()] [string] $Text)

    $anchors = [System.Collections.Generic.HashSet[string]]::new()
    $repeats = @{}

    foreach ($prose in Get-ProseLine -Text $Text) {
        foreach ($match in [regex]::Matches($prose.Line, '<a\s+(?:id|name)="([^"]+)"')) {
            $null = $anchors.Add($match.Groups[1].Value)
        }

        if ($prose.Line -match '^#{1,6}\s+(.+?)\s*#*\s*$') {
            $heading = $Matches[1] -replace '\[([^\]]*)\]\([^)]*\)', '$1'
            $slug = ($heading.ToLowerInvariant() -replace '[^\p{L}\p{M}\p{N}\p{Pc} -]', '') -replace ' ', '-'
            $count = if ($repeats.ContainsKey($slug)) { $repeats[$slug] } else { 0 }
            $repeats[$slug] = $count + 1
            $null = $anchors.Add($(if ($count -eq 0) { $slug } else { "$slug-$count" }))
        }
    }

    , $anchors
}

# The anchors of each of DOMQL.NET's documents a link names, read once for the run.
$ownAnchors = @{}

function Test-OwnLink {
    param([Parameter(Mandatory)] [string] $Path, [string] $Fragment)

    if (-not (Test-Path -LiteralPath $Path)) {
        return "names $([System.IO.Path]::GetRelativePath($root, $Path).Replace('\', '/')), which isn't there"
    }

    if ($Fragment -and $Path.EndsWith('.md')) {
        if (-not $ownAnchors.ContainsKey($Path)) {
            $ownAnchors[$Path] = Get-Anchor -Text (Get-Content -LiteralPath $Path -Raw)
        }

        if (-not $ownAnchors[$Path].Contains([uri]::UnescapeDataString($Fragment))) {
            return "names #$Fragment, which $([System.IO.Path]::GetRelativePath($root, $Path).Replace('\', '/')) doesn't give"
        }
    }
}

# Each of DOMQL.NET's files a link names at a ref of its history, as that ref holds it, read once for the run; a file
# the ref doesn't hold reads as null.
$historyFiles = @{}

function Test-OwnHistoryLink {
    param([Parameter(Mandatory)] [string] $Ref, [Parameter(Mandatory)] [AllowEmptyString()] [string] $Path, [string] $Fragment)

    git -C $root rev-parse --verify --quiet "$Ref^{commit}" *> $null
    if ($LASTEXITCODE -ne 0) {
        return "names DOMQL.NET's $Ref, which its history doesn't hold"
    }

    $key = "${Ref}:$Path"
    if (-not $historyFiles.ContainsKey($key)) {
        $text = git -C $root show $key 2>$null
        $historyFiles[$key] = if ($LASTEXITCODE -eq 0) { $text -join "`n" } else { $null }
    }

    if ($null -eq $historyFiles[$key]) {
        return "names $Path, which DOMQL.NET's $Ref doesn't hold"
    }

    if ($Fragment -and $Path.EndsWith('.md') -and -not (Get-Anchor -Text $historyFiles[$key]).Contains([uri]::UnescapeDataString($Fragment))) {
        return "names #$Fragment, which $Path at DOMQL.NET's $Ref doesn't give"
    }
}

# Each of DOMQL's documents a link names, as the release's tag holds it, read once for the run; a file the tag doesn't
# hold reads as null.
$domqlFiles = @{}

function Test-DomqlLink {
    param([Parameter(Mandatory)] [string] $Ref, [Parameter(Mandatory)] [AllowEmptyString()] [string] $Path, [string] $Fragment)

    if ($Ref -cne $domqlTag) {
        return "names DOMQL's $Ref, where a link names the release DOMQL.NET builds against, $domqlTag"
    }

    if (-not $domqlFiles.ContainsKey($Path)) {
        $text = git -C $domql show "${domqlTag}:$Path" 2>$null
        $domqlFiles[$Path] = if ($LASTEXITCODE -eq 0) { $text -join "`n" } else { $null }
    }

    if ($null -eq $domqlFiles[$Path]) {
        return "names $Path, which DOMQL's $domqlTag doesn't hold"
    }

    if ($Fragment -and $Path.EndsWith('.md') -and -not (Get-Anchor -Text $domqlFiles[$Path]).Contains([uri]::UnescapeDataString($Fragment))) {
        return "names #$Fragment, which $Path at DOMQL's $domqlTag doesn't give"
    }
}

# DOMQL's documents are read at the release's tag, from a checkout's history.
if (-not (Test-Path -LiteralPath (Join-Path $domql '.git'))) {
    throw "DOMQL.NET's documents link to DOMQL's at $domqlTag, which this check reads from a DOMQL checkout at $domql; clone FormaUI/DOMQL there, or set DOMQL_SOURCE to a checkout."
}

git -C $domql cat-file -e "refs/tags/$domqlTag^{commit}" 2>$null
if ($LASTEXITCODE -ne 0) {
    git -C $domql fetch --quiet origin "refs/tags/${domqlTag}:refs/tags/${domqlTag}"
    if ($LASTEXITCODE -ne 0) {
        throw "The DOMQL checkout at $domql doesn't have the tag $domqlTag, and fetching it failed."
    }
}

$documents = @(Get-ChildItem -LiteralPath $root -Filter '*.md' -File -Recurse |
        Where-Object { -not ([System.IO.Path]::GetRelativePath($root, $_.FullName) -split '[\\/]' | Where-Object { $_ -in $skipped }) } |
        Sort-Object FullName)
$linkCount = 0
$devWorkflowsTags = [System.Collections.Generic.HashSet[string]]::new()

# The decisions and the changelog, whose links into Dev-Workflows keep their release where they tell what happened or belong to a superseded decision, and move with each take where they state what holds now.
$records = 'CHANGELOG.md', 'DECISIONS.md'

foreach ($document in $documents) {
    $name = [System.IO.Path]::GetRelativePath($root, $document.FullName).Replace('\', '/')

    foreach ($prose in Get-ProseLine -Text (Get-Content -LiteralPath $document.FullName -Raw)) {
        # A link written inside inline code is text.
        $line = $prose.Line -replace '`[^`]*`', ''
        $targets = @([regex]::Matches($line, '\]\(([^)\s]+)(?:\s+"[^"]*")?\)') | ForEach-Object { $_.Groups[1].Value }) +
            @([regex]::Matches($line, '^\[[^\]]+\]:\s*(\S+)') | ForEach-Object { $_.Groups[1].Value })

        foreach ($target in $targets) {
            $linkCount++
            $problem = $null

            if ($name -in $shipped -and $target -notmatch '^(#|[a-z][a-z0-9+.-]*:)') {
                $problem = "links within DOMQL.NET relatively, where a document the package ships links by its address, at $release"
            }
            elseif ($target -match '^https://github\.com/FormaUI/DOMQL\.NET/(?:blob|tree|raw)/(?<ref>[^/#?]+)/?(?<path>[^#?]*)(?:\?[^#]*)?(?:#(?<fragment>.*))?$') {
                $ref = $Matches['ref']
                $path = [uri]::UnescapeDataString($Matches['path'])
                $fragment = $Matches['fragment']

                if ($name -in $shipped -and $ref -cne $release) {
                    $problem = "names DOMQL.NET's $ref, where a document the package ships links at the release it ships with, $release"
                }
                elseif ($ref -ceq 'main' -or ($ref -ceq $release -and -not $releaseCut)) {
                    $problem = Test-OwnLink -Path (Join-Path $root $path) -Fragment $fragment
                }
                else {
                    $problem = Test-OwnHistoryLink -Ref $ref -Path $path.TrimEnd('/') -Fragment $fragment
                }
            }
            elseif ($target -match '^https://github\.com/FormaUI/DOMQL/blob/(?<ref>[^/]+)/(?<path>[^#]*)(?:#(?<fragment>.*))?$') {
                $problem = Test-DomqlLink -Ref $Matches['ref'] -Path $Matches['path'] -Fragment $Matches['fragment']
            }
            elseif ($target -match '^https://github\.com/AlonSoft-net/Dev-Workflows/blob/(?<ref>[^/]+)/') {
                if ($name -notin $records) {
                    $null = $devWorkflowsTags.Add($Matches['ref'])
                }
            }
            elseif ($target -notmatch '^[a-z][a-z0-9+.-]*:') {
                $path, $fragment = $target -split '#', 2
                $linked = if ($path) { Join-Path $document.DirectoryName ([uri]::UnescapeDataString($path)) } else { $document.FullName }
                $problem = Test-OwnLink -Path ([System.IO.Path]::GetFullPath($linked)) -Fragment $fragment
            }

            if ($problem) {
                $problems.Add("${name}:$($prose.Number): $target $problem")
            }
        }
    }
}

# The actions each workflow calls from Dev-Workflows, by the commit each pins and the release its comment names.
$workflows = @(Get-ChildItem -LiteralPath (Join-Path $root '.github' 'workflows') -Filter '*.yml' -File)
$actions = @(foreach ($workflow in $workflows) {
        $text = Get-Content -LiteralPath $workflow.FullName -Raw

        if ($text -match 'uses: FormaUI/Versioning/') {
            $problems.Add(".github/workflows/$($workflow.Name) calls an action of FormaUI Versioning, which Dev-Workflows was")
        }

        foreach ($match in [regex]::Matches($text, 'uses: AlonSoft-net/Dev-Workflows/(\S+)@(\S+) # (\S+)')) {
            [pscustomobject]@{ Workflow = $workflow.Name; Action = $match.Groups[1].Value; Commit = $match.Groups[2].Value; Tag = $match.Groups[3].Value }
        }
    })

$tags = @(@($devWorkflowsTags) + @($actions | ForEach-Object Tag) | Sort-Object -Unique)
$commits = @($actions | ForEach-Object Commit | Sort-Object -Unique)

# The Dev-Workflows checkout at the release DOMQL.NET follows, where the links and the actions name one.
$checkout = if ($tags.Count -ne 1) { $null } elseif ($env:DEV_WORKFLOWS_SOURCE) { [System.IO.Path]::GetFullPath($env:DEV_WORKFLOWS_SOURCE, $PWD.ProviderPath) } else { Join-Path $HOME '.dev-workflows' $tags[0] }

if ($tags.Count -ne 1) {
    $problems.Add("The links into Dev-Workflows and the actions the workflows call from it name $(if ($tags.Count -eq 0) { 'no release' } else { $tags -join ', ' }), where they name one, the release DOMQL.NET follows")
}

if ($actions.Count -eq 0) {
    $problems.Add('No workflow calls an action of Dev-Workflows')
}
elseif ($commits.Count -ne 1 -or $commits[0] -notmatch '^[0-9a-f]{40}$') {
    $problems.Add("The workflows call Dev-Workflows' actions at $($commits -join ', '), where they pin one full commit, the release's")
}
elseif ($tags.Count -eq 1) {
    # The commit the release's tag names, read from the history of a Dev-Workflows checkout at that release.
    $tag = $tags[0]
    $output = @(git -C $checkout rev-parse --verify --quiet "refs/tags/$tag^{commit}" 2>&1)
    $released = @($output | Where-Object { $_ -isnot [System.Management.Automation.ErrorRecord] }) -join ''

    if ($LASTEXITCODE -ne 0 -or -not $released) {
        $reason = (@($output | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] }) -join ' ').Trim()
        $problems.Add("Dev-Workflows' $tag can't be read from $checkout, the checkout DEV_WORKFLOWS_SOURCE names or the tooling installs for that release: $(if ($reason) { $reason } else { 'it holds no such tag' })")
    }
    elseif ($commits[0] -cne $released) {
        $problems.Add("The workflows call Dev-Workflows' actions at $($commits[0]), where its $tag is $released")
    }
}

# The documentation standard of the release DOMQL.NET follows, checked by that release's Test-DocumentStandard in a
# process of its own, so the module it imports stays out of the caller's session.
$standard = $null
$module = if ($checkout) { Join-Path $checkout 'modules' 'Dev-Workflows.psd1' }

if ($module -and -not (Test-Path -LiteralPath $module)) {
    $problems.Add("The documentation standard can't be checked: $checkout, the checkout DEV_WORKFLOWS_SOURCE names or the tooling installs for $($tags[0]), holds no $([System.IO.Path]::GetRelativePath($checkout, $module).Replace('\', '/'))")
}
elseif ($module) {
    $standard = pwsh -NoProfile -NonInteractive -Command {
        param($Module, $Root, $Exclude)

        $ErrorActionPreference = 'Stop'
        Import-Module $Module
        Test-DocumentStandard -Root $Root -Repository 'FormaUI/DOMQL.NET' -Exclude $Exclude
    } -args $module, $root, $skipped

    if ($LASTEXITCODE -ne 0 -or $null -eq $standard) {
        throw "Dev-Workflows' Test-DocumentStandard, from $module, failed before it checked the documents."
    }

    foreach ($finding in @($standard.Findings)) {
        Write-Host "  Advisory: $finding"
    }

    foreach ($problem in @($standard.Problems)) {
        $problems.Add($problem)
    }

    # Each document in docs/accepted or docs/rejected that no decision links, which the check names in a sentence of its own.
    foreach ($document in @($standard.Unrecorded)) {
        $problems.Add($document)
    }
}

Write-Host "Checked $($documents.Count) documents and the $linkCount links they give, DOMQL's at $domqlTag, and the $($actions.Count) actions the workflows call from Dev-Workflows$(if ($standard) { ", and the documents against Dev-Workflows $($tags[0])'s documentation standard" })."

if ($problems.Count -gt 0) {
    foreach ($problem in $problems) {
        Write-Host "  $problem"
    }

    throw "The documents' check found $($problems.Count) $(if ($problems.Count -eq 1) { 'problem' } else { 'problems' })."
}
