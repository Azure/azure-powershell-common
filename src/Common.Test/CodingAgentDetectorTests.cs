// ----------------------------------------------------------------------------------
//
// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// http://www.apache.org/licenses/LICENSE-2.0
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// ----------------------------------------------------------------------------------

using Microsoft.WindowsAzure.Commands.Common.Utilities;
using System.Collections.Generic;
using Xunit;

namespace Commands.Common.Tests
{
    public class CodingAgentDetectorTests
    {
        [Fact]
        public void Constructors_RejectInvalidCatalogEntries()
        {
            var marker = new CodingAgentDetector.Marker("PRESENT");

            Assert.Throws<System.ArgumentNullException>(() => new CodingAgentDetector.Marker(null));
            Assert.Throws<System.ArgumentException>(() => new CodingAgentDetector.Marker(""));
            Assert.Throws<System.ArgumentNullException>(() => new CodingAgentDetector.Rule(null, marker));
            Assert.Throws<System.ArgumentException>(() => new CodingAgentDetector.Rule("", marker));
            Assert.Throws<System.ArgumentException>(() => new CodingAgentDetector.Rule("a, b", marker));
            Assert.Throws<System.ArgumentNullException>(() => new CodingAgentDetector.Rule("x", (CodingAgentDetector.Marker[])null));
            Assert.Throws<System.ArgumentException>(() => new CodingAgentDetector.Rule("x"));
            Assert.Throws<System.ArgumentException>(() => new CodingAgentDetector.Rule("x", marker, null));
            Assert.Throws<System.ArgumentNullException>(() => CodingAgentDetector.Detect(null));
            Assert.Throws<System.ArgumentException>(() => CodingAgentDetector.Detect(new CodingAgentDetector.Rule[] { null }, _ => null));
        }
        [Fact]
        public void Detect_ReturnsOneLabelPerMatchingRuleInInputOrder()
        {
            var rules = new[]
            {
                new CodingAgentDetector.Rule("second", new CodingAgentDetector.Marker("MISSING"), new CodingAgentDetector.Marker("PRESENT")),
                new CodingAgentDetector.Rule("unmatched", new CodingAgentDetector.Marker("MISSING")),
                new CodingAgentDetector.Rule("first", new CodingAgentDetector.Marker("PRESENT"), new CodingAgentDetector.Marker("ALSO_PRESENT"))
            };
            var environment = new Dictionary<string, string>
            {
                ["PRESENT"] = "not-a-label",
                ["ALSO_PRESENT"] = "also-not-a-label"
            };

            Assert.Equal("second, first", CodingAgentDetector.Detect(rules,
                name => environment.TryGetValue(name, out var value) ? value : null));
        }

        [Theory]
        [InlineData(null, false, "")]
        [InlineData(null, true, "")]
        [InlineData("", false, "")]
        [InlineData("", true, "example")]
        [InlineData(" \t", false, "example")]
        [InlineData("false", false, "example")]
        public void Detect_PresenceMarkerDistinguishesUnsetAndEmpty(string value, bool allowEmpty, string expected)
        {
            var rule = new CodingAgentDetector.Rule("example", new CodingAgentDetector.Marker("PRESENT", allowEmpty: allowEmpty));

            Assert.Equal(expected, CodingAgentDetector.Detect(new[] { rule }, _ => value));
        }

        [Theory]
        [InlineData("mixedi", "MiXeDI", "example")]
        [InlineData("mixedi", " mixedi", "")]
        [InlineData("mixedi", "mixedi\0", "")]
        [InlineData("mixedi", "mixed\u0131", "")]
        [InlineData("mixedi", "mixed", "")]
        [InlineData("caf\u00e9", "caf\u00e9", "")]
        public void Detect_ExactMarkerMatchesOnlyOrdinalIgnoreCaseAscii(string expectedValue, string value, string expected)
        {
            var rule = new CodingAgentDetector.Rule("example", new CodingAgentDetector.Marker("EXACT", expectedValue));

            Assert.Equal(expected, CodingAgentDetector.Detect(new[] { rule }, _ => value));
        }

        [Fact]
        public void Detect_ExactMarkerDoesNotIgnoreExpectedValueWhenEmptyIsAllowed()
        {
            var rule = new CodingAgentDetector.Rule("example", new CodingAgentDetector.Marker("EXACT", "value", allowEmpty: true));

            Assert.Equal(string.Empty, CodingAgentDetector.Detect(new[] { rule }, _ => string.Empty));
        }

        [Fact]
        public void Rule_CopiesInputMarkerArray()
        {
            var markers = new[] { new CodingAgentDetector.Marker("ORIGINAL") };
            var rule = new CodingAgentDetector.Rule("example", markers);
            markers[0] = new CodingAgentDetector.Marker("REPLACEMENT");

            Assert.Equal("example", CodingAgentDetector.Detect(new[] { rule }, name => name == "ORIGINAL" ? "1" : null));
        }
    }
}
