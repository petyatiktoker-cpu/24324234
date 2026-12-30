using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;

namespace StalcraftAuctionHelper
{
    public sealed class ChatPreset
    {
        public string Name { get; set; }
        public string Text { get; set; }
    }

    public static class ChatPresetStorage
    {
        public static string DefaultPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "chat_presets.json"); }
        }

        public static List<ChatPreset> Load(string currentAdText, string path = null)
        {
            string target = path ?? DefaultPath;
            var list = new List<ChatPreset>();
            if (File.Exists(target))
            {
                try
                {
                    string json = File.ReadAllText(target, Encoding.UTF8);
                    var ser = new JavaScriptSerializer();
                    var raw = ser.Deserialize<List<ChatPreset>>(json);
                    if (raw != null)
                    {
                        foreach (ChatPreset p in raw)
                        {
                            if (p != null && !string.IsNullOrWhiteSpace(p.Name))
                                list.Add(new ChatPreset { Name = p.Name.Trim(), Text = p.Text ?? "" });
                        }
                    }
                }
                catch
                {
                }
            }

            if (list.Count == 0)
            {
                if (!string.IsNullOrWhiteSpace(currentAdText))
                {
                    list.Add(new ChatPreset { Name = "Основная заготовка", Text = currentAdText });
                }
                list.Add(new ChatPreset
                {
                    Name = "Скупка подарков",
                    Text = "Скупаю новогодние подарки оптом и поштучно!\r\nОгромный | Большой | Обычный | Маленький | Скромный\r\nЧестный расчёт на месте, кидайте обмен или отряд!"
                });
                list.Add(new ChatPreset
                {
                    Name = "Скупка протоартефактов",
                    Text = "Скупаю синие протоартефакты оптом от 50 шт!\r\nБыстрая оплата на месте, предложения в ЛС"
                });
                Save(list, target);
            }

            return list;
        }

        public static void Save(IList<ChatPreset> presets, string path = null)
        {
            string target = path ?? DefaultPath;
            try
            {
                var ser = new JavaScriptSerializer();
                string json = ser.Serialize(presets ?? new List<ChatPreset>());
                File.WriteAllText(target, json, Encoding.UTF8);
            }
            catch
            {
            }
        }
    }

    public enum ChatStep
    {
        Idle,
        Preparation,
        OpenChat,
        PasteText,
        AttachSquad,
        SendMessage,
        Cooldown
    }

    public sealed class ChatAdvertiserEngine
    {
        private readonly Random _rng = new Random();
        private Thread _workerThread;
        private CancellationTokenSource _cts;
        private volatile bool _isRunning;

        public bool IsRunning { get { return _isRunning; } }

        public event Action<ChatStep, string> StepChanged;
        public event Action<int> ProgressChanged;
        public event Action<double> ExactProgressChanged;
        public event Action<int> SentCountChanged;
        public event Action<string> LogMessage;
        public event Action<bool, string> Stopped;

        public void Start(AppConfig config, bool fromHotkey)
        {
            if (_isRunning) return;

            string rawText = (config.ChatMessageText ?? "").Trim();
            if (string.IsNullOrEmpty(rawText))
            {
                Log("Текст объявления пуст — введите сообщение для автопиара.");
                RaiseStopped(false, "Нет текста");
                return;
            }

            var messages = BuildMessages(rawText, config.ChatRotateLines);
            if (messages.Count == 0)
            {
                Log("Нет непустых сообщений для отправки.");
                RaiseStopped(false, "Нет текста");
                return;
            }

            int cooldownMs = (int)Math.Round(config.ChatCooldownSec * 1000m);
            int openDelayMs = Math.Max(40, config.ChatOpenDelayMs);
            int pasteDelayMs = Math.Max(40, config.ChatPasteDelayMs);
            int maxMessages = Math.Max(0, config.ChatMaxMessages);
            bool useClipboard = config.ChatUseClipboard;
            bool useJitter = config.ChatJitter;
            bool attachSquad = config.ChatAttachSquad;
            int squadSpaces = Math.Max(0, config.ChatSquadSpaces);
            int tabDelayMs = Math.Max(50, config.ChatTabDelayMs);
            int squadX = config.SquadBtnX;
            int squadY = config.SquadBtnY;
            int graceMs = fromHotkey ? 0 : 2500;

            _isRunning = true;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            Log(string.Format("Старт автопиара: кд={0:0.0} с, сообщений={1}, вставка={2}, отряд={3}",
                cooldownMs / 1000.0, messages.Count, useClipboard ? "Ctrl+V" : "Unicode",
                attachSquad ? string.Format("ДА (+{0} пробел., {1},{2})", squadSpaces, squadX, squadY) : "нет"));

            _workerThread = new Thread(() => RunLoop(
                messages, cooldownMs, openDelayMs, pasteDelayMs, maxMessages,
                useClipboard, useJitter, attachSquad, squadSpaces, tabDelayMs, squadX, squadY, graceMs, token))
            {
                IsBackground = true
            };
            _workerThread.Start();
        }

        public void Stop()
        {
            if (!_isRunning) return;
            _isRunning = false;
            if (_cts != null) _cts.Cancel();
            RaiseStep(ChatStep.Idle, "Остановлен");
            RaiseProgress(0);
            Log("Автопиар остановлен.");
            RaiseStopped(false, "Остановлен");
        }

        public static List<string> BuildMessages(string rawText, bool rotateLines)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(rawText)) return list;
            if (!rotateLines)
            {
                string single = rawText.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", Environment.NewLine).Trim();
                if (!string.IsNullOrEmpty(single)) list.Add(single);
                return list;
            }

            foreach (string line in rawText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string clean = line.Trim();
                if (!string.IsNullOrEmpty(clean)) list.Add(clean);
            }
            return list;
        }

        private void RunLoop(
            List<string> messages,
            int cooldownMs,
            int openDelayMs,
            int pasteDelayMs,
            int maxMessages,
            bool useClipboard,
            bool useJitter,
            bool attachSquad,
            int squadSpaces,
            int tabDelayMs,
            int squadX,
            int squadY,
            int graceMs,
            CancellationToken token)
        {
            int sent = 0;
            int msgIndex = 0;
            bool tabHeld = false;

            try
            {
                if (graceMs > 0)
                {
                    if (!SleepWithProgress(graceMs, ChatStep.Preparation, "Переключитесь в игру", token))
                        return;
                }

                while (!token.IsCancellationRequested)
                {
                    string textToSend = messages[msgIndex % messages.Count];
                    msgIndex++;

                    // 1. Enter -> open chat
                    RaiseStep(ChatStep.OpenChat, "Нажимаю Enter (открываю чат)...");
                    RaiseProgress(10);
                    SendVirtualKey(NativeMethods.VK_RETURN);
                    if (token.WaitHandle.WaitOne(openDelayMs)) break;

                    // 2. Paste or type text (preserving paragraphs)
                    RaiseStep(ChatStep.PasteText, "Вставляю текст с абзацами...");
                    RaiseProgress(30);
                    if (useClipboard)
                    {
                        SetClipboardTextSta(textToSend);
                        if (token.WaitHandle.WaitOne(40)) break;
                        SendCtrlV();
                    }
                    else
                    {
                        SendUnicodeString(textToSend);
                    }
                    if (token.WaitHandle.WaitOne(pasteDelayMs)) break;

                    // 3. Optional: add spaces after last char -> Hold TAB -> Click "Прикрепить приглашение в отряд" -> Release TAB
                    if (attachSquad)
                    {
                        if (squadSpaces > 0)
                        {
                            RaiseStep(ChatStep.AttachSquad, string.Format("Добавляю {0} пробел. -> TAB + отряд...", squadSpaces));
                            RaiseProgress(44);
                            bool aborted = false;
                            for (int sp = 0; sp < squadSpaces; sp++)
                            {
                                SendVirtualKey(NativeMethods.VK_SPACE);
                                if (token.WaitHandle.WaitOne(18)) { aborted = true; break; }
                            }
                            if (aborted || token.WaitHandle.WaitOne(35)) break;
                        }

                        RaiseStep(ChatStep.AttachSquad, "Зажимаю TAB -> прикрепляю отряд...");
                        RaiseProgress(56);
                        SendKeyState(NativeMethods.VK_TAB, false);
                        tabHeld = true;
                        if (token.WaitHandle.WaitOne(tabDelayMs)) break;

                        NativeMethods.SetCursorPos(squadX, squadY);
                        if (token.WaitHandle.WaitOne(60)) break;
                        SendMouseLeftClick();
                        if (token.WaitHandle.WaitOne(60)) break;

                        SendKeyState(NativeMethods.VK_TAB, true);
                        tabHeld = false;
                        if (token.WaitHandle.WaitOne(100)) break;
                    }

                    // 4. Enter -> send message
                    RaiseStep(ChatStep.SendMessage, "Отправляю (Enter)...");
                    RaiseProgress(75);
                    SendVirtualKey(NativeMethods.VK_RETURN);

                    sent++;
                    if (SentCountChanged != null) SentCountChanged(sent);
                    string preview = textToSend.Replace("\r\n", " / ").Replace("\n", " / ");
                    Log(string.Format("Отправлено #{0}: {1}", sent,
                        preview.Length > 60 ? preview.Substring(0, 60) + "..." : preview));

                    if (maxMessages > 0 && sent >= maxMessages)
                    {
                        _isRunning = false;
                        RaiseStep(ChatStep.Idle, string.Format("Готово! Отправлено: {0}", sent));
                        RaiseProgress(100);
                        Log(string.Format("Автопиар завершён по лимиту ({0}).", sent));
                        RaiseStopped(true, string.Format("Готово ({0})", sent));
                        return;
                    }

                    int actualCd = cooldownMs;
                    if (useJitter)
                    {
                        actualCd += _rng.Next(0, 1500);
                    }

                    if (!SleepWithProgress(actualCd, ChatStep.Cooldown, "КД до следующей отправки", token))
                        break;
                }
            }
            catch (Exception ex)
            {
                _isRunning = false;
                RaiseStep(ChatStep.Idle, "Ошибка автопиара");
                RaiseProgress(0);
                Log("Ошибка автопиара: " + ex.Message);
                RaiseStopped(false, "Ошибка");
            }
            finally
            {
                if (tabHeld)
                {
                    SendKeyState(NativeMethods.VK_TAB, true);
                }
            }
        }

        private static void SetClipboardTextSta(string text)
        {
            if (Application.Current != null)
            {
                Application.Current.Dispatcher.Invoke((Action)(() =>
                {
                    for (int attempt = 0; attempt < 5; attempt++)
                    {
                        try
                        {
                            Clipboard.SetDataObject(text, true);
                            return;
                        }
                        catch
                        {
                            Thread.Sleep(25);
                        }
                    }
                }));
            }
        }

        private static void SendVirtualKey(ushort vk)
        {
            ushort scan = (ushort)NativeMethods.MapVirtualKey(vk, 0);
            var inputs = new[]
            {
                new NativeMethods.INPUT
                {
                    type = NativeMethods.INPUT_KEYBOARD,
                    U = new NativeMethods.InputUnion
                    {
                        ki = new NativeMethods.KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = 0 }
                    }
                },
                new NativeMethods.INPUT
                {
                    type = NativeMethods.INPUT_KEYBOARD,
                    U = new NativeMethods.InputUnion
                    {
                        ki = new NativeMethods.KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = NativeMethods.KEYEVENTF_KEYUP }
                    }
                }
            };
            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private static void SendCtrlV()
        {
            ushort scanCtrl = (ushort)NativeMethods.MapVirtualKey(NativeMethods.VK_LCONTROL, 0);
            ushort scanV = (ushort)NativeMethods.MapVirtualKey(NativeMethods.VK_V, 0);
            int cbSize = Marshal.SizeOf(typeof(NativeMethods.INPUT));

            var ctrlDown = new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_KEYBOARD,
                U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = NativeMethods.VK_LCONTROL, wScan = scanCtrl } }
            };
            var vDown = new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_KEYBOARD,
                U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = NativeMethods.VK_V, wScan = scanV } }
            };
            var vUp = new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_KEYBOARD,
                U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = NativeMethods.VK_V, wScan = scanV, dwFlags = NativeMethods.KEYEVENTF_KEYUP } }
            };
            var ctrlUp = new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_KEYBOARD,
                U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = NativeMethods.VK_LCONTROL, wScan = scanCtrl, dwFlags = NativeMethods.KEYEVENTF_KEYUP } }
            };

            NativeMethods.SendInput(1, new[] { ctrlDown }, cbSize);
            Thread.Sleep(20);
            NativeMethods.SendInput(1, new[] { vDown }, cbSize);
            Thread.Sleep(20);
            NativeMethods.SendInput(1, new[] { vUp }, cbSize);
            Thread.Sleep(15);
            NativeMethods.SendInput(1, new[] { ctrlUp }, cbSize);
        }

        private static void SendKeyState(ushort vk, bool keyUp)
        {
            ushort scan = (ushort)NativeMethods.MapVirtualKey(vk, 0);
            uint flags = keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0;
            var input = new[]
            {
                new NativeMethods.INPUT
                {
                    type = NativeMethods.INPUT_KEYBOARD,
                    U = new NativeMethods.InputUnion
                    {
                        ki = new NativeMethods.KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = flags }
                    }
                }
            };
            NativeMethods.SendInput(1, input, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private static void SendMouseLeftClick()
        {
            int cbSize = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            var down = new[]
            {
                new NativeMethods.INPUT
                {
                    type = NativeMethods.INPUT_MOUSE,
                    U = new NativeMethods.InputUnion
                    {
                        mi = new NativeMethods.MOUSEINPUT { dwFlags = NativeMethods.MOUSEEVENTF_LEFTDOWN }
                    }
                }
            };
            var up = new[]
            {
                new NativeMethods.INPUT
                {
                    type = NativeMethods.INPUT_MOUSE,
                    U = new NativeMethods.InputUnion
                    {
                        mi = new NativeMethods.MOUSEINPUT { dwFlags = NativeMethods.MOUSEEVENTF_LEFTUP }
                    }
                }
            };
            NativeMethods.SendInput(1, down, cbSize);
            Thread.Sleep(50);
            NativeMethods.SendInput(1, up, cbSize);
        }

        private static void SendShiftEnter()
        {
            SendKeyState(NativeMethods.VK_LSHIFT, false);
            Thread.Sleep(15);
            SendVirtualKey(NativeMethods.VK_RETURN);
            Thread.Sleep(15);
            SendKeyState(NativeMethods.VK_LSHIFT, true);
            Thread.Sleep(15);
        }

        private static void SendUnicodeString(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            string normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
            int cbSize = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            var inputs = new List<NativeMethods.INPUT>(normalized.Length * 2);

            foreach (char ch in normalized)
            {
                if (ch == '\n')
                {
                    if (inputs.Count > 0)
                    {
                        NativeMethods.SendInput((uint)inputs.Count, inputs.ToArray(), cbSize);
                        inputs.Clear();
                        Thread.Sleep(20);
                    }
                    SendShiftEnter();
                    continue;
                }

                inputs.Add(new NativeMethods.INPUT
                {
                    type = NativeMethods.INPUT_KEYBOARD,
                    U = new NativeMethods.InputUnion
                    {
                        ki = new NativeMethods.KEYBDINPUT { wVk = 0, wScan = ch, dwFlags = NativeMethods.KEYEVENTF_UNICODE }
                    }
                });
                inputs.Add(new NativeMethods.INPUT
                {
                    type = NativeMethods.INPUT_KEYBOARD,
                    U = new NativeMethods.InputUnion
                    {
                        ki = new NativeMethods.KEYBDINPUT { wVk = 0, wScan = ch, dwFlags = NativeMethods.KEYEVENTF_UNICODE | NativeMethods.KEYEVENTF_KEYUP }
                    }
                });
            }

            if (inputs.Count > 0)
            {
                NativeMethods.SendInput((uint)inputs.Count, inputs.ToArray(), cbSize);
            }
        }

        private bool SleepWithProgress(int totalMs, ChatStep step, string label, CancellationToken token)
        {
            int remaining = totalMs;
            while (remaining > 0)
            {
                if (token.IsCancellationRequested) return false;
                RaiseStep(step, string.Format("{0} ({1:0.0} с)", label, Math.Ceiling(remaining / 100.0) / 10.0));
                double exactPct = totalMs > 0 ? (100.0 * (totalMs - remaining) / totalMs) : 100.0;
                RaiseExactProgress(exactPct);

                int slice = Math.Min(200, remaining);
                if (token.WaitHandle.WaitOne(slice)) return false;
                remaining -= slice;
            }
            RaiseExactProgress(100.0);
            return true;
        }

        private void RaiseStep(ChatStep step, string status)
        {
            if (StepChanged != null) StepChanged(step, status);
        }

        private void RaiseProgress(int percent)
        {
            RaiseExactProgress(percent);
        }

        private void RaiseExactProgress(double percent)
        {
            if (ExactProgressChanged != null) ExactProgressChanged(percent);
            if (ProgressChanged != null) ProgressChanged((int)Math.Round(percent));
        }

        private void Log(string msg)
        {
            if (LogMessage != null) LogMessage(msg);
        }

        private void RaiseStopped(bool completedAll, string reason)
        {
            if (Stopped != null) Stopped(completedAll, reason);
        }
    }
}
