//-----------------------------------------------------------------------
// <copyright file="YamlToJson.cs" company="DiliTrust">
//     Copyright (c) P.O.S Informatique. All rights reserved.
// </copyright>
//-----------------------------------------------------------------------
namespace PosInformatique.MSBuild.Yaml
{
    using System;
    using System.Collections;
    using System.Globalization;
    using System.IO;
    using System.Text.Encodings.Web;
    using System.Text.Json;
    using Microsoft.Build.Framework;
    using YamlDotNet.Core;
    using YamlDotNet.Core.Events;
    using YamlDotNet.Serialization;

    /// <summary>
    /// MSBuild task which convert a YAML file into a JSON file.
    /// </summary>
    public sealed class YamlToJson : Microsoft.Build.Utilities.Task
    {
        /// <summary>
        /// YAML deserializer.
        /// </summary>
        private static readonly IDeserializer yamlDeserializer = new DeserializerBuilder()
            .WithNodeDeserializer(new ScalarNodeDeserializer()).Build();

        /// <summary>
        /// Initializes a new instance of the <see cref="YamlToJson"/> class.
        /// </summary>
        public YamlToJson()
        {
            this.WithIndentation = true;
        }

        /// <summary>
        /// Gets or sets the path of the input YAML file to convert to JSON.
        /// </summary>
        [Required]
        public string YamlInputFile
        {
            get;
            set;
        }

        /// <summary>
        /// Gets or sets the path of the output JSON file to generate.
        /// </summary>
        [Required]
        public string JsonOutputFile
        {
            get;
            set;
        }

        /// <summary>
        /// Gets or sets a value indicating if the output <see cref="JsonOutputFile"/> must be indented.
        /// By default, the <see cref="WithIndentation"/> is defined to <see langword="true"/>.
        /// </summary>
        public bool WithIndentation
        {
            get;
            set;
        }

        /// <inheritdoc />
        public override bool Execute()
        {
            if (!File.Exists(this.YamlInputFile))
            {
                this.Log.LogError(MsBuildYamlResources.NoYamlInputFile, this.YamlInputFile);

                return false;
            }

            if (this.WithIndentation)
            {
                this.Log.LogMessage(MessageImportance.Normal, MsBuildYamlResources.LogConvertingYamlFile, this.YamlInputFile, this.JsonOutputFile, MsBuildYamlResources.WithIndentation);
            }
            else
            {
                this.Log.LogMessage(MessageImportance.Normal, MsBuildYamlResources.LogConvertingYamlFile, this.YamlInputFile, this.JsonOutputFile, MsBuildYamlResources.WithoutIndentation);
            }

            using (var inputReader = new StreamReader(this.YamlInputFile))
            {
                var yamlContent = yamlDeserializer.Deserialize(inputReader);

                using (var output = File.Create(this.JsonOutputFile))
                using (var writer = new Utf8JsonWriter(output, new JsonWriterOptions
                {
                    Indented = this.WithIndentation,
                    NewLine = Environment.NewLine,
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                }))
                {
                    WriteJson(writer, yamlContent);
                }
            }

            return true;
        }

        private static void WriteJson(Utf8JsonWriter writer, object value)
        {
            if (value is IDictionary dictionary)
            {
                writer.WriteStartObject();

                foreach (DictionaryEntry entry in dictionary)
                {
                    writer.WritePropertyName(Convert.ToString(entry.Key, CultureInfo.InvariantCulture));
                    WriteJson(writer, entry.Value);
                }

                writer.WriteEndObject();
            }
            else if (value is IList list)
            {
                writer.WriteStartArray();

                foreach (var item in list)
                {
                    WriteJson(writer, item);
                }

                writer.WriteEndArray();
            }
            else
            {
                JsonSerializer.Serialize(writer, value, value?.GetType() ?? typeof(object));
            }
        }

        /// <summary>
        /// Implementation of the <see cref="INodeDeserializer"/> which allows to
        /// parse the scalar values:
        /// - Boolean
        /// - Integer
        /// - Decimal
        /// - Empty values to null
        /// </summary>
        private sealed class ScalarNodeDeserializer : INodeDeserializer
        {
            /// <summary>
            /// <see cref="YamlDotNet.Serialization.NodeDeserializers.ScalarNodeDeserializer"/> used to retrieve
            /// the default behavior for the not supported scalar values.
            /// </summary>
            private static readonly INodeDeserializer defaultNodeDeserializer = new YamlDotNet.Serialization.NodeDeserializers.ScalarNodeDeserializer();

            /// <inheritdoc />
            public bool Deserialize(IParser reader, Type expectedType, Func<IParser, Type, object> nestedObjectDeserializer, out object value)
            {
                if (reader.Accept(out Scalar scalar))
                {
                    if (string.IsNullOrEmpty(scalar.Value))
                    {
                        value = null;
                        reader.MoveNext();

                        return true;
                    }
                    else if (scalar.IsQuotedImplicit)
                    {
                        value = scalar.Value;
                        reader.MoveNext();

                        return true;
                    }
                    else if (bool.TryParse(scalar.Value, out bool booleanValue))
                    {
                        value = booleanValue;
                        reader.MoveNext();

                        return true;
                    }
                    else if (int.TryParse(scalar.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out int integerValue))
                    {
                        value = integerValue;
                        reader.MoveNext();

                        return true;
                    }
                    else if (decimal.TryParse(scalar.Value, NumberStyles.Any, CultureInfo.InvariantCulture , out decimal decimalValue))
                    {
                        value = decimalValue;
                        reader.MoveNext();

                        return true;
                    }
                }

                return defaultNodeDeserializer.Deserialize(reader, expectedType, nestedObjectDeserializer, out value);
            }
        }
    }
}
