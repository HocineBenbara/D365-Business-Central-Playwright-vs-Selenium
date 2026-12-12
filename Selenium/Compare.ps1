[CmdletBinding()]
param(
    [string] $Playwright = (Join-Path (Split-Path $PSScriptRoot -Parent) 'Playwright'),
    [ValidateRange(1,20)][int] $Rounds = 3,
    [switch] $SearchOnly
)
$ErrorActionPreference='Stop'
$Playwright=(Resolve-Path $Playwright).Path
$projects=@{Playwright=$Playwright; Selenium=$PSScriptRoot}
$cases=@('TC004_Search_Customer','TC013_Search_Item','TC016_Search_Vendor')
if (-not $SearchOnly) { $cases=@('TC001_Login','TC002_Logout')+$cases }
$filter=($cases | ForEach-Object { "Name=$_" }) -join '|'
$folder=Join-Path $PSScriptRoot ("Test_Results/Comparison/"+(Get-Date -Format 'yyyyMMdd_HHmmss_fff'))
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$settings=@{}
$original=@{}
$rows=@()
try {
    foreach ($name in 'D365_VIDEO','D365_REUSE_AUTH','D365_ALLOW_MUTATION','D365_ALLOW_POSTING') {
        $original[$name]=[Environment]::GetEnvironmentVariable($name)
        [Environment]::SetEnvironmentVariable($name,'false')
    }
    $env:D365_VIDEO='off'
    $files=@($projects.Values | ForEach-Object {Join-Path $_ '.env'} | Where-Object {Test-Path -LiteralPath $_})
    if ($files.Count -eq 1 -or ($files.Count -eq 2 -and
        (Get-FileHash $files[0]).Hash -ne (Get-FileHash $files[1]).Hash)) {
        throw 'Use identical private .env files for both suites or environment variables only.'
    }
    foreach ($engine in 'Playwright','Selenium') {
        $root=$projects[$engine]
        $source=Join-Path $root ($engine.ToLowerInvariant()+'.runsettings')
        [xml]$xml=Get-Content -LiteralPath $source -Raw
        if ($engine -eq 'Playwright') {
            $launch=$xml.RunSettings.Playwright.LaunchOptions
            $launch.SlowMo='0'
            $launch.Headless='false'
            if (!$launch.Channel) { [void]$launch.AppendChild($xml.CreateElement('Channel')) }
            $launch.Channel='chrome'
        } else {
            foreach ($p in $xml.RunSettings.TestRunParameters.Parameter) {
                if ($p.name -eq 'SlowMo') {$p.value='0'}
                if ($p.name -eq 'Headless') {$p.value='false'}
            }
        }
        $settings[$engine]=Join-Path $folder "$engine.runsettings"
        $xml.Save($settings[$engine])
        & dotnet build $root
        if ($LASTEXITCODE) {throw "Build failed for $engine"}
    }
    for ($r=1;$r -le $Rounds;$r++) {
        $sequence=@('Playwright','Selenium')
        if ($r%2 -eq 0) {[array]::Reverse($sequence)}
        foreach ($engine in $sequence) {
            $log="$engine-$r.trx"
            & dotnet test $projects[$engine] --no-build --settings $settings[$engine] --filter $filter --results-directory $folder --logger "trx;LogFileName=$log"
            [xml]$trx=Get-Content (Join-Path $folder $log) -Raw
            foreach ($case in $cases) {
                $found=@($trx.TestRun.Results.UnitTestResult | Where-Object { $_.testName -eq $case })
                $outcome='Missing'
                $duration=$null
                if ($found.Count -eq 1) {
                    $outcome=$found[0].outcome
                    if ($found[0].duration) { $duration=[Math]::Round([TimeSpan]::Parse($found[0].duration).TotalMilliseconds) }
                }
                $rows+=[pscustomobject]@{Round=$r;Engine=$engine;Scenario=$case;Outcome=$outcome;Milliseconds=$duration}
            }
            $rows | Export-Csv (Join-Path $folder 'runs.csv') -Encoding UTF8 -NoTypeInformation
        }
    }
    & (Join-Path $PSScriptRoot 'Summary.ps1') -Folder $folder
    if ($rows.Where({$_.Outcome -ne 'Passed'}).Count) {throw "Some tests did not pass. Review $folder"}
} finally {
    foreach ($name in $original.Keys) {[Environment]::SetEnvironmentVariable($name,$original[$name])}
}
