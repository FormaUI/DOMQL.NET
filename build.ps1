<#
.SYNOPSIS
Checks DOMQL.NET's documents, runs the browser module's tests, builds DOMQL.NET and its tests, runs them, and checks its formatting.

.PARAMETER Clean
Removes every build output first, so the build starts from nothing.

.PARAMETER Full
Runs the full gate: the gate, then the NuGet package and its symbols packed into artifacts/ as a release ships them, and checked against the files scripts/packages/nuget.files lists.

.PARAMETER Browser
Also runs the browser checks: the host application in tests/ started, and its page driven in headless Chromium, which Playwright installs first where it is not, with the system libraries it needs on a Linux CI machine.

.NOTES
A run that passes ends by writing each step's time and its own, which CI adds to the job's summary too.

DOMQL.NET builds and tests against a DOMQL checkout: the one DOMQL_SOURCE names, or formaui-net.DOMQL beside this repository. Its tests read the change sets' conformance corpus there, and the browser module's tests DOMQL's sources, with the dependencies that checkout installs.

The documents' check reads the commit the tag of the release CLAUDE.md names, which the workflows pin Dev-Workflows' actions to, from a checkout of Dev-Workflows at that release: the one DEV_WORKFLOWS_SOURCE names, or ~/.dev-workflows/<tag>, which the tooling installs. Where that checkout is missing, the build stops before it installs or checks anything, and says how to clone it. Where the checkout lacks the tag, the build fetches it.

.EXAMPLE
./build.ps1 -Clean

.EXAMPLE
./build.ps1 -Full

