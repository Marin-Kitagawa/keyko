# Publishes this folder to the Keyko GitHub wiki (https://github.com/Marin-Kitagawa/keyko/wiki).
#
# One-time prerequisite: GitHub only creates the wiki repository after its first page exists.
#   1. Open https://github.com/Marin-Kitagawa/keyko/wiki and click "Create the first page".
#   2. Give it any title (e.g. Home) and click "Save Page".
# Then run this script from anywhere:
#   pwsh -File wiki\publish-wiki.ps1
#
# Authentication: uses your normal git credentials for github.com. If pushing fails,
# run `gh auth setup-git` once (or sign in with Git Credential Manager) and retry.
param(
    [string]$Remote = "https://github.com/Marin-Kitagawa/keyko.wiki.git",
    [string]$Message = "docs: publish Keyko wiki"
)

$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("keyko-wiki-" + [Guid]::NewGuid().ToString("N"))

try {
    git clone $Remote $tmp
    if ($LASTEXITCODE -ne 0) {
        throw "Could not clone $Remote. Make sure the wiki has at least one page (open https://github.com/Marin-Kitagawa/keyko/wiki) and that git can authenticate to GitHub."
    }

    # Mirror this folder into the wiki checkout (keep .git, drop local-only files).
    Get-ChildItem -LiteralPath $tmp -Force | Where-Object { $_.Name -ne ".git" } | Remove-Item -Recurse -Force
    $skip = @("README.md", "publish-wiki.ps1", ".git")
    Get-ChildItem -LiteralPath $here -Force | Where-Object { $skip -notcontains $_.Name } | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination $tmp -Recurse -Force
    }

    git -C $tmp add -A
    git -C $tmp commit -m $Message
    if ($LASTEXITCODE -ne 0) { Write-Host "Nothing changed in the wiki."; return }
    git -C $tmp push
    if ($LASTEXITCODE -ne 0) {
        throw "git push failed. Run 'gh auth setup-git' (or sign in with Git Credential Manager) and retry."
    }
    Write-Host "Published the Keyko wiki: https://github.com/Marin-Kitagawa/keyko/wiki"
}
finally {
    if (Test-Path $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue }
}
