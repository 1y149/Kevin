using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace Claudia
{
    // Local rollout lifecycle follows openai/codex's protocol. Tailing approach: Desktop_Ash (MIT).
    // Only state, tool category and timestamps leave the parser; conversation text is never exported.
    sealed class CodexEventState
    {
        readonly Dictionary<string, string> calls = new Dictionary<string, string>();
        string waiting;
        bool asynchronousWaiting;
        DateTime eventAt;
        public string Pose { get; private set; } = "idle";
        public string Event { get; private set; } = "SessionStart";
        public bool Active { get; private set; }
        public DateTime ChangedAt { get; private set; } = DateTime.UtcNow;
        public string NoticeId { get; private set; } = Guid.NewGuid().ToString("N");
        static string Text(Dictionary<string, object> d, string key) => d.TryGetValue(key, out var v) ? v as string : null;
        void Set(string pose, string ev) { if (Pose != pose || Event != ev) NoticeId = Guid.NewGuid().ToString("N"); Pose = pose; Event = ev; ChangedAt = eventAt; }
        public void Consume(Dictionary<string, object> record)
        {
            eventAt = DateTime.UtcNow;
            if (Text(record, "timestamp") is string stamp && DateTimeOffset.TryParse(stamp, out var recorded)) eventAt = recorded.UtcDateTime;
            if (!record.TryGetValue("payload", out var raw) || !(raw is Dictionary<string, object> p)) return;
            var kind = Text(record, "type"); var type = Text(p, "type");
            if (kind == "event_msg")
            {
                switch (type)
                {
                    case "task_started": case "turn_started":
                        calls.Clear(); waiting = null; Active = true; Set("thinking", "UserPromptSubmit"); return;
                    case "task_complete": case "turn_complete":
                        calls.Clear(); waiting = null; Active = false; Set("happy", "Stop"); return;
                    case "turn_aborted":
                        calls.Clear(); waiting = null; Active = false; Set("idle", "SessionEnd"); return;
                    case "exec_approval_request": case "apply_patch_approval_request": case "request_user_input":
                        waiting = Text(p, "call_id") ?? "approval"; Set("asking", "PermissionRequest"); return;
                    case "error": Set("oops", "Error"); return;
                }
            }
            if (kind != "response_item") return;
            if (type == "function_call" || type == "custom_tool_call")
            {
                var id = Text(p, "call_id"); if (id == null) return;
                var name = Text(p, "name"); if (name == null) return;
                var toolPose = ToolPose(name, Text(p, "input") ?? Text(p, "arguments"));
                Active = true; calls[id] = toolPose;
                if (toolPose == "asking") { waiting = id; asynchronousWaiting = name.Contains("request_user_input_async"); }
                Set(waiting == null ? toolPose : "asking", toolPose == "asking" ? "PermissionRequest" : "PreToolUse");
            }
            else if (type == "function_call_output" || type == "custom_tool_call_output")
            {
                var id = Text(p, "call_id"); if (id == null) return;
                calls.Remove(id); if (waiting == id && !asynchronousWaiting) waiting = null;
                if (!Active) return;
                var pose = "thinking"; foreach (var value in calls.Values) pose = value;
                Set(waiting == null ? pose : "asking", "PostToolUse");
            }
            else if (type == "reasoning" && Active && waiting == null && calls.Count == 0) Set("thinking", "Thinking");
            else if (type == "message" && Text(p, "role") == "user") { waiting = null; asynchronousWaiting = false; Active = true; Set("listening", "UserPromptSubmit"); }
        }
        internal static string ToolPose(string name, string input)
        {
            if (Regex.IsMatch(name, "request_user_input|approval", RegexOptions.IgnoreCase)) return "asking";
            var hint = name + " " + input;
            if (Regex.IsMatch(hint, "apply_patch|write_file|Set-Content|Add-Content|writeFile|Copy-Item|Move-Item", RegexOptions.IgnoreCase)) return "writing";
            if (Regex.IsMatch(hint, "view_image|read_mcp_resource|Get-Content|readFile|ReadAllText|\\brg\\b|read_file", RegexOptions.IgnoreCase)) return "reading";
            if (Regex.IsMatch(hint, "web__run|search_query|image_query", RegexOptions.IgnoreCase)) return "searching";
            return "running";
        }
        public void Rest() { eventAt = DateTime.UtcNow; calls.Clear(); waiting = null; Active = false; Set("idle", "SessionEnd"); }
    }

    sealed class CodexActivity : IDisposable
    {
        readonly string rollout, destination;
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        readonly CodexEventState state = new CodexEventState();
        FileStream stream;
        StreamReader reader;
        string remainder = "", published;
        DateTime publishedAt = DateTime.MinValue;
        Timer timer;
        int polling, disposed;
        public CodexActivity(string rollout, string destination) { this.rollout = rollout; this.destination = destination; }
        public static CodexActivity Create()
        {
            var config = Store.ReadJson(Path.Combine(Store.Data, "gpt.json"));
            if (config == null || !config.TryGetValue("sessionId", out var raw) || !(raw is string sid) || !Guid.TryParse(sid, out _))
                throw new InvalidDataException("GPT 接入缺少有效的当前聊天 sessionId（data/gpt.json）");
            var home = Environment.GetEnvironmentVariable("CODEX_HOME");
            if (string.IsNullOrEmpty(home)) home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
            var sessions = Path.Combine(home, "sessions");
            var files = Directory.GetFiles(sessions, "*-" + sid + ".jsonl", SearchOption.AllDirectories);
            if (files.Length != 1) throw new FileNotFoundException("没有找到当前聊天的唯一 Codex 本地事件文件");
            return new CodexActivity(files[0], Path.Combine(Store.State, "gpt-state.json"));
        }
        public void Start() { Poll(); timer = new Timer(_ => PollBoundary(), null, 350, 350); }
        void PollBoundary()
        {
            try { Poll(); }
            catch (IOException e) { Store.Log("GPT 事件读取失败: " + e.Message); }
            catch (UnauthorizedAccessException e) { Store.Log("GPT 事件读取失败: " + e.Message); }
        }
        public void Poll()
        {
            if (Volatile.Read(ref disposed) != 0 || Interlocked.Exchange(ref polling, 1) != 0) return;
            try
            {
                if (reader == null)
                {
                    stream = new FileStream(rollout, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    var start = Math.Max(0, stream.Length - 1048576); stream.Seek(start, SeekOrigin.Begin);
                    reader = new StreamReader(stream, Encoding.UTF8);
                    if (start > 0) reader.ReadLine();
                }
                remainder += reader.ReadToEnd();
                int newline;
                while ((newline = remainder.IndexOf('\n')) >= 0)
                {
                    var line = remainder.Substring(0, newline); remainder = remainder.Substring(newline + 1);
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    Dictionary<string, object> record;
                    try { record = json.Deserialize<Dictionary<string, object>>(line); }
                    catch (ArgumentException) { continue; } // A damaged record must not replace the last valid state.
                    state.Consume(record);
                }
                if (!state.Active && state.Pose != "idle" && (DateTime.UtcNow - state.ChangedAt).TotalSeconds > 6) state.Rest();
                var key = state.Pose + ":" + state.Event;
                if (key == published && (!state.Active || (DateTime.UtcNow - publishedAt).TotalSeconds < 2)) return;
                var value = new Dictionary<string, object> { ["pose"] = state.Pose, ["event"] = state.Event,
                    ["tool"] = "Codex", ["source"] = "codex-rollout", ["noticeId"] = state.NoticeId, ["ts"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0 };
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                var temporary = destination + ".tmp";
                File.WriteAllText(temporary, json.Serialize(value), new UTF8Encoding(false));
                if (File.Exists(destination)) File.Replace(temporary, destination, null); else File.Move(temporary, destination);
                published = key; publishedAt = DateTime.UtcNow;
            }
            finally { Interlocked.Exchange(ref polling, 0); }
        }
        public void Dispose()
        {
            Interlocked.Exchange(ref disposed, 1); timer?.Dispose();
            var wait = new SpinWait(); while (Volatile.Read(ref polling) != 0) wait.SpinOnce();
            reader?.Dispose();
        }
    }
}
