param(
    [string] $Configuration = 'Release',
    [string] $DotNetSdk,
    [ValidatePattern('^\d+\.\d+$')]
    [string] $DotNetSdkVersion,
    [string] $ConsumerTargetFramework = 'net10.0',
    [string] $FrameworkMSBuild,
    [switch] $UseFrameworkMSBuild
)

$ErrorActionPreference = 'Stop'
if ($DotNetSdkVersion) {
    if ($DotNetSdk) {
        throw 'Specify either DotNetSdk or DotNetSdkVersion, not both.'
    }

    $dotnetRoot = Split-Path (Get-Command dotnet -CommandType Application).Source
    $sdkDirectory = Join-Path $dotnetRoot 'sdk'
    $sdk = Get-ChildItem -LiteralPath $sdkDirectory -Directory |
        Where-Object { $_.Name -match "^$([regex]::Escape($DotNetSdkVersion))\.\d+$" } |
        Sort-Object { [version] $_.Name } -Descending |
        Select-Object -First 1
    if (-not $sdk) {
        throw ".NET SDK $DotNetSdkVersion was not found in $sdkDirectory."
    }
    $DotNetSdk = Join-Path $sdk.FullName 'dotnet.dll'
}

if ($UseFrameworkMSBuild) {
    if ($FrameworkMSBuild) {
        throw 'Specify either FrameworkMSBuild or UseFrameworkMSBuild, not both.'
    }

    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (-not (Test-Path -LiteralPath $vswhere)) {
        throw "Visual Studio locator was not found at $vswhere."
    }
    $msbuildPaths = @(& $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\Current\Bin\MSBuild.exe')
    if ($LASTEXITCODE -ne 0 -or $msbuildPaths.Count -ne 1) {
        throw 'MSBuild for .NET Framework was not found.'
    }
    $FrameworkMSBuild = $msbuildPaths[0]
}

$repository = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$project = Join-Path $repository 'src\MSBuild.Yaml\MSBuild.Yaml.csproj'
$directory = Join-Path ([System.IO.Path]::GetTempPath()) "MSBuild.Yaml.PackageTest.$([guid]::NewGuid().ToString('N'))"
$output = Join-Path $directory 'output'
$feed = Join-Path $directory 'feed'
$consumer = Join-Path $directory 'consumer'
$version = "2.0.0-test.$([guid]::NewGuid().ToString('N'))"

# Build nodes must not keep the temporary package assemblies locked.
function Invoke-DotNet {
    if ($DotNetSdk) {
        & dotnet $DotNetSdk @args '-nodeReuse:false'
    }
    else {
        & dotnet @args '-nodeReuse:false'
    }
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($args -join ' ') failed with exit code $LASTEXITCODE."
    }
}

function Invoke-ConsumerMSBuild([string] $projectFile) {
    if ($FrameworkMSBuild) {
        & $FrameworkMSBuild $projectFile @args '-nodeReuse:false'
        if ($LASTEXITCODE -ne 0) {
            throw "MSBuild .NET Framework $($args -join ' ') failed with exit code $LASTEXITCODE."
        }
    }
    else {
        Invoke-DotNet msbuild $projectFile @args
    }
}

function Assert-Equal($actual, $expected, $description) {
    if ($actual -cne $expected) {
        throw "$description. Expected '$expected', got '$actual'."
    }
}