.EXAMPLE
./build.ps1 -Browser
#>
[CmdletBinding()]
param(
    [switch] $Clean,
    [switch] $Full,
    [switch] $Browser
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
# Each native command's exit code is checked where it runs, so one that fails is never thrown for first.
$PSNativeCommandUseErrorActionPreference = $false

$root = $PSScriptRoot
$solution = Join-Path $root 'Forma.DOMQL.NET.slnx'
$scripts = Join-Path $root 'tests' 'scripts'
$artifacts = Join-Path $root 'artifacts'
$domql = if ($env:DOMQL_SOURCE) { (Resolve-Path -LiteralPath $env:DOMQL_SOURCE).ProviderPath } else { Join-Path (Split-Path $root -Parent) 'formaui-net.DOMQL' }

# Each step's time, written as a run that passes ends, so a change to the gate is measured step by step.
$stepTimes = [System.Collections.Generic.List[object]]::new()
$stepClock = [System.Diagnostics.Stopwatch]::new()
$runClock = [System.Diagnostics.Stopwatch]::StartNew()
$stepName = $null

# Records the time of the step that is running, if one is.
function Stop-Step {
    if ($script:stepName) {
        $stepTimes.Add([pscustomobject]@{ Step = $script:stepName; Seconds = $stepClock.Elapsed.TotalSeconds })
        $script:stepName = $null
    }
}

# Ends the step that is running, and starts the one named.
function Start-Step {
    param([Parameter(Mandatory)] [string] $Name)

    Stop-Step
    Write-Host $Name
    $script:stepName = $Name
    $stepClock.Restart()
}

# Writes each step's time and the run's, and in CI adds them to the job's summary.
function Write-StepTime {
    Stop-Step
    $lines = @($stepTimes | ForEach-Object { '{0,8:N1} s  {1}' -f $_.Seconds, $_.Step }) + ('{0,8:N1} s  The run' -f $runClock.Elapsed.TotalSeconds)
    Write-Host "Each step's time:"
    $lines | ForEach-Object { Write-Host $_ }

    if ($env:GITHUB_STEP_SUMMARY) {
        $rows = @($stepTimes | ForEach-Object { '| {0} | {1:N1} s |' -f $_.Step, $_.Seconds }) + ('| The run | {0:N1} s |' -f $runClock.Elapsed.TotalSeconds)
        Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value (@("### Each step's time", '', '| Step | Time |', '| --- | --- |') + $rows + '')
    }
}

if ($Clean) {
    Start-Step 'Cleaning'
    Get-ChildItem $root -Directory -Recurse -Include 'bin', 'obj' | Where-Object { $_.FullName -notmatch 'node_modules' } | Remove-Item -Recurse -Force
    if (Test-Path $artifacts) {
        Remove-Item $artifacts -Recurse -Force
    }
}

# The documents' check reads, from a Dev-Workflows checkout at the release CLAUDE.md names, the commit that release's tag names, which the workflows pin Dev-Workflows' actions to: the checkout DEV_WORKFLOWS_SOURCE names, or the one the tooling installs for that release.
Start-Step "Preparing Dev-Workflows' checkout"
$devWorkflowsTag = [regex]::Match((Get-Content (Join-Path $root 'CLAUDE.md') -Raw), 'https://github\.com/AlonSoft-net/Dev-Workflows/blob/([^/]+)/').Groups[1].Value
if (-not $devWorkflowsTag) {
    throw "CLAUDE.md links to no release of Dev-Workflows, whose tag the documents' check reads the workflows' pins from."
}

$devWorkflowsCheckout = if ($env:DEV_WORKFLOWS_SOURCE) { [System.IO.Path]::GetFullPath($env:DEV_WORKFLOWS_SOURCE, $PWD.ProviderPath) } else { Join-Path $HOME '.dev-workflows' $devWorkflowsTag }
if (-not (Test-Path -LiteralPath (Join-Path $devWorkflowsCheckout '.git'))) {
    throw "The documents' check reads Dev-Workflows' $devWorkflowsTag from a Git checkout at $devWorkflowsCheckout, and there is none there; clone it with 'git clone --branch $devWorkflowsTag https://github.com/AlonSoft-net/Dev-Workflows.git $devWorkflowsCheckout', or set DEV_WORKFLOWS_SOURCE to a checkout."
}

git -C $devWorkflowsCheckout cat-file -e "refs/tags/$devWorkflowsTag^{commit}" 2>$null
if ($LASTEXITCODE -ne 0) {
    git -C $devWorkflowsCheckout fetch origin "refs/tags/${devWorkflowsTag}:refs/tags/${devWorkflowsTag}"
    if ($LASTEXITCODE -ne 0) {
        throw "Dev-Workflows' checkout at $devWorkflowsCheckout does not have the tag $devWorkflowsTag, and fetching it failed."
    }
}

# The DOMQL checkout the tests read, with the dependencies its sources import installed.
if (-not (Test-Path -LiteralPath (Join-Path $domql 'tests' '_conformance' 'change-sets.json'))) {
    throw "No DOMQL checkout at $domql; clone FormaUI/DOMQL beside this repository as formaui-net.DOMQL, or set DOMQL_SOURCE to one."
}
if (-not (Test-Path -LiteralPath (Join-Path $domql 'node_modules' '@formaui-net' 'nexo'))) {
    Start-Step 'Installing the dependencies of the DOMQL checkout'
    npm ci --prefix $domql --no-audit --no-fund
    if ($LASTEXITCODE -ne 0) {
        throw 'npm ci failed in the DOMQL checkout.'
    }
}

# The documents held to Dev-Workflows' documentation standard, and every link they give, DOMQL's read at the release DOMQL.NET builds against from the same checkout.
Start-Step 'Checking the documents'
& (Join-Path $root 'scripts' 'Test-Documents.ps1')

Start-Step 'Testing the browser module'
if (-not (Test-Path (Join-Path $scripts 'node_modules'))) {
    npm ci --prefix $scripts --no-audit --no-fund
    if ($LASTEXITCODE -ne 0) {
        throw 'npm ci failed.'
    }
}
npm test --prefix $scripts
if ($LASTEXITCODE -ne 0) {
    throw 'The browser module''s tests failed.'
}

# dotnet finds global.json from the working directory up, so the SDK it pins applies from the repository's root.
Push-Location $root
try {
    Start-Step 'Building'
    dotnet build $solution -nologo
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet build failed.'
    }

    Start-Step 'Testing'
    dotnet test --solution $solution --no-build
    if ($LASTEXITCODE -ne 0) {
        throw 'The tests failed.'
    }

    Start-Step 'Checking formatting'
    dotnet format $solution --verify-no-changes
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet format found changes to make; run: dotnet format Forma.DOMQL.NET.slnx'
    }

    if ($Browser) {
        Start-Step 'Checking in a browser'
        $checks = Join-Path $root 'tests' 'Forma.DOMQL.NET.Browser.Tests'
        $install = if ($IsLinux -and $env:CI -eq 'true') { @('install', '--with-deps', 'chromium') } else { @('install', 'chromium') }

        & (Join-Path $checks 'bin' 'Debug' 'net11.0' 'playwright.ps1') @install
        if ($LASTEXITCODE -ne 0) {
            throw 'Installing Chromium failed.'
        }

        dotnet run --project $checks --no-build
        if ($LASTEXITCODE -ne 0) {
            throw 'The browser checks failed.'
        }
    }

    if (-not $Full) {
        Write-StepTime
        return
    }

    Start-Step 'Packing the NuGet package'
    if (Test-Path $artifacts) {
        Remove-Item $artifacts -Recurse -Force
    }

    dotnet pack (Join-Path $root 'src' 'Forma.DOMQL.NET' 'Forma.DOMQL.NET.csproj') -c Release -nologo -o $artifacts -p:ContinuousIntegrationBuild=true
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet pack failed.'
    }
}
finally {
    Pop-Location
}

# The package holds exactly the files its list names.
Start-Step 'Checking the package holds the files its list names'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$package = Get-ChildItem $artifacts -Filter '*.nupkg' | Select-Object -First 1
$expected = Get-Content (Join-Path $root 'scripts' 'packages' 'nuget.files') | Where-Object { $_ -and -not $_.StartsWith('#') }
$archive = [System.IO.Compression.ZipFile]::OpenRead($package.FullName)
try {
    $held = $archive.Entries | Where-Object { $_.FullName -and -not $_.FullName.EndsWith('/') } | ForEach-Object { [Uri]::UnescapeDataString($_.FullName) }
}
finally {
    $archive.Dispose()
}
$absent = $expected | Where-Object { $_ -notin $held }
$extra = $held | Where-Object { $_ -notin $expected }
if ($absent -or $extra) {
    throw "$($package.Name) doesn't hold the files scripts/packages/nuget.files lists. Missing: $($absent -join ', '). Not listed: $($extra -join ', ')."
}
Write-Host "  $($package.Name) holds the $($expected.Count) files its list names"

Write-StepTime
