using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace StalcraftAuctionHelper
{
    public enum AuctionStep
    {
        Idle,
        Preparation,
        ClickSend,
        WaitOk,
        ClickOk,
        Cooldown
    }

    public sealed class AuctionClickerEngine
    {
        private readonly Random _rng = new Random();
        private Thread _workerThread;
        private CancellationTokenSource _cts;
        private volatile bool _isRunning;

        public bool IsRunning { get { return _isRunning; } }

        public event Action<AuctionStep, string> StepChanged;
        public event Action<int> ProgressChanged;
        public event Action<double> ExactProgressChanged;
        public event Action<int> CycleCompleted;
        public event Action<string> LogMessage;
        public event Action<bool, string> Stopped;

        public void Start(AppConfig config, bool fromHotkey)
        {
            if (_isRunning) return;

            int sendX = config.SendX;
            int sendY = config.SendY;
            int okX = config.OkX;
            int okY = config.OkY;
            int okDelayMs = (int)Math.Round(config.OkDelaySec * 1000m);
            int cycleDelayMs = (int)Math.Round(config.CycleDelaySec * 1000m);
            int maxCycles = config.MaxCycles;
            bool useJitter = config.UseJitter;
            int graceMs = fromHotkey ? 0 : 2000;

            _isRunning = true;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            Log(string.Format("Старт: Отправить=({0},{1}), Ок=({2},{3}), пауза={4}мс, цикл={5}мс",
                sendX, sendY, okX, okY, okDelayMs, cycleDelayMs));

            _workerThread = new Thread(() => RunLoop(
                sendX, sendY, okX, okY, okDelayMs, cycleDelayMs, maxCycles, useJitter, graceMs, token))
            {
                IsBackground = true
            };
            _workerThread.Start();
        }

        public void Stop()
        {
            if (!_isRunning) return;
            _isRunning = false;
            if (_cts != null)
            {
                _cts.Cancel();
            }
            RaiseStep(AuctionStep.Idle, "Остановлен");
            RaiseProgress(0);
            Log("Остановлено пользователем.");
            RaiseStopped(false, "Остановлен");
        }

        private void RunLoop(
            int sendX, int sendY,
            int okX, int okY,
            int okDelayMs, int cycleDelayMs,
            int maxCycles, bool useJitter,
            int graceMs, CancellationToken token)
        {
            int cycles = 0;

            try
            {
                if (graceMs > 0)
                {
                    if (!SleepWithProgress(graceMs, AuctionStep.Preparation, "Переключитесь в игру", token))
                        return;
                }

                while (!token.IsCancellationRequested)
                {
                    RaiseStep(AuctionStep.ClickSend, "Нажимаю «Отправить»...");
                    RaiseProgress(10);
                    PerformClick(sendX, sendY, useJitter, token);
                    if (token.IsCancellationRequested) break;

                    if (!SleepWithProgress(okDelayMs, AuctionStep.WaitOk, "Жду окно «Ок»", token))
                        break;

                    RaiseStep(AuctionStep.ClickOk, "Нажимаю «Ок»...");
                    RaiseProgress(30);
                    PerformClick(okX, okY, useJitter, token);
                    if (token.IsCancellationRequested) break;

                    cycles++;
                    if (CycleCompleted != null) CycleCompleted(cycles);

                    if (maxCycles > 0 && cycles >= maxCycles)
                    {
                        _isRunning = false;
                        RaiseStep(AuctionStep.Idle, string.Format("Готово! Циклов: {0}", cycles));
                        RaiseProgress(100);
                        Log(string.Format("Завершено по лимиту ({0} циклов).", cycles));
                        RaiseStopped(true, string.Format("Готово ({0} циклов)", cycles));
                        return;
                    }

                    int actualCooldown = cycleDelayMs;
                    if (useJitter)
                    {
                        actualCooldown += _rng.Next(-150, 250);
                        if (actualCooldown < 200) actualCooldown = 200;
                    }

                    if (!SleepWithProgress(actualCooldown, AuctionStep.Cooldown, "Ожидание повтора", token))
                        break;
                }
            }
            catch (Exception ex)
            {
                _isRunning = false;
                RaiseStep(AuctionStep.Idle, "Ошибка выполнения");
                RaiseProgress(0);
                Log("Ошибка: " + ex.Message);
                RaiseStopped(false, "Ошибка");
            }
        }

        private void PerformClick(int x, int y, bool useJitter, CancellationToken token)
        {
            int targetX = x + (useJitter ? _rng.Next(-2, 3) : 0);
            int targetY = y + (useJitter ? _rng.Next(-2, 3) : 0);

            NativeMethods.SetCursorPos(targetX, targetY);
            if (token.WaitHandle.WaitOne(60)) return;

            var down = new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_MOUSE,
                U = new NativeMethods.InputUnion
                {
                    mi = new NativeMethods.MOUSEINPUT { dwFlags = NativeMethods.MOUSEEVENTF_LEFTDOWN }
                }
            };

            var up = new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_MOUSE,
                U = new NativeMethods.InputUnion
                {
                    mi = new NativeMethods.MOUSEINPUT { dwFlags = NativeMethods.MOUSEEVENTF_LEFTUP }
                }
            };

            int cbSize = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            NativeMethods.SendInput(1, new[] { down }, cbSize);
            if (token.WaitHandle.WaitOne(50))
            {
                NativeMethods.SendInput(1, new[] { up }, cbSize);
                return;
            }
            NativeMethods.SendInput(1, new[] { up }, cbSize);
        }

        private bool SleepWithProgress(int totalMs, AuctionStep step, string label, CancellationToken token)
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

        private void RaiseStep(AuctionStep step, string status)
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
