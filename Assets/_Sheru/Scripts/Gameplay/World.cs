using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sheru
{
    public enum ObstacleType { Cone, Camel, PoliceCar, Chappal }

    public class Obstacle : MonoBehaviour
    {
        public ObstacleType Type;
        public int Lane;
        public Vector3 HalfSize;      // collision half extents
        public float CenterY;         // collision box centre height
        public bool IsPlatform;       // you can land & run on top (police car roof)
        public float ExtraSpeed;      // moves towards the player on its own (chappals, oncoming cars)
        public bool Passed;
        public Renderer RedLight, BlueLight;
        public Transform Spin;
        float _t;

        public float Top => CenterY + HalfSize.y;

        public void Animate(float dt)
        {
            _t += dt;
            if (RedLight != null)
            {
                bool on = Mathf.Repeat(_t * 4f, 1f) < 0.5f;
                RedLight.enabled = on;
                BlueLight.enabled = !on;
            }
            if (Spin != null)
            {
                if (Type == ObstacleType.Chappal) Spin.localRotation = Quaternion.Euler(_t * 720f, _t * 90f, 20f);
            }
            if (Type == ObstacleType.Camel && Spin != null)
                Spin.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(_t * 4f)) * 0.06f, 0);
        }
    }

    public class Coin : MonoBehaviour
    {
        public Transform Spin;
        public void Animate(float t) { if (Spin) Spin.localRotation = Quaternion.Euler(0, t * 220f, 0); }
    }

    /// <summary>
    /// The endless world. Objects scroll towards the player (who stays at z = 0) on three parallax layers:
    ///   Track  (x1.00): road, sidewalks, palms, lamps, side buildings, obstacles, coins
    ///   Mid    (x0.35): hazy tower blocks
    ///   Far    (x0.008, own camera without fog): Kuwait Towers + city skyline + Gulf
    /// The sky is a procedural sunset skybox.
    /// </summary>
    public class World : MonoBehaviour
    {
        public const int SkylineLayer = 30;
        const float SpawnAhead = 150f;
        const float RecycleBehind = -14f;
        const float RebaseDistance = 2000f;

        Transform _track, _mid, _far;
        readonly List<Transform> _roadSegs = new List<Transform>();
        float _roadEndLocalZ;
        readonly List<Transform> _sideBuildings = new List<Transform>();
        readonly float[] _sideEndLocalZ = new float[2];
        readonly List<Transform> _midBlocks = new List<Transform>();

        readonly Dictionary<ObstacleType, Stack<Obstacle>> _obstaclePool = new Dictionary<ObstacleType, Stack<Obstacle>>();
        readonly Stack<Coin> _coinPool = new Stack<Coin>();
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public readonly List<Coin> Coins = new List<Coin>();

        float _cursorLocalZ;      // where the next pattern is placed (track-local)
        System.Random _rng = new System.Random();
        float _time;
        float _farTravel;

        public event Action<Obstacle> ObstaclePassed;
        public float Distance { get; private set; }

        float TrackZ => _track.localPosition.z;
        float LocalAhead(float worldZ) => worldZ - TrackZ;

        // ================================================================ build
        public void Build()
        {
            _track = new GameObject("Track").transform; _track.SetParent(transform, false);
            _mid = new GameObject("MidLayer").transform; _mid.SetParent(transform, false);
            _far = new GameObject("FarLayer").transform; _far.SetParent(transform, false);

            // Road
            for (int i = 0; i < 10; i++)
            {
                var seg = ModelFactory.RoadSegment(_track, i).transform;
                seg.localPosition = new Vector3(0, 0, (i - 1) * ModelFactory.SegmentLength);
                _roadSegs.Add(seg);
            }
            _roadEndLocalZ = 9 * ModelFactory.SegmentLength;

            // Side buildings (both sides)
            var rng = new System.Random(1234);
            for (int side = 0; side < 2; side++)
            {
                float z = -20f;
                for (int i = 0; i < 13; i++)
                {
                    var b = ModelFactory.Building(_track, rng).transform;
                    float depth = b.GetComponentInChildren<Renderer>().bounds.size.z;
                    PlaceSideBuilding(b, side, ref z, depth, rng);
                    _sideBuildings.Add(b);
                }
                _sideEndLocalZ[side] = z;
            }

            // Mid parallax layer
            var dusk = new[] { Gfx.Hex("#B98A9A"), Gfx.Hex("#A57F98"), Gfx.Hex("#C39B92"), Gfx.Hex("#9C86A6") };
            for (int i = 0; i < 18; i++)
            {
                var b = ModelFactory.Silhouette(_mid, rng, dusk[i % dusk.Length]).transform;
                int side = i % 2 == 0 ? -1 : 1;
                b.localPosition = new Vector3(side * (38 + (float)rng.NextDouble() * 40), 0, -20 + i * 18f);
                _midBlocks.Add(b);
            }

            // Far skyline on its own layer (rendered by the no-fog sky camera)
            var sky = ModelFactory.KuwaitSkyline(_far);
            sky.transform.localPosition = new Vector3(0, -2, 460);
            SetLayerRecursive(sky, SkylineLayer);

            // Pools
            foreach (ObstacleType t in Enum.GetValues(typeof(ObstacleType))) _obstaclePool[t] = new Stack<Obstacle>();
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
        }

        void PlaceSideBuilding(Transform b, int side, ref float z, float depth, System.Random rng)
        {
            float x = (side == 0 ? -1 : 1) * (11.5f + (float)rng.NextDouble() * 3f);
            b.localPosition = new Vector3(x, 0, z + depth / 2f);
            z += depth + 1f + (float)rng.NextDouble() * 5f;
        }

        // ================================================================ run lifecycle
        public void ResetRun(int seed)
        {
            _rng = new System.Random(seed);
            ClearAll();
            Distance = 0;
            _cursorLocalZ = LocalAhead(45f); // a free runway at the start
        }

        public void ClearAll()
        {
            for (int i = Obstacles.Count - 1; i >= 0; i--) Despawn(Obstacles[i]);
            for (int i = Coins.Count - 1; i >= 0; i--) Despawn(Coins[i]);
        }

        /// <summary>Removes obstacles close in front of the player (used on revive).</summary>
        public void ClearAhead(float range)
        {
            for (int i = Obstacles.Count - 1; i >= 0; i--)
                if (Obstacles[i].transform.position.z < range) Despawn(Obstacles[i]);
            _cursorLocalZ = Mathf.Max(_cursorLocalZ, LocalAhead(range));
        }

        // ================================================================ tick
        public void Tick(float dt, float speed, bool spawn, float difficulty)
        {
            _time += dt;
            float move = speed * dt;
            Distance += spawn ? move : 0f;

            _track.localPosition += Vector3.back * move;
            _mid.localPosition += Vector3.back * (move * 0.35f);
            _farTravel = Mathf.Min(_farTravel + move * 0.008f, 140f);
            _far.localPosition = new Vector3(0, 0, -_farTravel);

            RecycleRoad();
            RecycleSides();
            RecycleMid();

            // moving obstacles & animation
            for (int i = Obstacles.Count - 1; i >= 0; i--)
            {
                var o = Obstacles[i];
                if (o.ExtraSpeed > 0) o.transform.localPosition += Vector3.back * (o.ExtraSpeed * dt);
                o.Animate(dt);
                float wz = o.transform.position.z;
                if (!o.Passed && wz + o.HalfSize.z < -0.6f) { o.Passed = true; ObstaclePassed?.Invoke(o); }
                if (wz < RecycleBehind) Despawn(o);
            }
            for (int i = Coins.Count - 1; i >= 0; i--)
            {
                Coins[i].Animate(_time);
                if (Coins[i].transform.position.z < RecycleBehind) Despawn(Coins[i]);
            }

            if (spawn)
                while (_cursorLocalZ < LocalAhead(SpawnAhead))
                    SpawnPattern(speed, difficulty);
            else
                _cursorLocalZ = Mathf.Max(_cursorLocalZ, LocalAhead(SpawnAhead));

            if (TrackZ < -RebaseDistance) Rebase();
        }

        void RecycleRoad()
        {
            foreach (var s in _roadSegs)
                if (s.position.z + ModelFactory.SegmentLength < RecycleBehind)
                {
                    s.localPosition = new Vector3(0, 0, _roadEndLocalZ);
                    _roadEndLocalZ += ModelFactory.SegmentLength;
                }
        }

        void RecycleSides()
        {
            foreach (var b in _sideBuildings)
            {
                float depth = 16f;
                if (b.position.z + depth < RecycleBehind - 10f)
                {
                    int side = b.localPosition.x < 0 ? 0 : 1;
                    float z = _sideEndLocalZ[side];
                    var r = b.GetComponentInChildren<Renderer>();
                    PlaceSideBuilding(b, side, ref z, r != null ? r.bounds.size.z : 12f, _rng);
                    _sideEndLocalZ[side] = z;
                }
            }
        }

        void RecycleMid()
        {
            foreach (var b in _midBlocks)
                if (b.position.z < -60f)
                    b.localPosition += Vector3.forward * (18f * _midBlocks.Count);
        }

        void Rebase()
        {
            float shift = RebaseDistance;
            _track.localPosition += Vector3.forward * shift;
            foreach (Transform c in _track) c.localPosition += Vector3.back * shift;
            _roadEndLocalZ -= shift;
            _sideEndLocalZ[0] -= shift;
            _sideEndLocalZ[1] -= shift;
            _cursorLocalZ -= shift;
            // mid layer
            _mid.localPosition += Vector3.forward * shift;
            foreach (Transform c in _mid) c.localPosition += Vector3.back * shift;
        }

        // ================================================================ patterns
        void SpawnPattern(float speed, float d)
        {
            float z = _cursorLocalZ;
            float reaction = Mathf.Max(speed * 0.75f, 9f);
            float gap = Mathf.Lerp(24f, 12f, d) + reaction * 0.5f;
            float dist = Distance;
            float len;

            int roll = _rng.Next(100);
            if (roll < 14) len = PatCoinsOnly(z);
            else if (roll < 34) len = PatSingle(z, dist);
            else if (roll < 50) len = PatDouble(z, dist);
            else if (roll < 62 && dist > 80) len = PatPoliceRoof(z);
            else if (roll < 76 && dist > 280) len = PatChappals(z, d);
            else if (roll < 86 && dist > 160) len = PatCamels(z);
            else if (dist > 900) len = PatWall(z);
            else len = PatSingle(z, dist);

            _cursorLocalZ = z + len + gap;
        }

        int RandLane() => _rng.Next(3);
        int OtherLane(int a) { int b; do b = _rng.Next(3); while (b == a); return b; }
        int ThirdLane(int a, int b) => 3 - a - b;

        ObstacleType RandomGround(float dist)
        {
            int n = dist > 160 ? 3 : dist > 80 ? 2 : 1;
            int r = _rng.Next(n);
            return r == 0 ? ObstacleType.Cone : r == 1 ? ObstacleType.PoliceCar : ObstacleType.Camel;
        }

        float PatCoinsOnly(float z)
        {
            int lane = RandLane();
            if (_rng.Next(2) == 0) { CoinRow(lane, z, 10, 0.9f); return 22f; }
            CoinArc(lane, z + 6f, 2.6f, 9); return 14f;
        }

        float PatSingle(float z, float dist)
        {
            int lane = RandLane();
            var type = RandomGround(dist);
            SpawnObstacle(type, lane, z);
            if (type == ObstacleType.Cone) CoinArc(lane, z, 2.4f, 7);
            else if (type == ObstacleType.Camel) CoinArc(lane, z, 3.6f, 9);
            CoinRow(OtherLane(lane), z - 6f, 6, 0.9f);
            return 8f;
        }

        float PatDouble(float z, float dist)
        {
            int a = RandLane(), b = OtherLane(a), free = ThirdLane(a, b);
            SpawnObstacle(RandomGround(dist), a, z);
            SpawnObstacle(ObstacleType.Cone, b, z + (_rng.Next(2) == 0 ? 0 : 5f));
            CoinRow(free, z - 5f, 7, 0.9f);
            return 10f;
        }

        float PatPoliceRoof(float z)
        {
            int lane = RandLane();
            var car = SpawnObstacle(ObstacleType.PoliceCar, lane, z);
            CoinArc(lane, z - 5.5f, 1.6f, 4);
            CoinRow(lane, z - 1.5f, 3, car.Top + 0.8f);
            if (_rng.Next(2) == 0)
            {
                var car2 = SpawnObstacle(ObstacleType.PoliceCar, lane, z + 5.2f);
                CoinRow(lane, z + 3.6f, 3, car2.Top + 0.8f);
            }
            SpawnObstacle(ObstacleType.Cone, OtherLane(lane), z + 2f);
            return 12f;
        }

        float PatChappals(float z, float d)
        {
            int count = 1 + (_rng.Next(100) < 40 + d * 40 ? 1 : 0);
            int a = RandLane();
            // flying chappals travel towards the player, so place them further out
            SpawnObstacle(ObstacleType.Chappal, a, z + 25f);
            CoinRow(a, z, 5, 0.5f); // low coins: slide to grab them
            if (count > 1) SpawnObstacle(ObstacleType.Chappal, OtherLane(a), z + 40f);
            return 20f;
        }

        float PatCamels(float z)
        {
            int lane = RandLane();
            SpawnObstacle(ObstacleType.Camel, lane, z);
            if (_rng.Next(2) == 0) SpawnObstacle(ObstacleType.Camel, OtherLane(lane), z + 7f);
            CoinArc(lane, z, 3.8f, 9);
            return 12f;
        }

        float PatWall(float z)
        {
            // All 3 lanes blocked but always beatable: at least one cone (jump) or a police roof.
            int coneLane = RandLane();
            for (int l = 0; l < 3; l++)
            {
                if (l == coneLane) { SpawnObstacle(ObstacleType.Cone, l, z); CoinArc(l, z, 2.4f, 7); }
                else SpawnObstacle(_rng.Next(2) == 0 ? ObstacleType.PoliceCar : ObstacleType.Cone, l, z);
            }
            return 10f;
        }

        void CoinRow(int lane, float z, int count, float y)
        {
            for (int i = 0; i < count; i++) SpawnCoin(new Vector3(GameConfig.LaneX(lane), y, z + i * 2.2f));
        }

        void CoinArc(int lane, float zCenter, float height, int count)
        {
            float span = 11f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float y = 0.9f + height * Mathf.Sin(t * Mathf.PI);
                SpawnCoin(new Vector3(GameConfig.LaneX(lane), y, zCenter - span / 2f + t * span));
            }
        }

        // ================================================================ pooling
        Obstacle SpawnObstacle(ObstacleType type, int lane, float localZ)
        {
            var pool = _obstaclePool[type];
            Obstacle o = pool.Count > 0 ? pool.Pop() : CreateObstacle(type);
            o.gameObject.SetActive(true);
            o.Lane = lane;
            o.Passed = false;
            float y = type == ObstacleType.Chappal ? 1.35f : 0f;
            o.transform.localPosition = new Vector3(GameConfig.LaneX(lane), y, localZ);
            o.ExtraSpeed = type == ObstacleType.Chappal ? 7f
                : type == ObstacleType.Camel ? 1f
                : type == ObstacleType.PoliceCar && Distance > 1500 && _rng.Next(3) == 0 ? 4f : 0f;
            Obstacles.Add(o);
            return o;
        }

        Obstacle CreateObstacle(ObstacleType type)
        {
            GameObject go;
            Renderer red = null, blue = null;
            switch (type)
            {
                case ObstacleType.Cone: go = ModelFactory.Cone(_track); break;
                case ObstacleType.Camel: go = ModelFactory.Camel(_track); break;
                case ObstacleType.PoliceCar: go = ModelFactory.PoliceCar(_track, out red, out blue); break;
                default: go = ModelFactory.Chappal(_track); break;
            }
            var o = go.AddComponent<Obstacle>();
            o.Type = type;
            o.RedLight = red; o.BlueLight = blue;
            switch (type)
            {
                case ObstacleType.Cone:      o.HalfSize = new Vector3(0.32f, 0.45f, 0.32f); o.CenterY = 0.45f; break;
                case ObstacleType.Camel:     o.HalfSize = new Vector3(0.55f, 1.3f, 1.2f);  o.CenterY = 1.3f;  break;
                case ObstacleType.PoliceCar: o.HalfSize = new Vector3(0.9f, 0.76f, 2.15f); o.CenterY = 0.76f; o.IsPlatform = true; break;
                case ObstacleType.Chappal:   o.HalfSize = new Vector3(0.3f, 0.2f, 0.4f);   o.CenterY = 0f;    break; // relative to its own height
            }
            if (type == ObstacleType.Chappal) o.Spin = go.transform.Find("Spin");
            if (type == ObstacleType.Camel)
            {
                // wrap model so it can bob
                var spin = new GameObject("Bob").transform;
                spin.SetParent(go.transform, false);
                var children = new List<Transform>();
                foreach (Transform c in go.transform) if (c != spin) children.Add(c);
                foreach (var c in children) c.SetParent(spin, false);
                o.Spin = spin;
            }
            return o;
        }

        void Despawn(Obstacle o)
        {
            o.gameObject.SetActive(false);
            Obstacles.Remove(o);
            _obstaclePool[o.Type].Push(o);
        }

        void SpawnCoin(Vector3 localPos)
        {
            Coin c;
            if (_coinPool.Count > 0) c = _coinPool.Pop();
            else
            {
                var go = ModelFactory.Coin(_track);
                c = go.AddComponent<Coin>();
                c.Spin = go.transform.Find("Spin");
            }
            c.gameObject.SetActive(true);
            c.transform.localPosition = localPos;
            Coins.Add(c);
        }

        public void Despawn(Coin c)
        {
            c.gameObject.SetActive(false);
            Coins.Remove(c);
            _coinPool.Push(c);
        }

        // ================================================================ queries
        /// <summary>World-space collision box of an obstacle.</summary>
        public static Bounds BoundsOf(Obstacle o)
        {
            var p = o.transform.position;
            return new Bounds(new Vector3(p.x, p.y + o.CenterY, p.z), o.HalfSize * 2f);
        }

        /// <summary>Highest walkable surface under the player whose top is not above the player's feet (+ tolerance).</summary>
        public float SupportHeight(float x, float bottomY)
        {
            float best = 0f;
            foreach (var o in Obstacles)
            {
                if (!o.IsPlatform) continue;
                var p = o.transform.position;
                if (Mathf.Abs(x - p.x) > o.HalfSize.x + GameConfig.PlayerWidth * 0.25f) continue;
                if (Mathf.Abs(p.z) > o.HalfSize.z + GameConfig.PlayerDepth * 0.5f) continue;
                float top = p.y + o.Top;
                if (bottomY >= top - 0.35f && top > best) best = top;
            }
            return best;
        }
    }
}
