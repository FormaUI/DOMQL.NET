#!/usr/bin/env pwsh
#Requires -Version 7

<#
.SYNOPSIS
Checks DOMQL.NET's documents: every link they give reaches its document and anchor, at the release it names.

.DESCRIPTION
Reads each of the repository's Markdown documents, outside its code blocks and inline code, and each of its workflows,
and checks that:

- a link to another of DOMQL.NET's documents, relative or into FormaUI/DOMQL.NET, names a file that's there, and an
  anchor that file gives;
- a link into DOMQL names the release DOMQL.NET builds against, the version of formaui-net.DOMQL the package project
  references, and a file and an anchor that release holds;
- every link into Dev-Workflows outside the decisions and the changelog names one release, and every action a workflow
  calls from it is pinned to the commit that release's tag names, with the tag beside it, and no workflow calls an
  action of FormaUI Versioning, which Dev-Workflows was. A link in a decision or a changelog entry keeps its release
  where its sentence tells what happened or it belongs to a superseded decision, and moves with each take where it
  states what holds now, which the take's review holds rather than this check.

Each problem is listed, and any problem fails the check.

.NOTES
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

# Each of DOMQL's documents a link names, as the release's tag holds it, read once for the run; a file the tag doesn't
# hold reads as null.
$domqlFiles = @{}

function Test-DomqlLink {
    param([Parameter(Mandatory)] [string] $Ref, [Parameter(Mandatory)] [string] $Path, [string] $Fragment)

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
$records = 'CHANGELOG.md', 'docs/decisions.md'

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

            if ($target -match '^https://github\.com/FormaUI/DOMQL\.NET/blob/[^/]+/(?<path>[^#]*)(?:#(?<fragment>.*))?$') {
                $problem = Test-OwnLink -Path (Join-Path $root ([uri]::UnescapeDataString($Matches['path']))) -Fragment $Matches['fragment']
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
    $checkout = if ($env:DEV_WORKFLOWS_SOURCE) { [System.IO.Path]::GetFullPath($env:DEV_WORKFLOWS_SOURCE, $PWD.ProviderPath) } else { Join-Path $HOME '.dev-workflows' $tag }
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

Write-Host "Checked $($documents.Count) documents and the $linkCount links they give, DOMQL's at $domqlTag, and the $($actions.Count) actions the workflows call from Dev-Workflows."

if ($problems.Count -gt 0) {
    foreach ($problem in $problems) {
        Write-Host "  $problem"
    }

    throw "The documents' check found $($problems.Count) $(if ($problems.Count -eq 1) { 'problem' } else { 'problems' })."
}
