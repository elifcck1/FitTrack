param(
    [string] $BuildDirectory = (Join-Path $PSScriptRoot '..\bin\Debug')
)

$ErrorActionPreference = 'Stop'
$build = (Resolve-Path $BuildDirectory).Path
[void][Reflection.Assembly]::LoadFrom((Join-Path $build 'FitTrack.Core.dll'))
$app = [Reflection.Assembly]::LoadFrom((Join-Path $build 'FitTrack.exe'))
$inputType = $app.GetType('FitTrack.Forms.MemberInput', $true)
$normalize = $inputType.GetMethod('TryNormalizePhone')
$cases = @(
    @{ Input = '0532 123 45 67'; Expected = '5321234567' },
    @{ Input = '+90 532 123 45 67'; Expected = '5321234567' },
    @{ Input = '5321234567'; Expected = '5321234567' },
    @{ Input = '42'; Expected = $null },
    @{ Input = 'abc'; Expected = $null },
    @{ Input = '02121234567'; Expected = $null }
)
foreach ($case in $cases) {
    $arguments = @($case.Input, $null)
    $valid = $normalize.Invoke($null, $arguments)
    if ($valid -ne ($null -ne $case.Expected) -or $arguments[1] -ne $case.Expected) {
        throw "Unexpected normalization result for '$($case.Input)'."
    }
    Write-Output "PASS phone: $($case.Input)"
}

foreach ($formName in @('FitTrack.Forms.MemberForm', 'FitTrack.Forms.PackageForm')) {
    $type = $app.GetType($formName, $true)
    $form = [Activator]::CreateInstance($type, $true)
    try {
        if (-not $form.Text -or $form.Controls.Count -eq 0) {
            throw "Form layout was not created: $formName"
        }
        Write-Output "PASS form construction: $formName"
    }
    finally { $form.Dispose() }
}

$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$base = $app.GetType('FitTrack.Forms.CrudForm', $true)
$bind = $base.GetMethod('Bind', $flags)
$select = $base.GetMethod('SelectRow', $flags)
$newEntry = $base.GetMethod('NewEntry', $flags)
$selectedId = $base.GetField('SelectedId', $flags)

$packageTable = New-Object System.Data.DataTable
[void]$packageTable.Columns.Add('PackageID', [int])
[void]$packageTable.Columns.Add('PackageName', [string])
[void]$packageTable.Columns.Add('DurationDays', [int])
[void]$packageTable.Columns.Add('Price', [decimal])
[void]$packageTable.Rows.Add(7, 'Test Monthly', 30, [decimal]100)

$memberTable = New-Object System.Data.DataTable
[void]$memberTable.Columns.Add('MemberID', [int])
[void]$memberTable.Columns.Add('FullName', [string])
[void]$memberTable.Columns.Add('PhoneNumber', [string])
[void]$memberTable.Columns.Add('PackageID', [int])
[void]$memberTable.Columns.Add('PackageName', [string])
[void]$memberTable.Columns.Add('StartDate', [datetime])
[void]$memberTable.Columns.Add('EndDate', [datetime])
[void]$memberTable.Columns.Add('IsActive', [bool])
[void]$memberTable.Rows.Add(12, 'Test Member', '5321234567', 7, 'Test Monthly', [datetime]::Today, [datetime]::Today.AddDays(30), $true)

foreach ($fixture in @(
    @{ Type = 'FitTrack.Forms.MemberForm'; Table = $memberTable; IdColumn = 'MemberID'; Id = 12 },
    @{ Type = 'FitTrack.Forms.PackageForm'; Table = $packageTable; IdColumn = 'PackageID'; Id = 7 }
)) {
    $type = $app.GetType($fixture.Type, $true)
    $form = [Activator]::CreateInstance($type, $true)
    try {
        if ($fixture.IdColumn -eq 'MemberID') {
            $packageField = $type.GetField('package', $flags)
            $combo = $packageField.GetValue($form)
            $combo.DisplayMember = 'PackageName'
            $combo.ValueMember = 'PackageID'
            $combo.DataSource = $packageTable
        }
        $invokeArgs = New-Object object[] 2
        $invokeArgs[0] = $fixture.Table.PSObject.BaseObject
        $invokeArgs[1] = [string]$fixture.IdColumn
        [void]$bind.Invoke($form, $invokeArgs)
        [void]$select.Invoke($form, @(0))
        if ($selectedId.GetValue($form) -ne $fixture.Id) { throw "Selection failed: $($fixture.Type)" }
        [void]$newEntry.Invoke($form, @())
        if ($null -ne $selectedId.GetValue($form)) { throw "New entry reset failed: $($fixture.Type)" }
        Write-Output "PASS binding and new-entry reset: $($fixture.Type)"
    }
    finally { $form.Dispose() }
}
Write-Output 'Database operations were not exercised by this smoke test.'
