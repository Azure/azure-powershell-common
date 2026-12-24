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

using System;
using System.Collections.Generic;

namespace Microsoft.WindowsAzure.Commands.Common.Utilities
{
    /// <summary>
    /// Matches process environment markers against caller-supplied coding-agent rules.
    /// </summary>
    public static class CodingAgentDetector
    {
        /// <summary>
        /// The telemetry custom property that carries detected coding-agent labels.
        /// </summary>
        public const string TelemetryPropertyName = "CodingAgent";

        /// <summary>
        /// Returns one label per matching rule in input order, separated by ", ", or an empty string.
        /// Environment values are never part of the result.
        /// </summary>
        /// <param name="rules">Ordered rules with fixed telemetry labels.</param>
        /// <param name="getEnvironmentVariable">Lookup returning null for an unset variable.
        /// If omitted, reads the current process environment.</param>
        /// <returns>The matching rule labels.</returns>
        public static string Detect(IEnumerable<Rule> rules, Func<string, string> getEnvironmentVariable = null)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var lookup = getEnvironmentVariable ?? Environment.GetEnvironmentVariable;
            var labels = new List<string>();
            foreach (var rule in rules)
            {
                if (rule == null)
                {
                    throw new ArgumentException("Rules cannot contain null.", nameof(rules));
                }

                if (rule.IsMatch(lookup))
                {
                    labels.Add(rule.Label);
                }
            }

            return string.Join(", ", labels);
        }

        /// <summary>
        /// Emits a fixed label when any of its markers matches.
        /// </summary>
        public sealed class Rule
        {
            private readonly Marker[] _markers;

            /// <param name="label">Non-empty telemetry label. It cannot contain the ", " separator.</param>
            /// <param name="markers">One or more non-null markers.</param>
            public Rule(string label, params Marker[] markers)
            {
                if (label == null)
                {
                    throw new ArgumentNullException(nameof(label));
                }

                if (label.Length == 0 || label.Contains(", "))
                {
                    throw new ArgumentException("Label must be non-empty and cannot contain \", \".", nameof(label));
                }

                if (markers == null)
                {
                    throw new ArgumentNullException(nameof(markers));
                }

                if (markers.Length == 0 || Array.IndexOf(markers, null) >= 0)
                {
                    throw new ArgumentException("Markers must be non-empty and cannot contain null.", nameof(markers));
                }

                Label = label;
                _markers = (Marker[])markers.Clone();
            }

            internal string Label { get; }

            internal bool IsMatch(Func<string, string> lookup)
            {
                foreach (var marker in _markers)
                {
                    if (marker.IsMatch(lookup))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// Tests a named environment variable for presence or an exact ASCII value.
        /// </summary>
        public sealed class Marker
        {
            private readonly string _name;
            private readonly string _expectedValue;
            private readonly bool _allowEmpty;

            /// <param name="name">The environment variable name.</param>
            /// <param name="expectedValue">The case-insensitive ASCII value to match, or null to check presence only.</param>
            /// <param name="allowEmpty">Whether an empty value may match. An unset variable never matches.</param>
            public Marker(string name, string expectedValue = null, bool allowEmpty = false)
            {
                if (name == null)
                {
                    throw new ArgumentNullException(nameof(name));
                }

                if (name.Length == 0)
                {
                    throw new ArgumentException("Name cannot be empty.", nameof(name));
                }

                _name = name;
                _expectedValue = expectedValue;
                _allowEmpty = allowEmpty;
            }

            internal bool IsMatch(Func<string, string> lookup)
            {
                var value = lookup(_name);
                if (value == null || (value.Length == 0 && !_allowEmpty))
                {
                    return false;
                }

                if (_expectedValue == null)
                {
                    return true;
                }

                // OrdinalIgnoreCase can fold some non-ASCII characters to ASCII letters.
                foreach (var character in value)
                {
                    if (character > '\x7f')
                    {
                        return false;
                    }
                }

                return string.Equals(value, _expectedValue, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
