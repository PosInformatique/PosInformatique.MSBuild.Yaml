using System;
using System.IO;
using FluentAssertions;
using Microsoft.Build.Framework;
using Moq;
using Xunit;

namespace PosInformatique.MSBuild.Yaml.UnitTests
{
    public class YamlToJsonTest
    {
        [Fact]
        public void Constructor()
        {
            var task = new YamlToJson();

            task.WithIndentation.Should().BeTrue();
        }

        [Fact]
        public void YamlInputFile_ValueChanged()
        {
            var task = new YamlToJson();

            task.YamlInputFile = "The yaml file";
            task.YamlInputFile.Should().Be("The yaml file");
        }

        [Fact]
        public void JsonOutputFile_ValueChanged()
        {
            var task = new YamlToJson();

            task.JsonOutputFile = "The JSON file";
            task.JsonOutputFile.Should().Be("The JSON file");
        }

        [Fact]
        public void Execute_WithIndentation()
        {
            if (Directory.Exists(@"sub\folder\"))
            {
                Directory.Delete(@"sub\folder\", true);
            }

            Directory.CreateDirectory(@"sub\folder\");

            var yaml = @"
object:
- value: 'v1'
- booleanValue: false
- decimalValue: 11.22
- stringValue: ""Blabla""
- stringValue2: 'Blabla'
- stringValueWithInteger: '12345'
- stringValueWithDecimal: '12.34'
- nullValue: 
- innerObject:
    innerIntValue: 1234
";

            File.WriteAllText(@"sub\folder\yaml.yaml", yaml);

            var buildEngine = new Mock<IBuildEngine>(MockBehavior.Strict);
            buildEngine.Setup(b => b.ProjectFileOfTaskNode)
                .Returns("The project file");
            buildEngine.Setup(b => b.LogMessageEvent(It.IsAny<BuildMessageEventArgs>()))
                .Callback((BuildMessageEventArgs args) =>
                {
                    args.Message.Should().Be("Converting the YAML file \"sub\\folder\\yaml.yaml\" to the \"sub\\folder\\json.json\" JSON file (with indentation).");
                });

            var task = new YamlToJson()
            {
                BuildEngine = buildEngine.Object,
                YamlInputFile = @"sub\folder\yaml.yaml",
                JsonOutputFile = @"sub\folder\json.json",
                WithIndentation = true
            };

            var result = task.Execute();

            result.Should().BeTrue();

            var json = File.ReadAllText(@"sub\folder\json.json");

            json.Should().Be(@"{
  ""object"": [
    {
      ""value"": ""v1""
    },
    {
      ""booleanValue"": false
    },
    {
      ""decimalValue"": 11.22
    },
    {
      ""stringValue"": ""Blabla""
    },
    {
      ""stringValue2"": ""Blabla""
    },
    {
      ""stringValueWithInteger"": ""12345""
    },
    {
      ""stringValueWithDecimal"": ""12.34""
    },
    {
      ""nullValue"": null
    },
    {
      ""innerObject"": {
        ""innerIntValue"": 1234
      }
    }
  ]
}");

            buildEngine.Verify(b => b.LogMessageEvent(It.IsAny<BuildMessageEventArgs>()));
        }

        [Fact]
        public void Execute_WithNoIndentation()
        {
            if (Directory.Exists(@"sub\folder\"))
            {
                Directory.Delete(@"sub\folder\", true);
            }

            Directory.CreateDirectory(@"sub\folder\");

            var yaml = @"
object:
- value: 'v1'
- booleanValue: false
- decimalValue: 11.22
- stringValue: ""Blabla""
- stringValue2: 'Blabla'
- stringValueWithInteger: '12345'
- stringValueWithDecimal: '12.34'
- nullValue: 
- innerObject:
    innerIntValue: 1234
";

            File.WriteAllText(@"sub\folder\yaml.yaml", yaml);

            var buildEngine = new Mock<IBuildEngine>(MockBehavior.Strict);
            buildEngine.Setup(b => b.ProjectFileOfTaskNode)
                .Returns("The project file");
            buildEngine.Setup(b => b.LogMessageEvent(It.IsAny<BuildMessageEventArgs>()))
                .Callback((BuildMessageEventArgs args) =>
                {
                    args.Message.Should().Be("Converting the YAML file \"sub\\folder\\yaml.yaml\" to the \"sub\\folder\\json.json\" JSON file (without indentation).");
                });

            var task = new YamlToJson()
            {
                BuildEngine = buildEngine.Object,
                YamlInputFile = @"sub\folder\yaml.yaml",
                JsonOutputFile = @"sub\folder\json.json",
                WithIndentation = false
            };

            var result = task.Execute();

            result.Should().BeTrue();

            var json = File.ReadAllText(@"sub\folder\json.json");

            json.Should().Be(@"{""object"":[{""value"":""v1""},{""booleanValue"":false},{""decimalValue"":11.22},{""stringValue"":""Blabla""},{""stringValue2"":""Blabla""},{""stringValueWithInteger"":""12345""},{""stringValueWithDecimal"":""12.34""},{""nullValue"":null},{""innerObject"":{""innerIntValue"":1234}}]}");
           
            buildEngine.Verify(b => b.LogMessageEvent(It.IsAny<BuildMessageEventArgs>()));
        }

        [Theory]
        [InlineData("123: value\ntrue: yes\n12.5: decimal\n", "{\"123\":\"value\",\"True\":\"yes\",\"12.5\":\"decimal\"}")]
        [InlineData("- '123'\n- 123\n- 12.5\n- false\n- null\n- \n", "[\"123\",123,12.5,false,\"null\",null]")]
        [InlineData("message: 'Café <test> & \"quote\"'\n", "{\"message\":\"Café <test> & \\\"quote\\\"\"}")]
        [InlineData("hello", "\"hello\"")]
        public void Execute_WithDifferentYamlValues(string yaml, string expectedJson)
        {
            var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(directory);

            try
            {
                var inputFile = Path.Combine(directory, "input.yaml");
                var outputFile = Path.Combine(directory, "output.json");
                File.WriteAllText(inputFile, yaml);

                var task = new YamlToJson
                {
                    BuildEngine = new Mock<IBuildEngine>().Object,
                    YamlInputFile = inputFile,
                    JsonOutputFile = outputFile,
                    WithIndentation = false,
                };

                task.Execute().Should().BeTrue();
                File.ReadAllText(outputFile).Should().Be(expectedJson);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Fact]
        public void Execute_WithNotExistingFile()
        {
            var buildEngine = new Mock<IBuildEngine>(MockBehavior.Strict);
            buildEngine.Setup(b => b.ProjectFileOfTaskNode)
                .Returns("The project file");
            buildEngine.Setup(b => b.LineNumberOfTaskNode)
                .Returns(1234);
            buildEngine.Setup(b => b.ColumnNumberOfTaskNode)
                .Returns(5678);
            buildEngine.Setup(b => b.LogErrorEvent(It.IsAny<BuildErrorEventArgs>()))
                .Callback((BuildErrorEventArgs args) =>
                {
                    args.Message.Should().Be("The \"not_existing_file.yaml\" YAML input file does not exist.");
                });

            var task = new YamlToJson()
            {
                BuildEngine = buildEngine.Object,
                YamlInputFile = @"not_existing_file.yaml"
            };

            var result = task.Execute();

            result.Should().BeFalse();

            buildEngine.Verify(b => b.LogErrorEvent(It.IsAny<BuildErrorEventArgs>()));
        }
    }
}
