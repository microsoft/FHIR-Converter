// -------------------------------------------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DotLiquid.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Health.Fhir.Liquid.Converter.Exceptions;
using Microsoft.Health.Fhir.Liquid.Converter.Models;
using Microsoft.Health.Fhir.Liquid.Converter.Models.Json;
using Microsoft.Health.Fhir.Liquid.Converter.Utilities;
using Newtonsoft.Json;
using Newtonsoft.Json.Bson;
using NJsonSchema;
using NSubstitute;
using Xunit;

namespace Microsoft.Health.Fhir.Liquid.Converter.UnitTests.Utilities
{
    public class TemplateUtilityTests
    {
        [Fact]
        public void GivenValidHl7v2TemplateContents_WhenParseTemplates_CorrectResultShouldBeReturned()
        {
            var templates = new Dictionary<string, string>
            {
                { "ADT_A01.liquid", "a" },
                { "Resource/_Patient.liquid", "b" },
                { @"Resource\_Encounter.liquid", "c" },
                { "CodeSystem/CodeSystem.json", @"{""mapping"": {""a"": {""b"": {""c"": ""d""}}}}" },
            };
            var parsedTemplates = TemplateUtility.ParseTemplates(templates);
            Assert.Equal("a", parsedTemplates["ADT_A01"].Render());
            Assert.Equal("b", parsedTemplates["Resource/Patient"].Render());
            Assert.Equal("c", parsedTemplates["Resource/Encounter"].Render());

            var codeMapping = (CodeMapping)parsedTemplates["CodeSystem/CodeSystem"].Root.NodeList.First();
            Assert.Equal("d", codeMapping.Mapping["a"]["b"]["c"]);

            templates["Resource/_Patient.liquid"] = null;
            templates["CodeSystem/CodeSystem.json"] = null;
            parsedTemplates = TemplateUtility.ParseTemplates(templates);
            Assert.Null(parsedTemplates["Resource/Patient"]);
            Assert.Null(parsedTemplates["CodeSystem/CodeSystem"]);
        }

        [Fact]
        public void GivenValidCcdaTemplateContents_WhenParseTemplates_CorrectResultShouldBeReturned()
        {
            var templates = new Dictionary<string, string>
            {
                { "CCD.liquid", "a" },
                { "Resource/_Patient.liquid", "b" },
                { @"Resource\_Encounter.liquid", "c" },
                { "ValueSet/ValueSet.json", @"{""mapping"": {""a"": {""b"": {""c"": ""d""}}}}" },
            };
            var parsedTemplates = TemplateUtility.ParseTemplates(templates);

            Assert.Equal("a", parsedTemplates["CCD"].Render());
            Assert.Equal("b", parsedTemplates["Resource/Patient"].Render());
            Assert.Equal("c", parsedTemplates["Resource/Encounter"].Render());

            var codeMapping = (CodeMapping)parsedTemplates["ValueSet/ValueSet"].Root.NodeList.First();
            Assert.Equal("d", codeMapping.Mapping["a"]["b"]["c"]);

            templates["Resource/_Patient.liquid"] = null;
            templates["ValueSet/ValueSet.json"] = null;
            parsedTemplates = TemplateUtility.ParseTemplates(templates);
            Assert.Null(parsedTemplates["Resource/Patient"]);
            Assert.Null(parsedTemplates["ValueSet/ValueSet"]);
        }

        [Fact]
        public void GivenInvalidHl7v2TemplateContents_WhenParseTemplates_ExceptionsShouldBeThrown()
        {
            // Invalid DotLiquid template
            var templates = new Dictionary<string, string> { { "ADT_A01.liquid", "{{" } };
            var exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.TemplateSyntaxError, exception.FhirConverterErrorCode);
            Assert.True(exception.InnerException is SyntaxException);

            // Invalid JSON
            templates = new Dictionary<string, string> { { "CodeSystem/CodeSystem.json", @"{""a""" } };
            exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.InvalidCodeMapping, exception.FhirConverterErrorCode);
            Assert.True(exception.InnerException is JsonException);

