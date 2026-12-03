using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
namespace Claudia
{
    static class CodexActivityTests
    {
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        static Dictionary<string, object> Record(string text) => Json.Deserialize<Dictionary<string, object>>(text);
        static void Expect(bool ok, string message) { if (!ok) throw new Exception(message); }
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--window-status") { Console.WriteLine(Pet.ProbeGptWindows()); return 0; }
            Expect(UpdateCheck.Parse("{\"tag_name\":\"chatgpt-prologue-v9.0.0\"}") == null, "other Kevin projects must not appear as pet updates");
            var own = UpdateCheck.Parse("[{\"tag_name\":\"kevin-gpt-pet-v1.0.1\"},{\"tag_name\":\"v99.0.0\"}]");
            Expect(own != null && own.Value.version == "1.0.1", "project-specific release tags");
            var s = new CodexEventState();
            s.Consume(Record("{\"type\":\"event_msg\",\"payload\":{\"type\":\"task_started\"}}"));
            Expect(s.Active && s.Pose == "thinking", "turn start");
            s.Consume(Record("{\"type\":\"response_item\",\"payload\":{\"type\":\"custom_tool_call\",\"name\":\"exec\",\"input\":\"Get-Content sample.txt\",\"call_id\":\"read\"}}"));
            Expect(s.Pose == "reading", "file read");
            s.Consume(Record("{\"type\":\"response_item\",\"payload\":{\"type\":\"custom_tool_call\",\"name\":\"exec\",\"input\":\"tools.apply_patch(...)\",\"call_id\":\"write\"}}"));
            Expect(s.Pose == "writing", "file write");
            s.Consume(Record("{\"type\":\"response_item\",\"payload\":{\"type\":\"function_call\",\"name\":\"request_user_input_async\",\"call_id\":\"ask\"}}"));
            s.Consume(Record("{\"type\":\"response_item\",\"payload\":{\"type\":\"function_call_output\",\"call_id\":\"ask\"}}"));
            Expect(s.Pose == "asking", "async acknowledgement must retain unanswered question");
            s.Consume(Record("{\"type\":\"response_item\",\"payload\":{\"type\":\"message\",\"role\":\"user\"}}"));
            Expect(s.Pose == "listening", "user reply");
            s.Consume(Record("{\"type\":\"event_msg\",\"payload\":{\"type\":\"task_complete\"}}"));
            Expect(!s.Active && s.Pose == "happy", "completed turn");
            s.Consume(Record("{\"type\":\"event_msg\",\"payload\":{\"type\":\"turn_aborted\"}}"));
            Expect(!s.Active && s.Pose == "idle", "cancel is not an error");
            var root = Path.Combine(Path.GetTempPath(), "gpt-pet-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var log = Path.Combine(root, "events.jsonl"); var output = Path.Combine(root, "gpt-state.json");
            File.WriteAllText(log, "{\"type\":\"event_msg\",\"payload\":{\"type\":\"task_started\"}}\n", new UTF8Encoding(false));
            using (var bridge = new CodexActivity(log, output))
            {
                bridge.Poll(); Expect(File.ReadAllText(output).Contains("thinking"), "real file event");
                File.AppendAllText(log, "{\"type\":\"event_msg\",\"payload\":{\"type\":\"task_complete\",\"last_agent_message\":\"private-sentinel\"}}");
                bridge.Poll(); Expect(!File.ReadAllText(output).Contains("happy"), "partial line must wait for newline");
                File.AppendAllText(log, "\n"); bridge.Poll();
                var exported = File.ReadAllText(output);
                Expect(exported.Contains("happy") && !exported.Contains("private-sentinel"), "completion without copying conversation text");
            }
            Console.WriteLine("PASS: Codex lifecycle, read/write calls, async waiting and reply, completion/cancellation, incremental partial lines and metadata-only output.");
            return 0;
        }
    }
    sealed partial class Pet
    {
        internal static string ProbeGptWindows()
        {
            var pids = FollowNative.ClaudeAppPids(); var host = FollowNative.FindClaudeMain(pids);
            Native.RECT rect = default; if (host != IntPtr.Zero) Native.GetWindowRect(host, out rect);
            var pets = new List<object>();
            Native.EnumWindows((h, _) => {
                Native.GetWindowThreadProcessId(h, out var pid);
                try { using (var p = System.Diagnostics.Process.GetProcessById((int)pid)) {
                    if (p.ProcessName == "KevinGptPet" && h != IntPtr.Zero && Native.GetWindowRect(h, out var r))
                        pets.Add(new { handle = h.ToInt64(), left = r.Left, top = r.Top, right = r.Right, bottom = r.Bottom });
                } } catch (ArgumentException) { }
                return true;
            }, IntPtr.Zero);
            return Store.Json.Serialize(new { host = host.ToInt64(), minimized = host != IntPtr.Zero && FollowNative.IsIconic(host),
                left = rect.Left, top = rect.Top, right = rect.Right, bottom = rect.Bottom, pets });
        }
    }
}
