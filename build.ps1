# Baut "INU Live.exe" mit dem Compiler, den Windows mitbringt. Mit -Test werden die Tests gebaut und gestartet,
# mit -Test -Icon wird das Programmsymbol src\app.ico neu gezeichnet.
param([switch]$Test, [switch]$Icon, [string]$Out = $PSScriptRoot)
$fw = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs = @("$fw\WPF\PresentationFramework.dll", "$fw\WPF\PresentationCore.dll", "$fw\WPF\WindowsBase.dll", "$fw\System.Xaml.dll",
    "$fw\System.Net.Http.dll", "$fw\System.Web.Extensions.dll", "$fw\System.Security.dll", "$fw\System.Windows.Forms.dll", "$fw\System.Drawing.dll") | ForEach-Object { "/r:$_" }
$src = Get-ChildItem "$PSScriptRoot\src\*.cs" | ForEach-Object FullName
$common = @('/nologo', '/codepage:65001', '/optimize+', '/warnaserror+') + $refs
if ($Test) {
    $src = @($src | Where-Object { $_ -notlike '*Program.cs' }) + "$PSScriptRoot\tests\Tests.cs"
    & "$fw\csc.exe" $common /target:exe "/out:$Out\LiveTests.exe" $src
    if ($LASTEXITCODE -eq 0) { & "$Out\LiveTests.exe" $Out $(if ($Icon) { "$PSScriptRoot\src\app.ico" }) }
} else {
    & "$fw\csc.exe" $common /target:winexe "/win32icon:$PSScriptRoot\src\app.ico" "/out:$Out\INU Live.exe" $src
}
exit $LASTEXITCODE
