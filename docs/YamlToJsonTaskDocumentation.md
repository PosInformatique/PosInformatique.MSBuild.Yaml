# YamlToJson task

Converts a YAML file to JSON. The task requires MSBuild running on .NET 8 or
later, or .NET Framework 4.6.2 or later.

## Parameters

| Parameter | Type | Description |
|-----------|------|-------------|
| `YamlInputFile` | `String` | Required. Path to the input YAML file. |
| `JsonOutputFile` | `String` | Required. Path to the output JSON file. |
| `WithIndentation` | `Boolean` | Optional. Whether to indent the JSON output. Defaults to `true`. |

## Example

After installing the NuGet package, add a target to your project file:

```xml
<Target Name="ConvertToJson">
  <YamlToJson YamlInputFile="Api.yaml" JsonOutputFile="Api.json" WithIndentation="false" />
</Target>
```

Invoke the target explicitly, or attach it to your build as appropriate. It
converts `Api.yaml` to `Api.json` without indentation.

For automatic conversion before compilation, see
[Generate JSON during a build](../README.md#generate-json-during-a-build).
