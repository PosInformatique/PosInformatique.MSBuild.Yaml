# PosInformatique.MSBuild.Yaml
PosInformatique.MSBuild.Yaml is a MSBuild extension that converts YAML files into a JSON during the compilation of a Visual Studio project (C#, VB. NET, ...).

This extension is very useful when you want to use YAML format for user friendly
specifications, but you need to provides a JSON format into your assemblies.

For example you can use this extension for the following scenario:
- You can specify a Web API specification using
[Swagger](https://swagger.io/)/[Open API](https://www.openapis.org/) specifications
with a YAML file and you can integrate the JSON file generated into assembly
which can be reused an exposed by [Swashbuckle](https://github.com/domaindrivendev/Swashbuckle.AspNetCore)

## Setting up

[PosInformatique.MSBuild.Yaml](https://github.com/PosInformatique/PosInformatique.MSBuild.Yaml)
provides an MSBuild task called `YamlToJson`. This task can be used with two ways:
- Call the `YamlToJson` MSBuild task explicitly.
- Declare YAML file to convert automatically before each compilation.

The [PosInformatique.MSBuild.Yaml](https://www.nuget.org/packages/PosInformatique.MSBuild.Yaml/)
is available directly on the [NuGet](https://www.nuget.org/) official website.

### Call the `YamlToJson` MSBuild task explicitly.

To use the `YamlToJson` MSBuild task:

- Install the [PosInformatique.MSBuild.Yaml](https://www.nuget.org/packages/PosInformatique.MSBuild.Yaml/)
package using the following command line in the Visual Studio Package Manager console:
```powershell
Install-Package PosInformatique.MSBuild.Yaml
```

- Calls the `YamlToJson` tasks in your `.xxproj` file using MSBuild syntax:
````xml 
<Project>
  <Target Name="ConvertToJson">
    <YamlToJson YamlInputFile="Api.yaml" JsonOutputFile="Api.json" />
  </Target>
</Project>
````
The previous example will converts the YAML content of the `Api.yaml` file into
JSON format to the `Api.json` file.

### Declare YAML file to convert automatically before each compilation.

This method automatically converts declared YAML files before compilation
of a `.xxproj` file. Each input generates a `.Designer.json` file.

![Designer Files Example](https://raw.githubusercontent.com/PosInformatique/PosInformatique.MSBuild.Yaml/releases/v2.0.0/docs/designer-files-example.png)

To declare YAML files to generate automatically before compilation:

- Install the [PosInformatique.MSBuild.Yaml](https://www.nuget.org/packages/PosInformatique.MSBuild.Yaml/)
package using the following command line in the Visual Studio Package Manager console:
```powershell
Install-Package PosInformatique.MSBuild.Yaml
```

- Updates the `.xxproj` file by declaring the YAML files in the `<YamlToJsonFile>`
inside an `<ItemGroup>` element.

```xml
<Project>
  <ItemGroup>
    <YamlToJsonFile Include="API.yaml" WithIndentation="false" />
  </ItemGroup>
</Project>
```

In the previous example, the `API.yaml` file will be convert into
`API.Designer.json` JSON file with indentation disabled.
The generated file is updated when its YAML input changes or when it is missing.
Visual Studio also detects these changes when deciding whether the project needs
to be built.

The `WithIndentation` attribute allow to indent or not the output JSON file. If
this option is not specified, the indentation is enabled (it is mean by default
the option `WithIndentation` is defined to `true`).

**REMARKS**: It is possible to changes the behavior of the `.Designer.json` file
to be embedded as resource or copy the file into the output folder of the project.
Defines the behavior as usual using the `Properties` window inside Visual Studio
or by customized manually the `.xxproj`.

For example to include the JSON file generated as embedded resources of the assembly
compiled, use the following code:
```xml 
<ItemGroup>
  <EmbeddedResource Include="API.Designer.json" />
</ItemGroup>
```

## YamlToJson MSBuild task documentation

The full documentation of the MSBuild task documentation is specified
in the [YamlToJson task](https://github.com/PosInformatique/PosInformatique.MSBuild.Yaml/blob/releases/v2.0.0/docs/YamlToJsonTaskDocumentation.md) page.

## Running tests

With the .NET 10 SDK or later, the .NET 8 runtime and .NET Framework 4.7.2
or later installed on Windows, run the tests using Microsoft Testing Platform:

```powershell
dotnet test --solution PosInformatique.MSBuild.Yaml.slnx --report-trx --coverage --coverage-output-format cobertura
```

To verify the generated NuGet package in isolated consumer projects, first restore
the solution, then run the following commands. These require the .NET 8 and .NET 10
SDKs and MSBuild for .NET Framework.

```powershell
.\tests\MSBuild.Yaml.IntegrationTests\Test-Package.ps1 -DotNetSdkVersion '8.0' -ConsumerTargetFramework net8.0
.\tests\MSBuild.Yaml.IntegrationTests\Test-Package.ps1 -DotNetSdkVersion '10.0' -ConsumerTargetFramework net10.0
.\tests\MSBuild.Yaml.IntegrationTests\Test-Package.ps1 -DotNetSdkVersion '10.0' -ConsumerTargetFramework net472 -UseFrameworkMSBuild
```

## Publishing

Run the GitHub Actions **Release** workflow with a version prefix and optional
suffix. It builds and publishes the package to nuget.org using trusted publishing.
Tests run separately in the CI workflow.
Configure a nuget.org trusted publisher for the release workflow and set the
repository secret `NUGET_USER` to the NuGet account name.

## Contributions
Do not hesitate to clone my code and submit some changes...
It is a open source project, so everyone is welcome to improve this library...

By the way, I am french...
So maybe you will remarks that my english is not really fluent...
So do not hesitate to fix my resources strings or my documentation... Merci !

## Thanks
I want to thank the [DiliTrust](https://www.dilitrust.com/) company to test
and gave me their feedback of this library for their
Swagger Web API and Kubernetes usage.