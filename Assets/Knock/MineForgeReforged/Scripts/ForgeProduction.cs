using System;

namespace Knock.MineForgeReforged
{
    // Independent of UnityEngine so production rules can be reused in your game.
    [Serializable]
    public sealed class ForgeProduction
    {
        public int Ore { get; private set; }
        public int Coal { get; private set; }
        public int Wood { get; private set; }
        public int Ingots { get; private set; }
        public int HotBlades { get; private set; }
        public int FinishedBlades { get; private set; }
        public int ActiveStage { get; private set; }
        public double Elapsed { get; private set; }
        public bool IsBusy { get { return ActiveStage >= 0; } }
        public double Duration { get { return ActiveStage == 0 ? 1.0 : ActiveStage == 1 ? 2.0 : ActiveStage == 2 ? 1.6 : 1.2; } }
        public double Progress { get { return IsBusy ? Math.Min(1.0, Elapsed / Duration) : 0.0; } }
        public string Message { get; private set; }

        public ForgeProduction() { Reset(); }
        public void Reset()
        {
            Ore = 0; Coal = 8; Wood = 8; Ingots = 0; HotBlades = 0; FinishedBlades = 0;
            ActiveStage = -1; Elapsed = 0; Message = "Ready. Mine ore to begin.";
        }
        public bool CanStart(int stage)
        {
            if (IsBusy || stage < 0 || stage > 3) return false;
            if (stage == 1) return Ore >= 2 && Coal >= 1;
            if (stage == 2) return Ingots >= 1 && Wood >= 1;
            if (stage == 3) return HotBlades >= 1;
            return true;
        }
        public bool TryStart(int stage)
        {
            if (!CanStart(stage)) return false;
            if (stage == 1) { Ore -= 2; Coal--; }
            if (stage == 2) { Ingots--; Wood--; }
            if (stage == 3) HotBlades--;
            ActiveStage = stage; Elapsed = 0;
            Message = new[] { "Mining iron ore...", "Smelting an iron ingot...", "Forging a hot blade...", "Quenching and finishing..." }[stage];
            return true;
        }
        // Complete a single job per tick; excess time is not applied to a new job.
        public bool Tick(double deltaSeconds)
        {
            if (!IsBusy || double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds <= 0) return false;
            Elapsed = Math.Min(Duration, Elapsed + deltaSeconds);
            if (Elapsed < Duration) return false;
            int completed = ActiveStage;
            if (completed == 0) Ore += 2;
            if (completed == 1) Ingots++;
            if (completed == 2) HotBlades++;
            if (completed == 3) FinishedBlades++;
            ActiveStage = -1; Elapsed = 0;
            Message = new[] { "+2 iron ore", "+1 iron ingot", "+1 hot blade", "+1 finished sword" }[completed];
            return true;
        }
    }
}
