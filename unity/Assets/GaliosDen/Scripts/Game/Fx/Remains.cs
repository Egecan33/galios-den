using System;
using GaliosDen.Game.Characters;
using UnityEngine;

namespace GaliosDen.Game.Fx
{
    /// <summary>
    /// What is left of a felled figure: its own parts fly off, fall, bounce, lie down on their flat side and
    /// sink away. No physics engine: every piece is a box that knows how far it reaches below its middle, and
    /// they all live in one array that is made once. The parts are the figure's own objects, so nothing is
    /// created when it falls and nothing is allocated while they move.
    /// </summary>
    public sealed class Remains : MonoBehaviour
    {
        private const int Most = 72;
        private const float Gravity = 15f;

        /// <summary>The share of its speed a piece keeps in a bounce, upwards and along the floor.</summary>
        private const float Bounce = 0.38f;
        private const float Slide = 0.62f;

        /// <summary>A piece that falls slower than this lands for good.</summary>
        private const float LastBounce = 1.1f;

        /// <summary>The corridor's walls, in metres from its middle line.</summary>
        private const float Wall = 2.1f;

        /// <summary>Seconds the pieces take to sink away once their time is over.</summary>
        private const float SinkSeconds = 0.4f;

        private struct Piece
        {
            public Transform Body;
            public Quaternion Turn;
            public Vector3 Scale;
            public Vector3 Middle;
            public Vector3 Half;
            public Vector3 At;
            public Vector3 Speed;
            public Vector3 Spin;
            public float Age;
            public float Life;
            public bool Rests;
        }

        private readonly Piece[] _pieces = new Piece[Most];
        private int _count;

        /// <summary>Pieces on their way or lying about.</summary>
        public int Count => _count;

        /// <summary>Pieces that have come to rest and not gone yet.</summary>
        public int Resting
        {
            get
            {
                int resting = 0;
                for (int i = 0; i < _count; i++)
                {
                    if (_pieces[i].Rests) resting++;
                }

                return resting;
            }
        }

        /// <summary>A piece met the floor: where, and how fast it fell.</summary>
        public event Action<Vector3, float> Landed;

        /// <summary>
        /// Takes <paramref name="part"/> off its figure and throws it. <paramref name="life"/> is how long it lies about.
        /// </summary>
        public void Throw(MeshRenderer part, Vector3 speed, Vector3 spin, float life)
        {
            var body = part.transform;
            var filter = part.GetComponent<MeshFilter>();
            if (_count >= Most || filter == null || filter.sharedMesh == null)
            {
                Destroy(body.gameObject);
                return;
            }

            body.SetParent(null, true);
            var box = filter.sharedMesh.bounds;
            var scale = body.localScale;
            _pieces[_count++] = new Piece
            {
                Body = body,
                Turn = body.rotation,
                Scale = scale,
                Middle = Vector3.Scale(box.center, scale),
                Half = new Vector3(Mathf.Abs(box.extents.x * scale.x), Mathf.Abs(box.extents.y * scale.y), Mathf.Abs(box.extents.z * scale.z)),
                At = body.position + body.rotation * Vector3.Scale(box.center, scale),
                Speed = speed,
                Spin = spin,
                Life = life,
            };
        }

        private void Update() => Tick(Time.deltaTime);

        /// <summary>Moves every piece by <paramref name="dt"/> seconds of game time.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            for (int i = _count - 1; i >= 0; i--)
            {
                if (!Move(ref _pieces[i], dt)) continue;
                if (_pieces[i].Body != null) Destroy(_pieces[i].Body.gameObject);
                _pieces[i] = _pieces[--_count];
                _pieces[_count] = default;
            }
        }

        /// <summary>Takes everything off the floor at once.</summary>
        public void Clear()
        {
            for (int i = 0; i < _count; i++)
            {
                if (_pieces[i].Body != null) Destroy(_pieces[i].Body.gameObject);
                _pieces[i] = default;
            }

            _count = 0;
        }

