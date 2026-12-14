// -------------------------------------------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using DotLiquid.Exceptions;
using Microsoft.Health.Fhir.Liquid.Converter.Exceptions;
using Microsoft.Health.Fhir.Liquid.Converter.Models;
using Microsoft.Health.Fhir.Liquid.Converter.Utilities;
using Newtonsoft.Json;
using Newtonsoft.Json.Bson;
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

        [Fact]
        public void GivenJsonSchemaWithNonLocalReference_WhenParseTemplates_ExceptionsShouldBeThrown()
        {
            var externalUrl = @"{""type"": ""object"", ""properties"": {""a"": {""$ref"": ""https://canary.example.com/x.json""}}}";
            var nestedHttp = @"{""type"": ""object"", ""properties"": {""a"": {""items"": {""$ref"": ""http://canary.example.com/x.json""}}}}";
            var relativeFile = @"{""type"": ""object"", ""properties"": {""a"": {""$ref"": ""other.json#/definitions/x""}}}";
            var missingLocal = @"{""type"": ""object"", ""properties"": {""a"": {""$ref"": ""#/definitions/missing""}}}";

            foreach (var schema in new[] { externalUrl, nestedHttp, relativeFile })
            {
                var templates = new Dictionary<string, string> { { "Schemas/Probe.schema.json", schema } };
                var exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
                Assert.Equal(FhirConverterErrorCode.InvalidJsonSchema, exception.FhirConverterErrorCode);

                // Assert on the guard's message so an unreachable host cannot satisfy this test by accident.
                Assert.Contains("not allowed", exception.Message);
            }

            // Local references still parse, and a missing local target fails without touching the network
            var localTemplates = new Dictionary<string, string>
            {
                { "Schemas/Local.schema.json", @"{""type"": ""object"", ""properties"": {""a"": {""$ref"": ""#/definitions/x""}}, ""definitions"": {""x"": {""type"": ""string""}}}" },
            };
            Assert.Single(TemplateUtility.ParseTemplates(localTemplates));

            var missingTemplates = new Dictionary<string, string> { { "Schemas/Missing.schema.json", missingLocal } };
            Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(missingTemplates));
        }

        [Fact]
        public void GivenJsonSchemaWithIdOrRefInLiteralValues_WhenParseTemplates_SchemaShouldParse()
        {
            // enum, const, default and examples hold data, so "id" and "$ref" keys inside them are not schema keywords
            var literalValues = @"{""type"": ""object"", ""properties"": {""a"": {""enum"": [{""id"": ""abc""}, {""$ref"": ""https://example.com/x.json""}], ""default"": {""$ref"": ""https://example.com/x.json""}}, ""b"": {""const"": {""id"": ""abc""}, ""examples"": [{""$id"": ""https://example.com/y.json""}]}}}";
            var templates = new Dictionary<string, string> { { "Schemas/Literal.schema.json", literalValues } };

            Assert.Single(TemplateUtility.ParseTemplates(templates));
        }

        [Fact]
        public void GivenExternalReferenceUnderPropertyNamedLikeLiteralKeyword_WhenParseTemplates_ExceptionShouldBeThrown()
        {
            // "default" is a property name inside a schema map, so its value is a schema and the $ref must be checked
            var schema = @"{""type"": ""object"", ""properties"": {""default"": {""$ref"": ""https://canary.example.com/x.json""}}}";
            var templates = new Dictionary<string, string> { { "Schemas/PropertyNamedDefault.schema.json", schema } };

            var exception = Assert.Throws<TemplateLoadException>(() => TemplateUtility.ParseTemplates(templates));
            Assert.Equal(FhirConverterErrorCode.InvalidJsonSchema, exception.FhirConverterErrorCode);
            Assert.Contains("not allowed", exception.Message);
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
    }
}