$testError = $null
try {
    New-Item -ItemType Directory -Path $feed, $consumer, (Join-Path $consumer 'nested') -Force | Out-Null

    Invoke-DotNet build $project --configuration $Configuration --no-restore "-p:BaseOutputPath=$output\" "-p:PackageVersion=$version"
    $targetDirectory = Join-Path $output "$Configuration\netstandard2.0"
    Set-Content -Path (Join-Path $targetDirectory 'StaleDependency.dll') -Value 'not a dependency'
    Invoke-DotNet pack $project --configuration $Configuration --no-build --no-restore --output $feed "-p:BaseOutputPath=$output\" "-p:PackageVersion=$version"

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $package = Join-Path $feed "PosInformatique.MSBuild.Yaml.$version.nupkg"
    $archive = [System.IO.Compression.ZipFile]::OpenRead($package)
    try {
        $entries = $archive.Entries.FullName
        foreach ($entry in @(
            'README.md',
            'build/PosInformatique.MSBuild.Yaml.targets',
            'tasks/netstandard2.0/PosInformatique.MSBuild.Yaml.dll',
            'tasks/netstandard2.0/YamlDotNet.dll',
            'tasks/netstandard2.0/System.Text.Json.dll'
        )) {
            if ($entry -notin $entries) {
                throw "Package is missing $entry."
            }
        }

        $nuspecReader = [System.IO.StreamReader]::new($archive.GetEntry('PosInformatique.MSBuild.Yaml.nuspec').Open())
        try {
            [xml] $nuspec = $nuspecReader.ReadToEnd()
            Assert-Equal $nuspec.package.metadata.readme 'README.md' 'Package readme metadata'
        }
        finally {
            $nuspecReader.Dispose()
        }

        if ($entries -match '^lib/|StaleDependency|Microsoft\.Build\.(Framework|Utilities\.Core)\.dll|\.deps\.json$') {
            throw 'Package contains stale, host-provided, build-only, or consumer library files.'
        }
    }
    finally {
        $archive.Dispose()
    }

    $projectFile = Join-Path $consumer 'Consumer.csproj'
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>$ConsumerTargetFramework</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="PosInformatique.MSBuild.Yaml" Version="$version" />
    <YamlToJsonFile Include="nested\compact.yaml" WithIndentation="false" />
    <YamlToJsonFile Include="default.yaml" />
    <YamlToJson Include="not-an-item.yaml" />
    <EmbeddedResource Include="nested\compact.Designer.json" />
  </ItemGroup>
  <Target Name="ConvertExplicit">
    <YamlToJson YamlInputFile="nested\compact.yaml" JsonOutputFile="explicit.json" WithIndentation="false" />
  </Target>
</Project>
"@ | Set-Content -Path $projectFile -Encoding utf8
    Set-Content -Path (Join-Path $consumer 'nested\compact.yaml') -Value 'value: 42'
    Set-Content -Path (Join-Path $consumer 'default.yaml') -Value 'name: test'

    Invoke-DotNet restore $projectFile --source $feed --packages (Join-Path $directory 'packages') '-p:NuGetAudit=false'
    Invoke-ConsumerMSBuild $projectFile '-target:Build' "-property:Configuration=$Configuration" '-verbosity:minimal'
    $compactOutput = Join-Path $consumer 'nested\compact.Designer.json'
    $defaultOutput = Join-Path $consumer 'default.Designer.json'
    if (Test-Path -LiteralPath (Join-Path $consumer "bin\$Configuration\$ConsumerTargetFramework\YamlDotNet.dll")) {
        throw 'Task dependencies were copied into the consumer output.'
    }
    Assert-Equal (Get-Content $compactOutput -Raw) '{"value":42}' 'Unindented item conversion'
    Assert-Equal (Get-Content $defaultOutput -Raw) "{`n  `"name`": `"test`"`n}".Replace("`n", [Environment]::NewLine) 'Default item conversion'

    $compactTime = (Get-Item $compactOutput).LastWriteTimeUtc
    $defaultTime = (Get-Item $defaultOutput).LastWriteTimeUtc
    Invoke-ConsumerMSBuild $projectFile '-target:Build' "-property:Configuration=$Configuration" '-verbosity:minimal'
    Assert-Equal (Get-Item $compactOutput).LastWriteTimeUtc $compactTime 'Unchanged unindented output was regenerated'
    Assert-Equal (Get-Item $defaultOutput).LastWriteTimeUtc $defaultTime 'Unchanged default output was regenerated'

    Start-Sleep -Seconds 1
    Set-Content -Path (Join-Path $consumer 'nested\compact.yaml') -Value 'value: 43'
    Invoke-ConsumerMSBuild $projectFile '-target:Build' "-property:Configuration=$Configuration" '-verbosity:minimal'
    Assert-Equal (Get-Content $compactOutput -Raw) '{"value":43}' 'Changed YAML conversion'
    Assert-Equal (Get-Item $defaultOutput).LastWriteTimeUtc $defaultTime 'Unchanged default output was regenerated after another input changed'

    Push-Location $consumer
    try {
        Invoke-ConsumerMSBuild $projectFile '-target:ConvertExplicit' '-verbosity:minimal'
    }
    finally {
        Pop-Location
    }
    Assert-Equal (Get-Content (Join-Path $consumer 'explicit.json') -Raw) '{"value":43}' 'Explicit task conversion'

    $assemblyPath = Join-Path $consumer "bin\$Configuration\$ConsumerTargetFramework\Consumer.dll"
    $assembly = [System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes($assemblyPath))
    $resource = $assembly.GetManifestResourceStream('Consumer.nested.compact.Designer.json')
    if (-not $resource) {
        throw 'Generated JSON was not embedded in the consumer assembly.'
    }
    try {
        $reader = [System.IO.StreamReader]::new($resource)
        try {
            Assert-Equal ($reader.ReadToEnd()) '{"value":43}' 'Embedded JSON conversion'
        }
        finally {
            $reader.Dispose()
        }
    }
    finally {
        $resource.Dispose()
    }
}
catch {
    $testError = $_
    throw
}
finally {
    try {
        if (Test-Path -LiteralPath $directory) {
            Remove-Item -LiteralPath $directory -Recurse -Force
        }
    }
    catch {
        if ($testError) {
            Write-Warning "Could not remove temporary test files: $_"
        }
        else {
            throw
        }
    }
}
