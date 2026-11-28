#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Fails when agent-facing documentation drifts from the repository.

.DESCRIPTION
    Checks that:
      - every backend module is listed in AGENTS.md and .github/copilot-instructions.md and has docs/modules/<module>.md
      - every skill in .claude/skills has valid frontmatter (name matches folder, description <= 1024 chars)
        and the skills table in AGENTS.md matches the skills on disk
      - every custom agent exists in both .github/agents (*.agent.md) and .claude/agents (*.md) with identical bodies
      - every nested AGENTS.md has a sibling CLAUDE.md that imports it
      - relative Markdown links in agent docs resolve to existing files

    Run locally with: pwsh eng/check-agent-docs.ps1
#>
[CmdletBinding()]
param(
    [string] $Root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
)

$ErrorActionPreference = 'Stop'
$failures = [System.Collections.Generic.List[string]]::new()

function Add-Failure([string] $message) { $failures.Add($message) }

function Get-RelativePath([string] $path) {
    [System.IO.Path]::GetRelativePath($Root, $path).Replace('\', '/')
}

function Split-Frontmatter([string] $content) {
    $match = [regex]::Match($content, '\A\uFEFF?---\r?\n(?<fm>.*?)\r?\n---\r?\n?(?<body>.*)\z', 'Singleline')
    if (-not $match.Success) { return $null }
    return @{ Frontmatter = $match.Groups['fm'].Value; Body = $match.Groups['body'].Value }
}

function Get-FrontmatterValue([string] $frontmatter, [string] $key) {
    $match = [regex]::Match($frontmatter, "(?m)^$key\s*:\s*(?<v>.+)$")
    if (-not $match.Success) { return $null }
    return $match.Groups['v'].Value.Trim().Trim("'", '"')
}

$agentsMdPath = Join-Path $Root 'AGENTS.md'
$agentsMd = Get-Content $agentsMdPath -Raw
$copilotInstructions = Get-Content (Join-Path $Root '.github/copilot-instructions.md') -Raw

# --- Modules -----------------------------------------------------------------------------------
$modulesRoot = Join-Path $Root 'src/Backend/Modules'
$modules = Get-ChildItem $modulesRoot -Directory |
    Where-Object { Get-ChildItem $_.FullName -Recurse -Filter '*.csproj' -File | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } } |
    Select-Object -ExpandProperty Name

foreach ($module in $modules) {
    if ($agentsMd -notmatch "\b$module\b") { Add-Failure "AGENTS.md does not list module '$module'." }
    if ($copilotInstructions -notmatch "\b$module\b") { Add-Failure ".github/copilot-instructions.md does not list module '$module'." }
    $doc = Join-Path $Root "docs/modules/$($module.ToLowerInvariant()).md"
    if (-not (Test-Path $doc)) { Add-Failure "Missing module doc: $(Get-RelativePath $doc)." }
}

# --- Skills ------------------------------------------------------------------------------------
$skillsRoot = Join-Path $Root '.claude/skills'
$skillNames = @()
if (Test-Path $skillsRoot) {
    foreach ($dir in Get-ChildItem $skillsRoot -Directory) {
        $skillFile = Join-Path $dir.FullName 'SKILL.md'
        if (-not (Test-Path $skillFile)) { Add-Failure "Skill folder without SKILL.md: $(Get-RelativePath $dir.FullName)."; continue }
        $parts = Split-Frontmatter (Get-Content $skillFile -Raw)
        if ($null -eq $parts) { Add-Failure "$(Get-RelativePath $skillFile) has no YAML frontmatter."; continue }
        $name = Get-FrontmatterValue $parts.Frontmatter 'name'
        $description = Get-FrontmatterValue $parts.Frontmatter 'description'
        if ($name -ne $dir.Name) { Add-Failure "$(Get-RelativePath $skillFile): name '$name' must equal folder '$($dir.Name)'." }
        if ($name -notmatch '^[a-z0-9]+(-[a-z0-9]+)*$' -or $name.Length -gt 64) { Add-Failure "$(Get-RelativePath $skillFile): invalid skill name '$name'." }
        if ([string]::IsNullOrWhiteSpace($description)) { Add-Failure "$(Get-RelativePath $skillFile): missing description." }
        elseif ($description.Length -gt 1024) { Add-Failure "$(Get-RelativePath $skillFile): description is $($description.Length) chars (max 1024)." }
        $skillNames += $dir.Name
    }
}

$skillsSection = [regex]::Match($agentsMd, '(?ms)^## Skills.*?(?=^## )').Value
$listedSkills = [regex]::Matches($skillsSection, '(?m)^\|\s*`(?<n>[a-z0-9-]+)`\s*\|') | ForEach-Object { $_.Groups['n'].Value }
foreach ($s in $skillNames) { if ($listedSkills -notcontains $s) { Add-Failure "Skill '$s' is not listed in the AGENTS.md Skills table." } }
foreach ($s in $listedSkills) { if ($skillNames -notcontains $s) { Add-Failure "AGENTS.md lists skill '$s' but .claude/skills/$s/SKILL.md does not exist." } }