        /// <summary>One piece's step; true when it is gone.</summary>
        private bool Move(ref Piece p, float dt)
        {
            if (p.Body == null) return true;
            p.Age += dt;
            if (!p.Rests)
            {
                // Long frames in small steps, or a hitch would drop a piece through the floor.
                for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 1f / 60f) Fly(ref p, Mathf.Min(left, 1f / 60f));
            }

            float over = p.Age - p.Life;
            if (over >= SinkSeconds) return true;
            float k = over > 0f ? 1f - over / SinkSeconds : 1f;
            p.Body.localScale = p.Scale * k;
            p.Body.SetPositionAndRotation(p.At - p.Turn * (p.Middle * k) - Vector3.up * ((1f - k) * Reach(p.Turn, p.Half)), p.Turn);
            return false;
        }

        private void Fly(ref Piece p, float dt)
        {
            p.Speed.y -= Gravity * dt;
            p.At += p.Speed * dt;
            float turn = p.Spin.magnitude;
            if (turn > 1f) p.Turn = Quaternion.AngleAxis(turn * dt, p.Spin / turn) * p.Turn;
            if (Mathf.Abs(p.At.x) > Wall && p.At.x * p.Speed.x > 0f) p.Speed.x *= -Bounce;

            float low = p.At.y - Reach(p.Turn, p.Half);
            if (low > 0f) return;
            p.At.y -= low;
            if (p.Speed.y < -LastBounce)
            {
                Landed?.Invoke(p.At, -p.Speed.y);
                p.Speed = new Vector3(p.Speed.x * Slide, -p.Speed.y * Bounce, p.Speed.z * Slide);
                // It rolls the way it slides.
                p.Spin = p.Spin * 0.45f + new Vector3(p.Speed.z, 0f, -p.Speed.x) * 90f;
                return;
            }

            p.Speed.y = 0f;
            float drag = Mathf.Exp(-8f * dt);
            p.Speed.x *= drag;
            p.Speed.z *= drag;
            p.Spin *= Mathf.Exp(-14f * dt);
            var flat = Flat(p.Turn, p.Half);
            p.Turn = Quaternion.RotateTowards(p.Turn, flat, 300f * dt);
            p.At.y = Reach(p.Turn, p.Half);
            p.Rests = p.Speed.sqrMagnitude < 0.01f && Quaternion.Angle(p.Turn, flat) < 0.5f;
        }

        /// <summary>How far the piece reaches below its middle as it is turned: between a box and an egg of its size, for most parts are rounded.</summary>
        private static float Reach(Quaternion turn, Vector3 half)
        {
            float x = Mathf.Abs((turn * Vector3.right).y) * half.x;
            float y = Mathf.Abs((turn * Vector3.up).y) * half.y;
            float z = Mathf.Abs((turn * Vector3.forward).y) * half.z;
            return Mathf.Lerp(Mathf.Sqrt(x * x + y * y + z * z), x + y + z, 0.4f);
        }

        /// <summary>The nearest way to lie on a side; a broad side wins over a narrow one, and nothing long stays standing on its end.</summary>
        private static Quaternion Flat(Quaternion turn, Vector3 half)
        {
            float widest = Mathf.Max(half.x, Mathf.Max(half.y, half.z));
            var best = Vector3.up;
            float score = float.MinValue;
            for (int axis = 0; axis < 3; axis++)
            {
                var way = turn * (axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward);
                float s = Mathf.Abs(way.y) - 0.6f * half[axis] / Mathf.Max(0.001f, widest);
                if (half[axis] >= widest && half[axis] > 1.25f * Mathf.Max(half[(axis + 1) % 3], half[(axis + 2) % 3])) s -= 2f;
                if (s <= score) continue;
                score = s;
                best = way.y >= 0f ? way : -way;
            }

            return Quaternion.FromToRotation(best, Vector3.up) * turn;
        }
    }
}
