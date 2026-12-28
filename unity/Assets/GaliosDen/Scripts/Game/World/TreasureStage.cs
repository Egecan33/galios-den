using System;
using GaliosDen.Core.Gear;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.UI;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The ceremony in 3D: gold flies into the shrine's bowl, its fire takes a colour and the light climbs the arch one
    /// mark for each rarity, and the item rises out of the fire and turns in the arch. A pack rattles, its lid goes back,
    /// and its items rise the same way. The reveal (<see cref="GearReveal"/>) keeps the time and says what happens next;
    /// this moves the models, on unscaled time and without allocating per frame. Reduced motion shows every state and
    /// leaves out the flight, the spin and the camera's approach.
    /// </summary>
    public sealed class TreasureStage
    {
        private const int Coins = 14;
        private const int Shards = 12;
        private const float CoinSeconds = 0.42f;
        private const float RiseSeconds = 0.42f;
        private const float ShatterSeconds = 0.8f;

        private readonly CastBuilder _cast;
        private readonly TreasureModels _models;
        private readonly TreasureModel _model;
        private readonly Transform[] _coins = new Transform[Coins];
        private readonly float[] _coinAt = new float[Coins];
        private readonly Vector3[] _coinFrom = new Vector3[Coins];
        private readonly Transform[] _shards = new Transform[Shards];
        private readonly Vector3[] _shardWay = new Vector3[Shards];
        private readonly Vector3[] _fireSize;
        private readonly Vector3[] _candleSize;
        private readonly Vector3 _stepSize;
        private readonly Vector3 _keySize;
        private readonly float[] _stepLit = { -1f, -1f, -1f, -1f, -1f };
        private readonly Renderer _halo;

        private float _time;
        private int _coming;
        private float _flare;
        private float _power;
        private float _powerTo;
        private Color _colour = Palette.Torch;
        private Color _colourTo = Palette.Torch;
        private float _near;
        private float _nearTo;
        private float _rattle;
        private float _lid;
        private float _lidTo;
        private float _lidSpeed;
        private Transform _next;
        private GearItem _nextItem;
        private Transform _item;
        private float _itemAge;
        private float _itemLeaves = -1f;
        private float _yaw;
        private float _shatter = -1f;
        private float _low;

        internal TreasureStage(Transform parent, CastBuilder cast, TreasureModels models, PackId? pack)
        {
            _cast = cast;
            _models = models;
            _model = pack.HasValue ? models.Pack(parent, pack.Value) : models.Shrine(parent);
            Root = _model.Root;
            _fireSize = new Vector3[_model.Fire.Count];
            for (int i = 0; i < _fireSize.Length; i++) _fireSize[i] = _model.Fire[i].transform.localScale;
            _candleSize = new Vector3[_model.Candles.Count];
            for (int i = 0; i < _candleSize.Length; i++) _candleSize[i] = _model.Candles[i].localScale;
            if (_model.Steps.Count > 0)
            {
                _stepSize = _model.Steps[0][0].transform.localScale;
                _keySize = _model.Steps[_model.Steps.Count - 1][0].transform.localScale;
            }

            _halo = models.Glow(Root, _model.Hover + new Vector3(0f, 0f, -0.2f), new Vector2(2f, 2f), Color.clear);
            for (int i = 0; i < Coins && !pack.HasValue; i++)
            {
                _coins[i] = models.Coin(Root);
                _coins[i].gameObject.SetActive(false);
            }

            for (int i = 0; i < Shards; i++)
            {
                _shards[i] = models.Shard(Root);
                _shards[i].gameObject.SetActive(false);
                float a = i * Mathf.PI * 2f / Shards;
                _shardWay[i] = new Vector3(Mathf.Cos(a) * (0.7f + 0.3f * (i % 3)), Mathf.Sin(a) * 0.8f + 0.5f, 0.25f * (i % 2));
            }
        }

        public Transform Root { get; }

        /// <summary>The colour on the edges of everything, and how strongly.</summary>
        public Color Tint => _colour;

        public float TintStrength => 0.5f + 0.9f * _power;

        /// <summary>The item in the air now, if any.</summary>
        public GearItem Showing { get; private set; }

        /// <summary>How many of the five marks are lit.</summary>
        public int Lit
        {
            get
            {
                int lit = 0;
                for (int i = 0; i < _stepLit.Length; i++) if (_stepLit[i] >= 0f) lit++;
                return lit;
            }
        }

        /// <summary>Coins still in the air or waiting to fly.</summary>
        public int CoinsComing => _coming;

        /// <summary>Raised as each coin lands in the bowl.</summary>
        public event Action CoinLanded;

        /// <summary>Raised when something was added to the scene, so the photographer can put it on his layer.</summary>
        internal Action<Transform> Added;

        /// <summary>What the camera looks at now, and half the height it sees there.</summary>
        internal void Frame(out Vector3 aim, out float half)
        {
            float k = Eases.Apply(Ease.InOutCubic, _near);
            float top = Mathf.Max(_model.Height, _model.Lid != null ? _model.Hover.y + 0.4f : 0f);
            var wide = new Vector3(0f, top * 0.5f, 0f);
            aim = Root.position + Vector3.Lerp(wide, _model.Hover + Vector3.down * 0.08f, k);
            half = Mathf.Lerp(Mathf.Max(top * 0.62f, 1.6f), 1.16f, k);
        }

        // ---------- What happens ----------

        /// <summary>Gold flies in from above, <paramref name="coins"/> of it, all landed after <paramref name="seconds"/>.</summary>
        public void Offer(int coins, float seconds)
        {
            if (_coins[0] == null) return;
            _coming = Mathf.Min(coins, Coins);
            if (Motion.Reduced)
            {
                _coming = 0;
                _flare = 1f;
                return;
            }

            for (int i = 0; i < _coming; i++)
            {
                float a = i * 2.39996f;
                _coinAt[i] = _time + (seconds - CoinSeconds) * (_coming > 1 ? i / (_coming - 1f) : 0f);
                _coinFrom[i] = new Vector3(Mathf.Cos(a) * 0.9f, 3.5f + 0.25f * (i % 3), 1.1f + 0.4f * Mathf.Sin(a));
            }
        }

        /// <summary>The light goes one step up: the fire takes this rarity's colour, and its marks light.</summary>
        public void Climb(GearRarity rarity, Color colour)
        {
            _colourTo = colour;
            _powerTo = 0.35f + 0.16f * (int)rarity;
            _flare = Mathf.Max(_flare, 0.5f);
            int step = (int)rarity;
            if (step < _stepLit.Length) _stepLit[step] = _time;
        }

        /// <summary>The marks go out and the fire is only a fire again.</summary>
        public void Rest()
        {
            for (int i = 0; i < _stepLit.Length; i++) _stepLit[i] = -1f;
            _colourTo = Palette.Torch;
            _powerTo = _model.Lid != null ? 0.3f : 0f;
        }

        public void Rattle(float strength) => _rattle = Motion.Reduced ? 0f : strength;

        /// <summary>The lid goes back and stays open; the light inside comes out.</summary>
        public void Open()
        {
            _lidTo = 1f;
            _rattle = 0f;
            _powerTo = 0.3f;
            if (!Motion.Reduced) return;
            _lid = 1f;
        }

        /// <summary>Builds the item that comes next, unseen, so that its rising costs nothing.</summary>
        public void Prepare(GearItem item)
        {
            if (_nextItem == item) return;
            Drop(ref _next);
            _nextItem = item;
            _next = _cast.Heroes.BuildGearProp(Root, item).transform;
            _next.gameObject.SetActive(false);
            Added?.Invoke(_next);
        }

        /// <summary>The prepared item rises and turns in the light.</summary>
        public void Raise(GearItem item)
        {
            Prepare(item);
            Drop(ref _item);
            _item = _next;
            _next = null;
            _nextItem = null;
            Showing = item;
            _itemAge = 0f;
            _itemLeaves = -1f;
            _yaw = Motion.Reduced ? 0f : -260f;
            _item.gameObject.SetActive(true);
            _flare = 1.6f;
            _nearTo = 1f;
            if (Motion.Reduced) _near = _low = 1f;
            PutShardsAway();
            PlaceItem(0f);
        }

        /// <summary>A copy of something owned breaks into shards in the air.</summary>
        public void Shatter()
        {
            Drop(ref _item);
            Showing = null;
            _shatter = 0f;
            _colourTo = Palette.GalioSigil;
            for (int i = 0; i < Shards; i++) _shards[i].gameObject.SetActive(true);
        }

        /// <summary>The item leaves; <paramref name="more"/> when another follows, so the camera stays halfway near.</summary>
        public void TakeAway(bool more)
        {
            if (_item != null) _itemLeaves = 0f;
            Showing = null;
            _nearTo = more ? 0.45f : 0f;
            if (Motion.Reduced) _near = _nearTo;
            Rest();
        }

        // ---------- Every frame ----------

        internal void Tick(float dt)
        {
            bool still = Motion.Reduced;
            _time += dt;
            _colour = Color.Lerp(_colour, _colourTo, 1f - Mathf.Exp(-12f * dt));
            _power = Mathf.Lerp(_power, _powerTo, 1f - Mathf.Exp(-9f * dt));
            _near = Mathf.MoveTowards(_near, _nearTo, dt / 0.55f);
            _flare = Mathf.Max(0f, _flare - dt * 2.4f);
            // The fire bows under the item, so the item stands clear of it.
            _low = Mathf.MoveTowards(_low, _item != null && _itemAge > 0.12f ? 1f : 0f, dt / 0.25f);
            TickCoins();
            TickFire(still);
            TickSteps(still);
            TickLid(dt, still);
            if (_item != null)
            {
                _itemAge += dt;
                PlaceItem(dt);
            }

            if (_shatter >= 0f) TickShards(dt, still);
            float held = _item != null ? Mathf.Clamp01(_itemAge / 0.3f) : 0f;
            _models.Tint(_halo, _colour.WithAlpha(0.38f * held));
        }

        private void TickCoins()
        {
            if (_coming == 0) return;
            int left = 0;
            for (int i = 0; i < Coins; i++)
            {
                if (_coins[i] == null || _coinAt[i] < 0f || i >= _coming) continue;
                float t = (_time - _coinAt[i]) / CoinSeconds;
                if (t >= 1f)
                {
                    _coins[i].gameObject.SetActive(false);
                    _coinAt[i] = -1f;
                    _flare = Mathf.Max(_flare, 0.7f);
                    CoinLanded?.Invoke();
                    continue;
                }

                left++;
                if (t < 0f) continue;
                if (!_coins[i].gameObject.activeSelf) _coins[i].gameObject.SetActive(true);
                // Thrown: over the top of its arc, then down into the bowl ever faster.
                var at = Vector3.Lerp(_coinFrom[i], _model.Mouth, t);
                at.y = Mathf.Lerp(_coinFrom[i].y, _model.Mouth.y, t * t) + Mathf.Sin(t * Mathf.PI) * 0.25f;
                _coins[i].localPosition = at;
                _coins[i].localRotation = Quaternion.Euler(t * 700f + i * 40f, i * 77f, t * 420f);
                _coins[i].localScale = Vector3.one * (1.15f - 0.35f * t);
            }

            if (left == 0) _coming = 0;
        }

        private void TickFire(bool still)
        {
            float p = Mathf.Clamp01(_power * 1.6f);
            for (int i = 0; i < _model.Fire.Count; i++)
            {
                int layer = _model.FireLayer[i];
                float lick = still ? 0f : Mathf.Sin(_time * (8f + i * 1.9f) + i * 2f) * 0.09f + Mathf.Sin(_time * (15f + i * 2.3f)) * 0.05f;
                float tall = (1f + 0.55f * _power + 0.5f * _flare + lick) * (1f - 0.6f * _low);
                float wide = 1f + 0.12f * _power + 0.16f * _flare - lick * 0.5f;
                var size = _fireSize[i];
                _model.Fire[i].transform.localScale = new Vector3(size.x * wide, size.y * tall, size.z * wide);
                var own = layer == 0 ? Palette.Flame : layer == 1 ? Palette.Torch : new Color(1f, 0.95f, 0.77f);
                _models.Tint(_model.Fire[i], Color.Lerp(own, Color.Lerp(_colour, Color.white, layer == 0 ? 0.05f : layer == 1 ? 0.45f : 0.85f), p));
            }

            for (int i = 0; i < _model.Candles.Count; i++)
            {
                float lick = still ? 0f : Mathf.Sin(_time * (7f + i) + i * 1.7f) * 0.12f;
                var size = _candleSize[i];
                _model.Candles[i].localScale = new Vector3(size.x, size.y * (1f + lick), size.z);
            }

            if (_model.Light == null) return;
            float open = _model.Lid != null ? _lid : 1f;
            var glow = Color.Lerp(Palette.Ember, _colour, p);
            _models.Tint(_model.Light, glow.WithAlpha(Mathf.Clamp01(open * (0.16f + 0.3f * _power + 0.16f * _flare))));
        }

        private void TickSteps(bool still)
        {
            for (int s = 0; s < _model.Steps.Count; s++)
            {
                bool lit = _stepLit[s] >= 0f;
                float age = lit ? _time - _stepLit[s] : 1f;
                float flash = lit ? Mathf.Clamp01(1f - age / 0.35f) : 0f;
                var own = GearLook.ColorOf((GearRarity)s);
                var colour = lit ? Color.Lerp(Color.Lerp(own, Color.white, 0.15f), Color.white, flash) : Color.Lerp(TreasureModels.Unlit, own, 0.22f);
                var size = s == _model.Steps.Count - 1 ? _keySize : _stepSize;
                float grow = still ? 1f : 1f + 0.7f * flash;
                for (int i = 0; i < _model.Steps[s].Length; i++)
                {
                    var mark = _model.Steps[s][i];
                    mark.transform.localScale = size * grow;
                    _models.Tint(mark, colour);
                }
            }
        }

        private void TickLid(float dt, bool still)
        {
            if (_model.Lid == null) return;
            if (!still)
            {
                // A spring that overshoots once: the lid is heavy.
                _lidSpeed += ((_lidTo - _lid) * 90f - _lidSpeed * 9f) * dt;
                _lid += _lidSpeed * dt;
            }

            float jolt = _rattle > 0f ? Mathf.Abs(Mathf.Sin(_time * 34f)) * _rattle : 0f;
            _rattle = Mathf.Max(0f, _rattle - dt * 2.2f);
            _model.Lid.localRotation = Quaternion.Euler(-_model.LidOpens * _lid - jolt * 9f, 0f, 0f);
            Root.localRotation = Quaternion.Euler(0f, 0f, still ? 0f : Mathf.Sin(_time * 41f) * _rattle * 2.4f);
        }

        private void PlaceItem(float dt)
        {
            bool still = Motion.Reduced;
            float t = still ? 1f : Mathf.Clamp01(_itemAge / RiseSeconds);
            float rise = Eases.Apply(Ease.OutBack, t);
            var at = Vector3.LerpUnclamped(_model.Mouth, _model.Hover, rise);
            float size = Mathf.LerpUnclamped(0.12f, 1f, Mathf.Min(1.06f, rise));
            if (!still)
            {
                at.y += Mathf.Sin(_time * 1.9f) * 0.025f * t;
                // It comes up spinning and settles into a slow turn.
                _yaw += dt * Mathf.Lerp(620f, 26f, Eases.Apply(Ease.OutCubic, Mathf.Clamp01(_itemAge / 0.7f)));
            }

            if (_itemLeaves >= 0f)
            {
                _itemLeaves += dt;
                size *= Mathf.Clamp01(1f - _itemLeaves / 0.14f);
            }

            _item.localPosition = at;
            _item.localScale = Vector3.one * Mathf.Max(0.001f, size);
            _item.localRotation = Quaternion.Euler(0f, still ? -18f : _yaw, 0f);
            if (_itemLeaves < 0.14f) return;
            Drop(ref _item);
            _itemLeaves = -1f;
        }

        private void TickShards(float dt, bool still)
        {
            _shatter += dt / ShatterSeconds;
            if (_shatter >= 1f)
            {
                PutShardsAway();
                return;
            }

            for (int i = 0; i < Shards; i++)
            {
                float t = still ? 0.45f : _shatter;
                float fly = Eases.Apply(Ease.OutCubic, t);
                _shards[i].localPosition = _model.Hover + _shardWay[i] * (fly * 0.85f) + Vector3.down * (0.9f * t * t);
                _shards[i].localScale = new Vector3(0.12f, 0.24f, 0.12f) * (1f - _shatter * _shatter) * (0.8f + 0.2f * (i % 3));
                _shards[i].localRotation = Quaternion.Euler(i * 50f + t * 300f, i * 30f, i * 90f + t * 200f);
            }
        }

        private void PutShardsAway()
        {
            if (_shatter < 0f) return;
            _shatter = -1f;
            for (int i = 0; i < Shards; i++) _shards[i].gameObject.SetActive(false);
        }

        private static void Drop(ref Transform item)
        {
            if (item == null) return;
            // The baked mesh goes with its object (see BakedMesh).
            item.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(item.gameObject);
            item = null;
        }
    }
}
