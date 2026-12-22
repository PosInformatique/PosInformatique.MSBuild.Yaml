# PosInformatique.MSBuild.Yaml

PosInformatique.MSBuild.Yaml is an MSBuild extension that converts YAML files
to JSON. Use it to maintain a human-friendly YAML file while generating JSON
for your application, for example an OpenAPI specification consumed by
[Swashbuckle](https://github.com/domaindrivendev/Swashbuckle.AspNetCore).

## Requirements

MSBuild running on .NET 8 or later, or .NET Framework 4.6.2 or later.

## Installation

Install the [NuGet package](https://www.nuget.org/packages/PosInformatique.MSBuild.Yaml/)
in your project. For example, use the Visual Studio Package Manager Console:

```powershell
Install-Package PosInformatique.MSBuild.Yaml
```

## Generate JSON during a build

Add a `YamlToJsonFile` item to your project file for each YAML file to convert:

```xml
<ItemGroup>
  <YamlToJsonFile Include="API.yaml" WithIndentation="false" />
</ItemGroup>
```

The build generates `API.Designer.json` alongside `API.yaml`. The generated
file is updated when the YAML file changes or when the JSON file is missing.
Visual Studio also detects these changes when deciding whether the project
needs to be built.

JSON output is indented by default. Set `WithIndentation` to `false` as shown
above to disable indentation.

![Generated JSON file nested under its YAML source in Visual Studio](./docs/designer-files-example.png)

To include the generated JSON as an embedded resource, add it to the project:

```xml
<ItemGroup>
  <EmbeddedResource Include="API.Designer.json" />
</ItemGroup>
```

You can also configure the generated file's build action and output-copy
behavior in Visual Studio or in the project file.

## Use the MSBuild task directly

For more control over the output path or when conversion runs, call the
`YamlToJson` task in a custom target:

```xml
<Target Name="ConvertToJson">
  <YamlToJson YamlInputFile="Api.yaml" JsonOutputFile="Api.json" />
</Target>
```

Invoke the target explicitly, or attach it to your build as appropriate.
See the [task reference](./docs/YamlToJsonTaskDocumentation.md)
for its parameters.

## Contributions

Contributions and documentation improvements are welcome.
