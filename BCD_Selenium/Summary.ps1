param([Parameter(Mandatory=$true)][string]$Folder)
$ErrorActionPreference='Stop'
$rows=Import-Csv (Join-Path $Folder 'runs.csv')
function Get-MedianMs($values) {
    $v=@($values | ForEach-Object {[double]$_} | Sort-Object)
    if (!$v.Count) {return $null}
    ($v[[int][Math]::Floor(($v.Count-1)/2)]+$v[[int][Math]::Floor($v.Count/2)])/2
}
$summary=foreach ($group in ($rows | Group-Object Scenario)) {
    $pw=@($group.Group | Where-Object Engine -eq 'Playwright')
    $se=@($group.Group | Where-Object Engine -eq 'Selenium')
    $pairs=@($group.Group | Group-Object Round | Where-Object {
        $_.Count -eq 2 -and ($_.Group.Engine -contains 'Playwright') -and ($_.Group.Engine -contains 'Selenium') -and
        @($_.Group | Where-Object { $_.Outcome -eq 'Passed' -and $_.Milliseconds -ne '' }).Count -eq 2
    } | ForEach-Object {$_.Group})
    [pscustomobject]@{
        Scenario=$group.Name
        PW_Passed=@($pw | Where-Object Outcome -eq 'Passed').Count
        PW_Total=$pw.Count
        SE_Passed=@($se | Where-Object Outcome -eq 'Passed').Count
        SE_Total=$se.Count
        Pairs=$pairs.Count/2
        PW_MedianMs=Get-MedianMs ($pairs | Where-Object Engine -eq 'Playwright' | ForEach-Object Milliseconds)
        SE_MedianMs=Get-MedianMs ($pairs | Where-Object Engine -eq 'Selenium' | ForEach-Object Milliseconds)
    }
}
$summary | Export-Csv (Join-Path $Folder 'summary.csv') -NoTypeInformation -Encoding UTF8
$summary | Format-Table -AutoSize
Write-Host $Folder