            // Null CodeSystemMapping
            templates = new Dictionary<string, string> { { "CodeSystem/CodeSystem.json", string.Empty } };
            exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.InvalidCodeMapping, exception.FhirConverterErrorCode);

            // Null CodeSystemMapping.Mapping
            templates = new Dictionary<string, string> { { "CodeSystem/CodeSystem.json", @"{""a"": ""b""}" } };
            exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.InvalidCodeMapping, exception.FhirConverterErrorCode);
        }

        [Fact]
        public void GivenInvalidCcdaTemplateContents_WhenParseTemplates_ExceptionsShouldBeThrown()
        {
            // Invalid DotLiquid template
            var templates = new Dictionary<string, string> { { "CCD.liquid", "{{" } };
            var exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.TemplateSyntaxError, exception.FhirConverterErrorCode);
            Assert.True(exception.InnerException is SyntaxException);

            // Invalid JSON
            templates = new Dictionary<string, string> { { "ValueSet/ValueSet.json", @"{""a""" } };
            exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.InvalidCodeMapping, exception.FhirConverterErrorCode);
            Assert.True(exception.InnerException is JsonException);

            // Null ValueSetMapping
            templates = new Dictionary<string, string> { { "ValueSet/ValueSet.json", string.Empty } };
            exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.InvalidCodeMapping, exception.FhirConverterErrorCode);

            // Null ValueSetMapping.Mapping
            templates = new Dictionary<string, string> { { "ValueSet/ValueSet.json", @"{""a"": ""b""}" } };
            exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.InvalidCodeMapping, exception.FhirConverterErrorCode);
        }

        [Fact]
        public void GivenInvalidJsonSchemaTemplateContents_WhenParseTemplates_ExceptionsShouldBeThrown()
        {
            // Invalid schema content
            var templates = new Dictionary<string, string> { { "InvalidSchema.schema.json", @"{""type"": ""InvalidType"" }" } };
            var exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.InvalidJsonSchema, exception.FhirConverterErrorCode);

            // Invalid JSON
            templates = new Dictionary<string, string> { { "InvalidSchema.schema.json", @"{""a""" } };
            exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.InvalidJsonSchema, exception.FhirConverterErrorCode);

            // Null or empty schema
            templates = new Dictionary<string, string> { { "InvalidSchema.schema.json", string.Empty } };
            exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));

            templates = new Dictionary<string, string> { { "InvalidSchema.schema.json", null } };
            exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
        }

        [Theory]
        [InlineData(@"{""type"": ""object"", ""properties"": {""x"": {""$ref"": ""http://169.254.169.254/latest/meta-data/""}}}")]
        [InlineData(@"{""type"": ""object"", ""properties"": {""x"": {""$ref"": ""https://example.com/schema.json""}}}")]
        [InlineData(@"{""type"": ""object"", ""properties"": {""x"": {""$ref"": ""file:///etc/passwd""}}}")]
        [InlineData(@"{""type"": ""object"", ""properties"": {""x"": {""$ref"": ""external.json#/definitions/x""}}}")]
        public void GivenJsonSchemaTemplateWithExternalReference_WhenParseTemplates_ExceptionShouldBeThrown(string schemaContent)
        {
            // External ($ref to file or URL) references must be rejected to prevent server-side request forgery (SSRF).
            var templates = new Dictionary<string, string> { { "ExternalRef.schema.json", schemaContent } };
            var exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.InvalidJsonSchema, exception.FhirConverterErrorCode);
        }

        [Fact]
        public void GivenJsonSchemaTemplateWithInDocumentReference_WhenParseTemplates_CorrectResultShouldBeReturned()
        {
            // In-document references (resolved entirely within the schema) must continue to work.
            var schemaContent = @"{
                ""type"": ""object"",
                ""definitions"": { ""idType"": { ""type"": ""string"" } },
                ""properties"": { ""id"": { ""$ref"": ""#/definitions/idType"" } }
            }";
            var templates = new Dictionary<string, string> { { "LocalRef.schema.json", schemaContent } };
            var parsedTemplates = TemplateUtility.ParseTemplates(templates);
            Assert.NotNull(parsedTemplates["LocalRef.schema.json"]);
        }

        [Fact]
        public void GivenValidJsonSchemaTemplate_WhenParseTemplates_CorrectResultShouldBeReturned()
        {
            var schemaContent = @"{
                ""$schema"": ""http://json-schema.org/draft-04/schema#"",
                ""type"": ""object"",
                ""properties"": { ""resourceType"": { ""type"": ""string"" } }
            }";
            var templates = new Dictionary<string, string> { { "Valid.schema.json", schemaContent } };
            var parsedTemplates = TemplateUtility.ParseTemplates(templates);
            Assert.NotNull(parsedTemplates["Valid.schema.json"]);
        }

        [Fact]
        public void GivenNestedTemplates_WhenParseTemplates_CorrectResultShouldBeReturned()
        {
            var templates = new Dictionary<string, string>
            {
                { "Hl7v2/ADT_A01.liquid", "a" },
                { "Hl7v2/Resource/_Patient.liquid", "b" },
                { @"Hl7v2/Resource\_Encounter.liquid", "c" },
                { "Hl7v2/CodeSystem/CodeSystem.json", @"{""mapping"": {""a"": {""b"": {""c"": ""d""}}}}" },
            };
            var parsedTemplates = TemplateUtility.ParseTemplates(templates);
            Assert.Equal("a", parsedTemplates["Hl7v2/ADT_A01"].Render());
            Assert.Equal("b", parsedTemplates["Hl7v2/Resource/Patient"].Render());
            Assert.Equal("c", parsedTemplates["Hl7v2/Resource/Encounter"].Render());

            var codeMapping = (CodeMapping)parsedTemplates["Hl7v2/CodeSystem/CodeSystem"].Root.NodeList.First();
            Assert.Equal("d", codeMapping.Mapping["a"]["b"]["c"]);

            templates["Hl7v2/Resource/_Patient.liquid"] = null;
            templates["Hl7v2/CodeSystem/CodeSystem.json"] = null;
            parsedTemplates = TemplateUtility.ParseTemplates(templates);
            Assert.Null(parsedTemplates["Hl7v2/Resource/Patient"]);
            Assert.Null(parsedTemplates["Hl7v2/CodeSystem/CodeSystem"]);
        }

        [Theory]
        [InlineData("ADT_A01.liquid", false)]
        [InlineData("CodeSystem/CodeSystem.json", false)]
        [InlineData("CodeSystem/CodeSystemUrl", false)]
        [InlineData("CodeSystem/CodeSystem", true)]
        [InlineData("Hl7v2/CodeSystem/CodeSystem", true)]
        public void GivenTemplate_WhenIsCodeMappingTemplate_CorrectResultShouldBeReturned(string template, bool expectedResult)
        {
            Assert.Equal(expectedResult, TemplateUtility.IsCodeMappingTemplate(template));
        }

        [Theory]
        [InlineData("ADT_A01.liquid", "")]
        [InlineData("Hl7v2/ADT_A01.liquid", "Hl7v2")]
        [InlineData("Hl7v2/Hl7v21/ADT_A01.liquid", "Hl7v2/Hl7v21")]
        public void GivenRootTemplate_WhenGetRootTemplateParentPath_CorrectResultShouldBeReturned(string rootTemplate, string expectedRootTemplateParentPath)
        {
            Assert.Equal(expectedRootTemplateParentPath, TemplateUtility.GetRootTemplateParentPath(rootTemplate));
        }

        [Theory]
        [InlineData("ADT_A01.liquid", "", "ADT_A01.liquid")]
        [InlineData("ADT_A01.liquid", "Hl7v2", "Hl7v2/ADT_A01.liquid")]
        [InlineData("ADT_A01.liquid", "Hl7v2/Hl7v21", "Hl7v2/Hl7v21/ADT_A01.liquid")]
        [InlineData("Hl7v21/ADT_A01.liquid", "Hl7v2", "Hl7v2/Hl7v21/ADT_A01.liquid")]
        public void GivenRootTemplate_WhenGetFormattedTemplatePath_CorrectResultShouldBeReturned(string templateName, string rootTemplateParentPath, string expectedFormattedTemplatePath)
        {
            Assert.Equal(expectedFormattedTemplatePath, TemplateUtility.GetFormattedTemplatePath(templateName, rootTemplateParentPath));
        }

        [Fact]
        public void GivenJsonSchemaTemplateWithExternalReference_WhenParseTemplates_ExternalReferenceBlockedEventShouldBeLoggedWithoutReference()
        {
            var templates = new Dictionary<string, string>
            {
                { "ExternalRef.schema.json", @"{""type"": ""object"", ""properties"": {""x"": {""$ref"": ""http://169.254.169.254/latest/meta-data/""}}}" },
            };
            var logger = Substitute.For<ILogger<TemplateUtilityTests>>();

            Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates, logger));

            // Log<TState> is generic, so NSubstitute cannot match the internal state type directly; inspect the received calls instead.
            var messages = logger.ReceivedCalls()
                .Where(c => c.GetMethodInfo().Name == nameof(ILogger.Log))
                .Select(c => c.GetArguments()[2].ToString())
                .ToList();

            Assert.Contains(messages, m => m.StartsWith(FhirConverterMetrics.ExternalJsonReferenceBlocked, StringComparison.Ordinal));

            // The template-author supplied reference must not appear in telemetry.
            Assert.DoesNotContain(messages, m => m.Contains("169.254.169.254", StringComparison.Ordinal));
        }

        [Fact]
        public async Task GivenFileReference_WhenResolveFileReferenceAsync_ExternalReferenceBlockedEventShouldBeLoggedAndThrown()
        {
            var logger = Substitute.For<ILogger>();
            var resolver = new RestrictedJsonReferenceResolver(new JsonSchemaAppender(new JsonSchema(), new DefaultTypeNameGenerator()), logger);

            await Assert.ThrowsAsync<ExternalJsonReferenceException>(() => resolver.ResolveFileReferenceAsync("c:/ddp-blocked/Other.schema.json"));

            // Log<TState> is generic, so NSubstitute cannot match the internal state type directly; inspect the received calls instead.
            var messages = logger.ReceivedCalls()
                .Where(c => c.GetMethodInfo().Name == nameof(ILogger.Log))
                .Select(c => c.GetArguments()[2].ToString())
                .ToList();
            Assert.Contains(messages, m => m.StartsWith(FhirConverterMetrics.ExternalJsonReferenceBlocked, StringComparison.Ordinal));
        }

        [Fact]
        public void GivenJsonSchemaTemplateWithoutExternalReference_WhenParseTemplates_ExternalReferenceBlockedEventShouldNotBeLogged()
        {
            var templates = new Dictionary<string, string>
            {
                { "Local.schema.json", @"{""type"": ""object"", ""definitions"": {""d"": {""type"": ""string""}}, ""properties"": {""x"": {""$ref"": ""#/definitions/d""}}}" },
            };
            var logger = Substitute.For<ILogger<TemplateUtilityTests>>();

            TemplateUtility.ParseTemplates(templates, logger);

            Assert.Empty(logger.ReceivedCalls().Where(c => c.GetMethodInfo().Name == nameof(ILogger.Log)));
        }
    }
}
