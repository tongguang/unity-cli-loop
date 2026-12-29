using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

using io.github.hatayama.UnityCliLoop.CompositionRoot;
using io.github.hatayama.UnityCliLoop.FirstPartyTools;
using io.github.hatayama.UnityCliLoop.ToolContracts;

namespace io.github.hatayama.UnityCliLoop.Tests.Editor
{
    /// <summary>
    /// Test fixture that verifies Unity get-logs responses stay aligned with the shared Go CLI contract.
    /// </summary>
    public sealed class GetLogsResponseContractTests
    {
        private const string SharedContractPath = "tests/contracts/get_logs_response_contract.json";

        // Verifies callers using the original constructors keep their entries without a position.
        [Test]
        public void GetLogsResponse_WithoutAPosition_KeepsOriginalLogEntries()
        {
            LogEntry entry = new("Log", "ready", null);
            GetLogsResponse response = new(1, 1, "All", 10, null, false, new[] { entry });

            Assert.That(response.Logs[0].Count, Is.EqualTo(1));
            Assert.That(response.Next, Is.Null);
            Assert.That(response.Message, Is.Null);
        }

        [Test]
        public void GetLogsResponse_WhenSerialized_MatchesSharedContractFieldShape()
        {
            // Verifies C# does not add, remove, or rename fields without updating the shared CLI contract.
            JObject expected = ReadSharedContractFieldShape();
            GetLogsResponse response = new(
                message: "The Console was cleared.",
                totalCount: 3,
                displayedCount: 2,
                next: "3-3-9f3a",
                logType: "Error",
                maxCount: 2,
                searchText: "pause-point-id",
                includeStackTrace: true,
                logs: new[]
                {
                    new LogEntry(
                        type: "Error",
                        message: "pause-point-id failed",
                        count: 2,
                        stackTrace: "Example.StackTrace:42")
                });
            string json = JsonConvert.SerializeObject(
                response,
                Formatting.None,
                UnityCliLoopJsonResponseSerializerSettings.Settings);
            JObject actual = NormalizeFieldShape(JObject.Parse(json));

            Assert.That(JToken.DeepEquals(actual, expected), Is.True, $"Expected {expected} but got {actual}");
        }

        [Test]
        public void GetLogsResponse_WithoutAMessage_HasNoMessageField()
        {
            // Verifies an answer that has nothing to say about its position does not grow by the Message field.
            GetLogsResponse response = new(
                message: null,
                totalCount: 0,
                displayedCount: 0,
                next: "0-0-9f3a",
                logType: "All",
                maxCount: 100,
                searchText: null,
                includeStackTrace: false,
                logs: new LogEntry[0]);

            JObject actual = JObject.Parse(JsonConvert.SerializeObject(
                response,
                Formatting.None,
                UnityCliLoopJsonResponseSerializerSettings.Settings));

            Assert.That(actual.ContainsKey("Message"), Is.False);
        }

        [Test]
        public void LogEntry_ForALogThatCameOnce_HasNoCountField()
        {
            // Verifies an answer without repeats does not grow by the Count field.
            LogEntry log = new(type: "Log", message: "once", stackTrace: null);

            JObject actual = JObject.Parse(JsonConvert.SerializeObject(
                log,
                Formatting.None,
                UnityCliLoopJsonResponseSerializerSettings.Settings));

            Assert.That(actual.ContainsKey("Count"), Is.False);
            Assert.That(actual.ToObject<LogEntry>().Count, Is.EqualTo(1));
        }

        [Test]
        public void LogEntry_RepeatedLog_RetainsCountAfterRoundTrip()
        {
            // Verifies a serialized count overrides the single-entry constructor default.
            LogEntry log = new("Log", "repeated", 3, null);
            Assert.That(JObject.FromObject(log).ToObject<LogEntry>().Count, Is.EqualTo(3));
        }

        private static JObject ReadSharedContractFieldShape()
        {
            string projectRoot = UnityCliLoopPathResolver.GetProjectRoot();
            string json = File.ReadAllText(Path.Combine(projectRoot, SharedContractPath));
            return NormalizeFieldShape(JObject.Parse(json));
        }

        private static JObject NormalizeFieldShape(JObject value)
        {
            JObject shape = new();
            foreach (JProperty property in value.Properties())
            {
                shape[property.Name] = NormalizeTokenFieldShape(property.Value);
            }
            return shape;
        }

        private static JToken NormalizeTokenFieldShape(JToken value)
        {
            if (value is JObject objectValue)
            {
                return NormalizeFieldShape(objectValue);
            }

            if (value is JArray arrayValue)
            {
                JArray arrayShape = new();
                if (arrayValue.Count > 0)
                {
                    arrayShape.Add(NormalizeTokenFieldShape(arrayValue[0]));
                }
                return arrayShape;
            }

            return new JValue(NormalizeScalarType(value.Type));
        }

        private static string NormalizeScalarType(JTokenType type)
        {
            return type switch
            {
                JTokenType.Boolean => "boolean",
                JTokenType.Float => "number",
                JTokenType.Integer => "number",
                JTokenType.Null => "null",
                JTokenType.String => "string",
                _ => "unknown"
            };
        }
    }
}