# --- Custom agents -----------------------------------------------------------------------------
$copilotAgents = @{}
foreach ($f in Get-ChildItem (Join-Path $Root '.github/agents') -Filter '*.agent.md' -File -ErrorAction SilentlyContinue) {
    $copilotAgents[$f.Name -replace '\.agent\.md$', ''] = $f.FullName
}
$claudeAgents = @{}
foreach ($f in Get-ChildItem (Join-Path $Root '.claude/agents') -Filter '*.md' -File -ErrorAction SilentlyContinue) {
    $claudeAgents[$f.BaseName] = $f.FullName
}

foreach ($name in ($copilotAgents.Keys + $claudeAgents.Keys | Sort-Object -Unique)) {
    if (-not $copilotAgents.ContainsKey($name)) { Add-Failure "Agent '$name' is missing .github/agents/$name.agent.md."; continue }
    if (-not $claudeAgents.ContainsKey($name)) { Add-Failure "Agent '$name' is missing .claude/agents/$name.md."; continue }
    $copilot = Split-Frontmatter (Get-Content $copilotAgents[$name] -Raw)
    $claude = Split-Frontmatter (Get-Content $claudeAgents[$name] -Raw)
    if ($null -eq $copilot -or $null -eq $claude) { Add-Failure "Agent '$name' is missing YAML frontmatter."; continue }
    foreach ($pair in @(@($copilot, $copilotAgents[$name]), @($claude, $claudeAgents[$name]))) {
        $fmName = Get-FrontmatterValue $pair[0].Frontmatter 'name'
        if ($fmName -ne $name) { Add-Failure "$(Get-RelativePath $pair[1]): name '$fmName' must equal '$name'." }
        if ([string]::IsNullOrWhiteSpace((Get-FrontmatterValue $pair[0].Frontmatter 'description'))) { Add-Failure "$(Get-RelativePath $pair[1]): missing description." }
    }
    $normalize = { param($s) ($s -replace '\r\n', "`n").Trim() }
    if ((& $normalize $copilot.Body) -ne (& $normalize $claude.Body)) {
        Add-Failure "Agent '$name' bodies differ between .github/agents and .claude/agents (only frontmatter may differ)."
    }
    if ($agentsMd -notmatch "\b$([regex]::Escape($name))\b") { Add-Failure "Agent '$name' is not mentioned in AGENTS.md." }
}

# --- Nested AGENTS.md / CLAUDE.md pairs ---------------------------------------------------------
$nestedAgentsFiles = Get-ChildItem $Root -Recurse -Filter 'AGENTS.md' -File |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj|node_modules|\.git)[\\/]' -and $_.DirectoryName -ne $Root }
foreach ($file in $nestedAgentsFiles) {
    $claudeFile = Join-Path $file.DirectoryName 'CLAUDE.md'
    if (-not (Test-Path $claudeFile) -or (Get-Content $claudeFile -Raw) -notmatch '@AGENTS\.md') {
        Add-Failure "$(Get-RelativePath $file.FullName) needs a sibling CLAUDE.md containing '@AGENTS.md' so Claude Code loads it."
    }
}

# --- Relative links ----------------------------------------------------------------------------
$docFiles = @($agentsMdPath, (Join-Path $Root 'README.md'), (Join-Path $Root '.github/copilot-instructions.md')) +
    ($nestedAgentsFiles | ForEach-Object FullName) +
    (Get-ChildItem (Join-Path $Root 'docs') -Recurse -Filter '*.md' -File -ErrorAction SilentlyContinue | ForEach-Object FullName) +
    (Get-ChildItem $skillsRoot -Recurse -Filter '*.md' -File -ErrorAction SilentlyContinue | ForEach-Object FullName) +
    ($copilotAgents.Values) + ($claudeAgents.Values)

foreach ($docFile in $docFiles | Where-Object { Test-Path $_ } | Sort-Object -Unique) {
    $content = Get-Content $docFile -Raw
    # Ignore fenced code blocks so sample snippets are not treated as links.
    $content = [regex]::Replace($content, '(?ms)^```.*?^```', '')
    foreach ($m in [regex]::Matches($content, '(?<!!)\[[^\]]*\]\((?<t>[^)\s]+)(?:\s+"[^"]*")?\)')) {
        $target = $m.Groups['t'].Value.Trim('<', '>')
        if ($target -match '^(https?:|mailto:|#|vscode:)') { continue }
        $pathPart = ($target -split '#')[0]
        if ([string]::IsNullOrWhiteSpace($pathPart)) { continue }
        $pathPart = [System.Uri]::UnescapeDataString($pathPart)
        if ($pathPart -match '[<>*]') { continue } # placeholders such as docs/modules/<module>.md
        $resolved = Join-Path (Split-Path $docFile -Parent) $pathPart
        if (-not (Test-Path $resolved)) { Add-Failure "$(Get-RelativePath $docFile): broken link '$target'." }
    }
}

if ($failures.Count -gt 0) {
    Write-Host "Agent documentation check failed ($($failures.Count) problem(s)):" -ForegroundColor Red
    $failures | ForEach-Object { Write-Host "  - $_" }
    exit 1
}

Write-Host "Agent documentation check passed: $($modules.Count) modules, $($skillNames.Count) skills, $($copilotAgents.Count) agents, $($nestedAgentsFiles.Count) nested AGENTS.md files." -ForegroundColor Green
