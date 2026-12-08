using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkiBall
{
    /// <summary>
    /// Builds the whole ski ball arcade (cabinet, lane, target, balls, VR rig, scoreboard)
    /// procedurally when the scene starts. Put this on one empty GameObject in the scene.
    /// </summary>
    [ExecuteAlways]
    public class SkiBallSetup : MonoBehaviour
    {
        [Header("Assigned by the editor setup (keeps the shader in builds)")]
        public Material baseMaterial;

        [Header("Lane")]
        public float laneStartZ = 0.55f;
        public float laneStartY = 0.80f;
        public float laneLength = 2.6f;
        public float laneWidth = 0.55f;
        public float laneAngle = 3f;

        [Header("Jump ramp")]
        public float rampAngle = 28f;
        public float rampLength = 0.26f;

        [Header("Target board")]
        public float boardAngle = 35f;
        public float boardLength = 1.0f;
        public float boardWidth = 0.62f;
        public float boardDrop = 0.15f;

        [Header("Game")]
        public int physicalBalls = 3;
        public int ballsPerGame = 9;
        public float ballRadius = 0.04f;

        // Built objects (exposed for the game and the editor physics test)
        [HideInInspector] public Transform laneFrame;
        [HideInInspector] public Transform boardFrame;
        [HideInInspector] public SkiBallGame game;
        [HideInInspector] public List<ScoreZone> zones = new List<ScoreZone>();

        bool built;
        readonly Dictionary<Color, Material> matCache = new Dictionary<Color, Material>();

        void Awake()
        {
            if (!Application.isPlaying) return;
            Time.fixedDeltaTime = 1f / 90f;
            Build(true);
        }

        // In the editor (not playing) build a preview so the arcade is visible in the Scene view.
        // Preview objects are marked DontSave, so the scene file itself stays a single GameObject.
        void OnEnable()
        {
            if (Application.isPlaying) return;
            ClearPreview();
            Build(true);
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t != transform) t.gameObject.hideFlags = HideFlags.DontSave;
        }

        void OnDisable()
        {
            if (!Application.isPlaying) ClearPreview();
        }

        void ClearPreview()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) DestroyImmediate(transform.GetChild(i).gameObject);
            built = false;
            zones.Clear();
            matCache.Clear();
        }

        /// <summary>Build everything. withRig = false skips the VR rig/scoreboard (used by the editor physics test).</summary>
        public void Build(bool withRig)
        {
            if (built) return;
            built = true;

            var pmLane = new PhysicsMaterial("Lane") { dynamicFriction = 0.15f, staticFriction = 0.15f, bounciness = 0.05f, frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Average };
            var pmWall = new PhysicsMaterial("Wall") { dynamicFriction = 0.2f, staticFriction = 0.2f, bounciness = 0.35f };
            var pmBoard = new PhysicsMaterial("Board") { dynamicFriction = 0.4f, staticFriction = 0.4f, bounciness = 0.15f };

            Color wood = new Color(0.86f, 0.68f, 0.45f);
            Color darkWood = new Color(0.36f, 0.22f, 0.12f);
            Color cabinet = new Color(0.75f, 0.1f, 0.12f);
            Color trim = new Color(0.1f, 0.25f, 0.8f);

            // ---------- Environment ----------
            var env = new GameObject("Environment").transform;
            env.SetParent(transform, false);
            var floor = Box("Floor", env, new Vector3(0, -0.05f, 1.5f), Vector3.zero, new Vector3(8, 0.1f, 10), new Color(0.18f, 0.18f, 0.22f));
            floor.isStatic = true;
            Box("BackWall", env, new Vector3(0, 2f, 6.4f), Vector3.zero, new Vector3(8, 4, 0.1f), new Color(0.25f, 0.12f, 0.35f), null, false);

            var lightGo = new GameObject("Sun");
            lightGo.transform.SetParent(env, false);
            lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.None;
            var fill = new GameObject("TargetLight").AddComponent<Light>();
            fill.transform.SetParent(env, false);
            fill.transform.position = new Vector3(0, 2.4f, 2.6f);
            fill.type = LightType.Point;
            fill.range = 4f;
            fill.intensity = 1.5f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);

            // ---------- Lane ----------
            var machine = new GameObject("SkiBallMachine").transform;
            machine.SetParent(transform, false);

            laneFrame = new GameObject("LaneFrame").transform;
            laneFrame.SetParent(machine, false);
            laneFrame.localPosition = new Vector3(0, laneStartY, laneStartZ);
            laneFrame.localRotation = Quaternion.Euler(-laneAngle, 0, 0);

            float L = laneLength, W = laneWidth;
            Box("LaneDeck", laneFrame, new Vector3(0, -0.025f, L / 2), Vector3.zero, new Vector3(W, 0.05f, L), wood, pmLane);
            // Cabinet body under the lane (visual + blocks balls falling under)
            Box("LaneCabinet", laneFrame, new Vector3(0, -0.45f, L / 2), Vector3.zero, new Vector3(W + 0.1f, 0.8f, L), cabinet, null);
            // Side rails
            for (int s = -1; s <= 1; s += 2)
            {
                Box(s < 0 ? "RailL" : "RailR", laneFrame, new Vector3(s * (W / 2 + 0.025f), 0.1f, L / 2), Vector3.zero, new Vector3(0.05f, 0.25f, L), trim, pmWall);
            }
            // Small lip at the lane start so balls don't roll back out
            Box("StartLip", laneFrame, new Vector3(0, 0.012f, -0.015f), Vector3.zero, new Vector3(W, 0.025f, 0.03f), trim, pmWall);
            // Guide stripes (visual only)
            for (int i = -1; i <= 1; i++)
                Box("Stripe", laneFrame, new Vector3(i * 0.14f, 0.0015f, L * 0.45f), Vector3.zero, new Vector3(0.01f, 0.002f, L * 0.7f), darkWood, null, false);

            // Jump ramp: a tilted slab whose top surface starts flush with the lane.
            float a = rampAngle * Mathf.Deg2Rad, t = 0.04f, rl = rampLength;
            float rampCy = rl / 2 * Mathf.Sin(a) - t / 2 * Mathf.Cos(a);
            float rampCz = L - 0.08f - rl / 2 * Mathf.Cos(a);
            Box("JumpRamp", laneFrame, new Vector3(0, rampCy, rampCz), new Vector3(-rampAngle, 0, 0), new Vector3(W, t, rl), darkWood, pmLane);

            // Lane-entry trigger (a ball crossing it counts as a thrown ball)
            var entry = new GameObject("LaneEntry");
            entry.transform.SetParent(laneFrame, false);
            entry.transform.localPosition = new Vector3(0, 0.3f, 0.35f);
            var entryCol = entry.AddComponent<BoxCollider>();
            entryCol.isTrigger = true;
            entryCol.size = new Vector3(W, 0.6f, 0.3f);
            entry.AddComponent<LaneEntry>();

            // ---------- Target ----------
            // Gutter (catch-all = 10 points) between the lane end and the board.
            Box("GutterFloor", laneFrame, new Vector3(0, -boardDrop - 0.035f, L + 0.06f), Vector3.zero, new Vector3(boardWidth, 0.03f, 0.18f), darkWood, pmBoard);
            MakeZone("Zone10_Gutter", laneFrame, new Vector3(0, -boardDrop + 0.03f, L + 0.06f), Quaternion.identity, new Vector3(boardWidth, 0.1f, 0.14f), 10, false);

            boardFrame = new GameObject("BoardFrame").transform;
            boardFrame.SetParent(laneFrame, false);
            boardFrame.localPosition = new Vector3(0, -boardDrop, L + 0.13f);
            boardFrame.localRotation = Quaternion.Euler(-boardAngle, 0, 0);
            Box("Board", boardFrame, new Vector3(0, -0.02f, boardLength / 2), Vector3.zero, new Vector3(boardWidth, 0.04f, boardLength), darkWood, pmBoard);

            // Cups: points, x, z (along board), inner radius, color
            AddCup(20, 0f, 0.17f, 0.125f, new Color(0.2f, 0.45f, 0.95f), pmWall);
            AddCup(30, 0f, 0.42f, 0.10f, new Color(0.2f, 0.8f, 0.3f), pmWall);
            AddCup(40, 0f, 0.62f, 0.085f, new Color(0.95f, 0.85f, 0.15f), pmWall);
            AddCup(50, 0f, 0.80f, 0.07f, new Color(1f, 0.5f, 0.1f), pmWall);
            AddCup(100, -0.22f, 0.86f, 0.065f, new Color(0.95f, 0.15f, 0.2f), pmWall);
            AddCup(100, 0.22f, 0.86f, 0.065f, new Color(0.95f, 0.15f, 0.2f), pmWall);

            // Target cage: tall side walls + back wall so balls stay in.
            float cageLen = boardLength * Mathf.Cos(boardAngle * Mathf.Deg2Rad) + 0.21f; // back wall sits right at the board's top edge
            for (int s = -1; s <= 1; s += 2)
                Box(s < 0 ? "CageL" : "CageR", laneFrame, new Vector3(s * (boardWidth / 2 + 0.025f), 0.35f, L + cageLen / 2 - 0.05f), Vector3.zero, new Vector3(0.05f, 1.1f, cageLen), cabinet, pmWall);
            Box("CageBack", laneFrame, new Vector3(0, 0.35f, L + cageLen - 0.05f), Vector3.zero, new Vector3(boardWidth + 0.1f, 1.1f, 0.05f), cabinet, pmWall);
            Box("CageRoof", laneFrame, new Vector3(0, 0.9f, L + cageLen / 2), Vector3.zero, new Vector3(boardWidth + 0.1f, 0.03f, cageLen - 0.1f), trim, pmWall);
            Box("TargetCabinet", laneFrame, new Vector3(0, -boardDrop - 0.05f - 0.45f, L + cageLen / 2 - 0.05f), Vector3.zero, new Vector3(boardWidth + 0.1f, 0.9f, cageLen), cabinet, null);

            // ---------- Ball return tray (right of the lane start) ----------
            var tray = new GameObject("BallTray").transform;
            tray.SetParent(machine, false);
            tray.localPosition = new Vector3(W / 2 + 0.2f, 0.86f, 0.45f);
            tray.localRotation = Quaternion.Euler(-4f, 0, 0); // tilts so balls roll toward the player
            Box("TrayFloor", tray, new Vector3(0, -0.01f, 0), Vector3.zero, new Vector3(0.14f, 0.02f, 0.5f), darkWood, pmWall);
            Box("TrayWallL", tray, new Vector3(-0.08f, 0.03f, 0), Vector3.zero, new Vector3(0.02f, 0.08f, 0.5f), trim, pmWall);
            Box("TrayWallR", tray, new Vector3(0.08f, 0.03f, 0), Vector3.zero, new Vector3(0.02f, 0.08f, 0.5f), trim, pmWall);
            Box("TrayWallFront", tray, new Vector3(0, 0.03f, -0.26f), Vector3.zero, new Vector3(0.18f, 0.08f, 0.02f), trim, pmWall);
            Box("TrayWallBack", tray, new Vector3(0, 0.03f, 0.26f), Vector3.zero, new Vector3(0.18f, 0.08f, 0.02f), trim, pmWall);
            Box("TrayStand", machine, new Vector3(W / 2 + 0.2f, 0.42f, 0.45f), Vector3.zero, new Vector3(0.16f, 0.84f, 0.5f), cabinet, null);

            // ---------- Game ----------
            var gameGo = new GameObject("SkiBallGame");
            gameGo.transform.SetParent(transform, false);
            game = gameGo.AddComponent<SkiBallGame>();
            game.setup = this;
            game.tray = tray;
            game.ballsPerGame = ballsPerGame;

            var pmBall = new PhysicsMaterial("Ball") { dynamicFriction = 0.3f, staticFriction = 0.3f, bounciness = 0.3f };
            Color[] ballColors = { new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.9f, 1f), new Color(1f, 0.4f, 0.8f), Color.white, new Color(0.5f, 1f, 0.4f) };
            for (int i = 0; i < physicalBalls; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                b.name = "Ball" + i;
                b.transform.SetParent(transform, false);
                b.transform.localScale = Vector3.one * ballRadius * 2;
                b.GetComponent<Renderer>().sharedMaterial = Mat(ballColors[i % ballColors.Length]);
                b.GetComponent<SphereCollider>().sharedMaterial = pmBall;
                var rb = b.AddComponent<Rigidbody>();
                rb.mass = 0.2f;
                rb.linearDamping = 0.05f;
                rb.angularDamping = 0.3f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                var ball = b.AddComponent<SkiBallBall>();
                ball.game = game;
                game.balls.Add(ball);
                b.transform.position = game.TraySpot(i);
            }

            if (withRig)
            {
                BuildScoreboard(game, Mat(Color.black), trim);
                BuildRestartButton(game, machine);
                BuildRig(game);
            }
        }

        void AddCup(int points, float x, float z, float r, Color col, PhysicsMaterial pm)
        {
            var cup = new GameObject("Cup" + points);
            cup.transform.SetParent(boardFrame, false);
            cup.transform.localPosition = new Vector3(x, 0, z);
            const float wall = 0.015f, h = 0.075f;
            var mf = cup.AddComponent<MeshFilter>();
            mf.sharedMesh = TubeMesh(r, r + wall, h, 40);
            cup.AddComponent<MeshRenderer>().sharedMaterial = Mat(col);
            var mc = cup.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.sharedMaterial = pm;

            // Dark "hole" disc + label inside the cup (visual only)
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Hole";
            SafeDestroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(cup.transform, false);
            disc.transform.localPosition = new Vector3(0, 0.001f, 0);
            disc.transform.localScale = new Vector3(r * 2, 0.0005f, r * 2);
            disc.GetComponent<Renderer>().sharedMaterial = Mat(col * 0.35f + new Color(0, 0, 0, 1));

            var label = MakeText(cup.transform, points.ToString(), 0.012f * Mathf.Clamp(r / 0.08f, 0.7f, 1.3f), Color.white);
            label.transform.localPosition = new Vector3(0, 0.004f, 0);
            label.transform.localRotation = Quaternion.Euler(90, 0, 0);

            var zone = MakeZone("Zone" + points, cup.transform, new Vector3(0, 0.035f, 0), Quaternion.identity, new Vector3(r * 1.5f, 0.07f, r * 1.5f), points, true);
            zone.cupRadius = r;
        }

        ScoreZone MakeZone(string name, Transform parent, Vector3 localPos, Quaternion rot, Vector3 size, int points, bool requireSettled)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            var z = go.AddComponent<ScoreZone>();
            z.points = points;
            z.requireSettled = requireSettled;
            z.ballRadius = ballRadius;
            zones.Add(z);
            return z;
        }

        void BuildScoreboard(SkiBallGame g, Material black, Color trim)
        {
            var board = new GameObject("Scoreboard").transform;
            board.SetParent(transform, false);
            Vector3 top = laneFrame.TransformPoint(new Vector3(0, 1.25f, laneLength + 0.75f));
            board.position = top;
            var bg = Box("ScoreboardBG", board, new Vector3(0, 0, 0.02f), Vector3.zero, new Vector3(1.3f, 0.55f, 0.02f), new Color(0.05f, 0.05f, 0.1f), null, false);
            Box("ScoreboardFrame", board, new Vector3(0, 0, 0.035f), Vector3.zero, new Vector3(1.38f, 0.63f, 0.01f), trim, null, false);
            var title = MakeText(board, "SKI BALL", 0.022f, new Color(1f, 0.85f, 0.2f));
            title.transform.localPosition = new Vector3(0, 0.19f, 0);
            g.scoreText = MakeText(board, "SCORE 0", 0.03f, Color.white);
            g.scoreText.transform.localPosition = new Vector3(0, 0.04f, 0);
            g.infoText = MakeText(board, "", 0.014f, new Color(0.6f, 0.9f, 1f));
            g.infoText.transform.localPosition = new Vector3(0, -0.15f, 0);
        }

        void BuildRestartButton(SkiBallGame g, Transform machine)
        {
            // Big arcade button on a post left of the lane start.
            Box("ButtonPost", machine, new Vector3(-(laneWidth / 2 + 0.2f), 0.45f, 0.6f), Vector3.zero, new Vector3(0.14f, 0.9f, 0.14f), new Color(0.1f, 0.25f, 0.8f), null);
            var btn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            btn.name = "NewGameButton";
            SafeDestroy(btn.GetComponent<Collider>());
            btn.transform.SetParent(machine, false);
            btn.transform.localPosition = new Vector3(-(laneWidth / 2 + 0.2f), 0.92f, 0.6f);
            btn.transform.localScale = new Vector3(0.1f, 0.02f, 0.1f);
            btn.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.1f, 0.9f, 0.2f));
            var label = MakeText(machine, "NEW GAME", 0.007f, Color.white);
            label.transform.localPosition = new Vector3(-(laneWidth / 2 + 0.2f), 0.95f, 0.53f);
            label.transform.localRotation = Quaternion.Euler(45, 0, 0);
            g.restartButton = btn.transform;
        }

        void BuildRig(SkiBallGame g)
        {
            var rigGo = new GameObject("XR Rig");
            rigGo.SetActive(false); // configure everything before Awake runs
            var rig = rigGo.transform;
            rig.SetParent(transform, false);
            rig.localPosition = new Vector3(0, 0, 0.05f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rig, false);
            camGo.transform.localPosition = new Vector3(0, 1.6f, 0); // desktop fallback height
            camGo.transform.localRotation = Quaternion.Euler(20, 0, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.05f, 0.12f);
            camGo.AddComponent<AudioListener>();

            var vrRig = rig.gameObject.AddComponent<VRRig>();
            vrRig.head = camGo.transform;

            Color[] handCol = { new Color(0.9f, 0.75f, 0.6f), new Color(0.9f, 0.75f, 0.6f) };
            for (int i = 0; i < 2; i++)
            {
                var hand = new GameObject(i == 0 ? "LeftHand" : "RightHand");
                hand.SetActive(false);
                hand.transform.SetParent(rig, false);
                hand.transform.localPosition = new Vector3(i == 0 ? -0.2f : 0.2f, 1.0f, 0.3f);
                var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                vis.name = "HandVisual";
                SafeDestroy(vis.GetComponent<Collider>());
                vis.transform.SetParent(hand.transform, false);
                vis.transform.localScale = new Vector3(0.06f, 0.035f, 0.08f);
                vis.GetComponent<Renderer>().sharedMaterial = new Material(Mat(handCol[i]));
                var vh = hand.AddComponent<VRHand>();
                vh.isLeft = i == 0;
                vh.visual = vis.GetComponent<Renderer>();
                vh.game = g;
                g.hands.Add(vh);
                vrRig.hands.Add(vh);
                hand.SetActive(true);
            }
            rigGo.SetActive(true);
        }

        // ---------------- helpers ----------------

        public Material Mat(Color c)
        {
            if (matCache.TryGetValue(c, out var m)) return m;
            if (baseMaterial != null) m = new Material(baseMaterial);
            else
            {
                var rp = GraphicsSettings.currentRenderPipeline;
                m = rp != null && rp.defaultMaterial != null ? new Material(rp.defaultMaterial) : new Material(Shader.Find("Standard"));
            }
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.35f);
            matCache[c] = m;
            return m;
        }

        GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 size, Color col, PhysicsMaterial pm = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Mat(col);
            var c = go.GetComponent<Collider>();
            if (!collider) SafeDestroy(c);
            else if (pm != null) c.sharedMaterial = pm;
            return go;
        }

        public static TextMesh MakeText(Transform parent, string text, float size, Color col)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = col;
            return tm;
        }

        static void SafeDestroy(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        /// <summary>Open-topped tube (cup wall): outer wall, inner wall and top rim.</summary>
        static Mesh TubeMesh(float rIn, float rOut, float h, int seg)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
            int Ring(float r, float y, System.Func<float, Vector3> normal)
            {
                int start = v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float ang = i * Mathf.PI * 2 / seg;
                    v.Add(new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r));
                    n.Add(normal(ang));
                }
                return start;
            }
            Vector3 Out(float ang) => new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            int ob = Ring(rOut, 0, Out), ot = Ring(rOut, h, Out);
            int ib = Ring(rIn, 0, x => -Out(x)), it = Ring(rIn, h, x => -Out(x));
            int ro = Ring(rOut, h, x => Vector3.up), ri = Ring(rIn, h, x => Vector3.up);
            for (int i = 0; i < seg; i++)
            {
                int j = i + 1;
                tri.AddRange(new[] { ob + i, ot + i, ot + j, ob + i, ot + j, ob + j });   // outer
                tri.AddRange(new[] { ib + j, it + j, it + i, ib + j, it + i, ib + i });   // inner
                tri.AddRange(new[] { ri + j, ro + j, ro + i, ri + j, ro + i, ri + i });   // rim
            }
            var m = new Mesh { name = "Cup" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
