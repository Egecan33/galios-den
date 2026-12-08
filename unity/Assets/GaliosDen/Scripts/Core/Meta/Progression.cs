using System;
using GaliosDen.Core.Model;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;

namespace GaliosDen.Core.Meta
{
    public enum UpgradeType
    {
        Sword,
        Heart,
        Flask,
    }

    /// <summary>
    /// Plain serialisable state. Public fields on purpose: Unity's JsonUtility
    /// and System.Text.Json both read them without attributes.
    /// </summary>
    [Serializable]
    public sealed class ProgressionSnapshot
    {
        public int version = 1;
        public int wallet;
        public int bestScore;
        public int deepestFloor;
        public int runs;
        public int swordLevel;
        public int heartLevel;
        public int flaskLevel;
        public bool tutorialDone;
        public bool reducedMotion;
        public bool muted;
    }

    /// <summary>Everything that survives between runs: gold, records and upgrades.</summary>
    public sealed class Progression
    {
        private readonly ProgressionSnapshot _state;

        public Progression(ProgressionSnapshot state = null)
        {
            _state = state ?? new ProgressionSnapshot();
        }

        public event Action Changed;

        public int Wallet => _state.wallet;

        public int BestScore => _state.bestScore;

        public int DeepestFloor => _state.deepestFloor;

        public int Runs => _state.runs;

        public bool TutorialDone
        {
            get => _state.tutorialDone;
            set => Set(ref _state.tutorialDone, value);
        }

        public bool ReducedMotion
        {
            get => _state.reducedMotion;
            set => Set(ref _state.reducedMotion, value);
        }

        public bool Muted
        {
            get => _state.muted;
            set => Set(ref _state.muted, value);
        }

        public ProgressionSnapshot Snapshot => _state;

        public int Level(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Sword: return _state.swordLevel;
                case UpgradeType.Heart: return _state.heartLevel;
                case UpgradeType.Flask: return _state.flaskLevel;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        public bool IsMaxed(UpgradeType type) => Level(type) >= Balance.UpgradeMaxLevel(type);

        /// <summary>Price of the next level, or null when the upgrade is maxed.</summary>
        public int? NextCost(UpgradeType type) => IsMaxed(type) ? (int?)null : Balance.UpgradeCost(Level(type));

        public bool CanBuy(UpgradeType type)
        {
            int? cost = NextCost(type);
            return cost.HasValue && cost.Value <= _state.wallet;
        }

        public bool TryBuy(UpgradeType type)
        {
            if (!CanBuy(type)) return false;

            _state.wallet -= NextCost(type).Value;
            switch (type)
            {
                case UpgradeType.Sword: _state.swordLevel++; break;
                case UpgradeType.Heart: _state.heartLevel++; break;
                case UpgradeType.Flask: _state.flaskLevel++; break;
            }

            Changed?.Invoke();
            return true;
        }

        public HeroLoadout CreateLoadout() =>
            new HeroLoadout(
                Balance.BaseMaxHp + Balance.HeartHpPerLevel * _state.heartLevel,
                Balance.StartingHealthPotions + _state.flaskLevel,
                _state.swordLevel);

        /// <summary>Records a finished run. Returns true when it set a new best score.</summary>
        public bool Record(RunResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));

            _state.runs++;
            _state.wallet += result.GoldBanked;
            _state.deepestFloor = Math.Max(_state.deepestFloor, result.Floor);
            bool best = result.GoldBanked > _state.bestScore;
            if (best) _state.bestScore = result.GoldBanked;
            Changed?.Invoke();
            return best;
        }

        private void Set(ref bool field, bool value)
        {
            if (field == value) return;
            field = value;
            Changed?.Invoke();
        }
    }
}
