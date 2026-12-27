using System;
using System.Runtime.InteropServices;

namespace jp.unisakistudio.posingsystemeditor
{
    // One SDK preprocess invocation. Never consult the Console history, infer a quota from
    // process-wide peaks, or let a failed counter read interfere with the avatar build.
    internal sealed class PosingSystemWindowFailure
    {
        private readonly struct Counts
        {
            public readonly uint User, Peak;
            private Counts(uint user, uint peak) { User = user; Peak = peak; }

#if UNITY_EDITOR_WIN
            [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
            [DllImport("user32.dll")] private static extern uint GetGuiResources(IntPtr process, uint flags);
            private const uint UserObjects = 1, UserObjectsPeak = 4;
#endif
            public static Counts Read()
            {
#if UNITY_EDITOR_WIN
                try
                {
                    var self = GetCurrentProcess(); // pseudo-handle, no CloseHandle
                    return new Counts(GetGuiResources(self, UserObjects), GetGuiResources(self, UserObjectsPeak));
                }
                catch (Exception) { /* Optional diagnostics only. */ }
#endif
                return default;
            }
        }

        private readonly Counts before = Counts.Read();
        private bool guiView, container, userLimit, dialog, ndmfConsole, furyProgress;
        // A failed notification alone can be secondary to a different build error.
        internal bool WindowFailed => guiView || container || userLimit;

#if UNITY_EDITOR_WIN
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint FormatMessageW(uint flags, IntPtr source, uint id, uint language,
            System.Text.StringBuilder buffer, uint size, IntPtr arguments);
#endif
        // The OS localizes its own message, independently of the language of the Inspector.
        private static bool IsUserLimit(string text)
        {
            if (text.Contains("ERROR_NO_MORE_USER_HANDLES") ||
                text.Contains("Window Manager オブジェクトのハンドルのシステム許容範囲をすべて使用") ||
                text.IndexOf("used all of its system allowance of handles for Window Manager objects", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
#if UNITY_EDITOR_WIN
            try
            {
                const uint FromSystem = 0x1000, IgnoreInserts = 0x0200, NoMoreUserHandles = 1158;
                var buffer = new System.Text.StringBuilder(512);
                if (FormatMessageW(FromSystem | IgnoreInserts, IntPtr.Zero, NoMoreUserHandles, 0,
                    buffer, (uint)buffer.Capacity, IntPtr.Zero) == 0) return false;
                var systemMessage = buffer.ToString().Trim();
                return systemMessage.Length > 0 && text.Contains(systemMessage);
            }
            catch (Exception) { /* Leave the quota status unconfirmed. */ }
#endif
            return false;
        }

        internal void Observe(string condition, string stack)
        {
            if (string.IsNullOrEmpty(condition)) return;
            var text = condition.TrimStart();
            const string prefix = "UnityException:";
            if (text.StartsWith(prefix, StringComparison.Ordinal)) text = text.Substring(prefix.Length).TrimStart();
            // Some Unity Win32 exceptions spell "because" as "becasue". Keep the
            // operation and the start of the exception anchored for both spellings.
            var view = text.StartsWith("Win32 could not create GUI view because CreateWindowEx failed", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("Win32 could not create GUI view becasue CreateWindowEx failed", StringComparison.OrdinalIgnoreCase);
            var window = text.StartsWith("Win32 could not create container window because CreateWindowEx failed", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("Win32 could not create container window becasue CreateWindowEx failed", StringComparison.OrdinalIgnoreCase);
            var notification = text.StartsWith("Error displaying dialog:", StringComparison.OrdinalIgnoreCase);
            if (!view && !window && !notification) return;

            guiView |= view;
            container |= window;
            dialog |= notification;
            // ERROR_NO_MORE_USER_HANDLES (1158). CreateWindowEx can also fail for other reasons.
            if (!userLimit) userLimit = IsUserLimit(text);
            if (view || window)
            {
                ndmfConsole |= stack?.Contains("nadena.dev.ndmf.ui.ErrorReportWindow") == true;
                furyProgress |= stack?.Contains("VF.VRCFProgressWindow") == true;
            }
        }

        // Both peaks are for the lifetime of this Unity process. A zero return is ambiguous
        // (no GUI objects or unavailable), so do not present it as a measurement.
        private static string Value(uint count) => count == 0 ? "na" : count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        internal string Technical()
        {
            var after = Counts.Read();
            if (before.User == 0 && before.Peak == 0 && after.User == 0 && after.Peak == 0 && !WindowFailed && !dialog) return null;
            return "[windows] userBefore=" + Value(before.User) + " userAfter=" + Value(after.User) +
                " peakBefore=" + Value(before.Peak) + " peakAfter=" + Value(after.Peak) +
                " createWindowEx=" + (guiView || container ? 1 : 0) + " guiView=" + (guiView ? 1 : 0) +
                " container=" + (container ? 1 : 0) + " userLimit=" + (userLimit ? 1 : 0) +
                " dialog=" + (dialog ? 1 : 0) + " ndmfConsole=" + (ndmfConsole ? 1 : 0) +
                " furyProgress=" + (furyProgress ? 1 : 0);
        }
    }
}
