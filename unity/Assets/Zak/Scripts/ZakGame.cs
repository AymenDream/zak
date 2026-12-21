using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Zak
{
    /// <summary>
    /// Le jeu : lancer à la fronde, vol avec le vent et les colonnes d'air, pilotage au joystick,
    /// distance et record. Tout est construit par code, il suffit d'appuyer sur Play.
    /// </summary>
    public class ZakGame : MonoBehaviour
    {
        enum Mode { Menu, Settings, Ready, Fly, Landed }

        // Réglages faciles à modifier dans l'Inspector
        [Header("Avion")]
        public PlaneStats plane = PlaneStats.Classique;
        [Header("Vent")]
        [Tooltip("Vent maximum en m/s")] public float maxWind = 4.5f;
        [Range(0, 1)] public float calmChance = 0.15f;
        [Header("Parcours")]
        public int thermalCount = 3;
        public int ringCount = 4;
        public float ringBoost = 2.5f;

        const string BestKey = "zak.best";

        Mode mode = Mode.Menu;
        GameSettings settings;
        FlightState s;
        Vector3 baseWind, wind;
        int windKmh;
        float time, landT, shake, best, nextMile, resultDelay;
        bool newRecord;

        readonly List<Thermal> thermals = new List<Thermal>();
        readonly List<GameObject> thermalObjs = new List<GameObject>();
        readonly List<bool> thermalHit = new List<bool>();
        readonly List<Ring> rings = new List<Ring>();

        class Ring { public Vector3 pos; public GameObject go; public bool hit; }

        Camera cam;
        Transform planeTf, shadowTf, courseRoot;
        TrailRenderer trail;
        LineRenderer predLine, bestArc;
        Material ringMat, ringDoneMat, thermalMat;
        Vector3 camPos, camLook;

        // Commandes
        bool aiming, joyActive;
        Vector2 aim0, aim1, joy0, joyP; // coordonnées écran façon GUI (y vers le bas)
        float steer, pitchIn;

        // Interface
        Texture2D white, disc, ringTex;
        GUIStyle big, mid, small, button, smallButton;
        float popHint = 0;
        readonly List<Pop> pops = new List<Pop>();
        class Pop { public string text; public Color color; public float life; public float y; }

        static readonly Color Ink = new Color32(0x1d, 0x14, 0x42, 255);
        static readonly Color Yellow = new Color32(0xff, 0xd4, 0x00, 255);
        static readonly Color Pink = new Color32(0xff, 0x3d, 0x7f, 255);
        static readonly Color Cyan = new Color32(0x22, 0xd3, 0xee, 255);

        void Start()
        {
            Application.targetFrameRate = 60;
            best = PlayerPrefs.GetFloat(BestKey, 0f);
            settings = GameSettings.Load();
            settings.Apply();
            white = Texture2D.whiteTexture;
            disc = WorldBuilder.Circle(128);
            ringTex = WorldBuilder.Circle(128, true);
            BuildWorld();
            Ready();
            mode = Mode.Menu;
        }

        // ---------- Monde ----------
        void BuildWorld()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x6c, 0xc8, 0xff, 255);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 500f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(0xbf, 0xe6, 0xff, 255);
            RenderSettings.fogStartDistance = 80f;
            RenderSettings.fogEndDistance = 380f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.85f, 0.9f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.6f, 0.7f, 0.9f);
            RenderSettings.ambientGroundColor = new Color(0.35f, 0.5f, 0.8f);

            if (FindAnyObjectByType<Light>() == null)
            {
                var lgo = new GameObject("Soleil");
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.1f;
                l.shadows = LightShadows.Soft;
                lgo.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
            }

            var world = new GameObject("Monde").transform;
            world.SetParent(transform, false);
            var ground = WorldBuilder.MeshObject("Sol", WorldBuilder.Ground(-120f, 120f, -60f, 300f, 3f),
                WorldBuilder.Opaque(new Color32(0x7d, 0xd8, 0x4d, 255)), world);
            ground.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Repères de distance tous les 10 m
            var postMat = WorldBuilder.Opaque(Color.white);
            for (int d = 10; d <= 200; d += 10)
            {
                float x = -5f;
                float z = Mathf.Sqrt(Mathf.Max(0f, d * d - x * x));
                var post = WorldBuilder.Primitive(PrimitiveType.Cube, postMat, world);
                float g = FlightPhysics.Ground(x, z);
                post.transform.position = new Vector3(x, g + 0.5f, z);
                post.transform.localScale = new Vector3(0.12f, 1f, 0.12f);
                var lbl = WorldBuilder.Label3D(d + " m", new Vector3(x, g + 1.05f, z), 0.6f, d % 50 == 0 ? Pink : Ink, world);
                lbl.transform.rotation = Quaternion.identity;
            }

            courseRoot = new GameObject("Parcours").transform;
            courseRoot.SetParent(transform, false);
            ringMat = WorldBuilder.Opaque(Yellow);
            ringDoneMat = WorldBuilder.Opaque(new Color(0.6f, 0.95f, 0.6f));
            thermalMat = WorldBuilder.Transparent(new Color(1f, 0.85f, 0.4f, 0.18f));

            // Avion
            planeTf = new GameObject("Avion").transform;
            planeTf.SetParent(transform, false);
            WorldBuilder.MeshObject("Papier", WorldBuilder.PaperPlane(), WorldBuilder.Opaque(Color.white), planeTf);
            trail = planeTf.gameObject.AddComponent<TrailRenderer>();
            trail.time = 1.6f;
            trail.startWidth = 0.08f;
            trail.endWidth = 0f;
            trail.material = WorldBuilder.Transparent(new Color(1f, 1f, 1f, 0.7f));
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.emitting = false;

            var shadow = WorldBuilder.Primitive(PrimitiveType.Quad, WorldBuilder.Transparent(new Color(0, 0, 0, 0.3f), disc), transform);
            shadow.name = "Ombre";
            shadowTf = shadow.transform;
            shadowTf.rotation = Quaternion.Euler(90f, 0f, 0f);
            shadowTf.localScale = Vector3.one * 0.7f;

            predLine = NewLine("Trajectoire prévue", Yellow, 0.06f);
            bestArc = NewLine("Record", Pink, 0.15f);
        }

        LineRenderer NewLine(string name, Color c, float w)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.material = WorldBuilder.Transparent(c);
            lr.startWidth = lr.endWidth = w;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.positionCount = 0;
            return lr;
        }

        void PlaceCourse()
        {
            foreach (Transform c in courseRoot) Destroy(c.gameObject);
            thermals.Clear(); thermalObjs.Clear(); thermalHit.Clear(); rings.Clear();
            for (int i = 0; i < thermalCount; i++)
            {
                var th = new Thermal
                {
                    z = 14f + i * 18f + Random.value * 10f,
                    x = (Random.value - 0.5f) * 16f,
                    r = 2.2f + Random.value * 1.2f,
                    up = 2.2f + Random.value * 1.2f,
                };
                thermals.Add(th);
                thermalHit.Add(false);
                var go = WorldBuilder.Primitive(PrimitiveType.Cylinder, thermalMat, courseRoot);
                go.name = "Colonne d'air";
                go.transform.position = new Vector3(th.x, 9f, th.z);
                go.transform.localScale = new Vector3(th.r * 2f, 9f, th.r * 2f);
                thermalObjs.Add(go);
            }
            var torus = WorldBuilder.Torus(1.25f, 0.16f);
            for (int i = 0; i < ringCount; i++)
            {
                var r = new Ring
                {
                    pos = new Vector3((Random.value - 0.5f) * 8f, 2f + Random.value * 3.5f, 9f + i * 11f + Random.value * 5f)
                };
                r.go = WorldBuilder.MeshObject("Anneau boost", torus, ringMat, courseRoot);
                r.go.transform.position = r.pos;
                rings.Add(r);
            }
        }

        void DrawBest()
        {
            if (best <= 0f) { bestArc.positionCount = 0; return; }
            const int n = 32;
            bestArc.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(-0.5f, 0.5f, i / (n - 1f));
                float x = Mathf.Sin(a) * best, z = Mathf.Cos(a) * best;
                bestArc.SetPosition(i, new Vector3(x, FlightPhysics.Ground(x, z) + 0.05f, z));
            }
        }

        // ---------- Déroulé ----------
        void NewWind()
        {
            float sp = Random.value < calmChance ? 0f : Random.value * maxWind;
            float a = Random.value * Mathf.PI * 2f;
            baseWind = new Vector3(Mathf.Sin(a) * sp, 0f, Mathf.Cos(a) * sp);
            windKmh = Mathf.RoundToInt(sp * 3.6f);
        }

        void Ready()
        {
            mode = Mode.Ready;
            NewWind();
            PlaceCourse();
            DrawBest();
            s = new FlightState { pos = new Vector3(0f, FlightPhysics.Ground(0, 0) + FlightPhysics.LaunchHeight, 0f), gam = 0.12f, dragMul = 1f };
            nextMile = 10f;
            newRecord = false;
            trail.Clear();
            trail.emitting = false;
            aiming = joyActive = false;
            steer = pitchIn = 0f;
            camPos = s.pos + new Vector3(0f, 0.7f, -3.2f);
            camLook = s.pos + new Vector3(0f, 0.3f, 12f);
        }

        void Launch(float power, float yaw)
        {
            FlightPhysics.Launch(ref s, power, yaw);
            mode = Mode.Fly;
            trail.emitting = true;
            if (power > 0.9f) AddPop("MAX POWER !", Pink);
            popHint = 2.2f;
        }

        float Dist => Mathf.Sqrt(s.pos.x * s.pos.x + s.pos.z * s.pos.z);

        void Land(bool crash)
        {
            mode = Mode.Landed;
            landT = 0f;
            shake = crash ? 0.5f : 0.35f;
            trail.emitting = false;
            joyActive = false;
            steer = pitchIn = 0f;
            float d = Dist;
            if (d > best)
            {
                newRecord = best > 0f;
                best = d;
                PlayerPrefs.SetFloat(BestKey, best);
                PlayerPrefs.Save();
                if (newRecord) AddPop("RECORD !", Yellow);
            }
            resultDelay = 1f;
        }

        void AddPop(string text, Color c, float y = 0.3f) => pops.Add(new Pop { text = text, color = c, life = 1f, y = y });

        // ---------- Commandes ----------
        void ReadInput()
        {
            bool down, held, up;
            Vector2 p;
            PointerInput.Read(out down, out held, out up, out p);
            p.y = Screen.height - p.y; // repère GUI

            if (down)
            {
                if (mode == Mode.Ready && !MenuButtonRect.Contains(p)) { aiming = true; aim0 = aim1 = p; }
                else if (mode == Mode.Fly) { joyActive = true; joy0 = joyP = p; }
            }
            else if (held)
            {
                if (aiming) aim1 = p;
                if (joyActive) joyP = p;
            }

            if (joyActive && mode == Mode.Fly)
            {
                float R = JoyRadius;
                var d = (joyP - joy0) / R;
                if (d.magnitude > 1f) d.Normalize();
                steer = d.x;
                pitchIn = d.y; // tirer vers le bas = cabrer
            }

            if (up)
            {
                if (aiming && mode == Mode.Ready)
                {
                    AimValues(out float power, out float yaw);
                    if (power > 0.08f) Launch(power, yaw);
                }
                aiming = false;
                joyActive = false;
                steer = pitchIn = 0f;
            }

            // Clavier (pour tester sur PC)
            if (mode == Mode.Fly && !joyActive)
            {
                float kx = PointerInput.Axis(KeyAxis.Horizontal), ky = PointerInput.Axis(KeyAxis.Vertical);
                if (kx != 0f || ky != 0f) { steer = kx; pitchIn = -ky; }
            }
            if (mode == Mode.Landed && resultDelay <= 0f && PointerInput.Restart()) Ready();
        }

        void AimValues(out float power, out float yaw)
        {
            float dx = aim0.x - aim1.x, dy = aim1.y - aim0.y, m = Mathf.Min(Screen.width, Screen.height);
            float len = Mathf.Sqrt(dx * dx + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            power = Mathf.Min(1f, len / (m * 0.45f));
            yaw = Mathf.Clamp(Mathf.Atan2(dx, Mathf.Max(dy, 1f)) * 0.8f, -0.6f, 0.6f);
        }

        void Predict(float power, float yaw)
        {
            var p = s;
            FlightPhysics.Launch(ref p, power, yaw);
            const int max = 40;
            predLine.positionCount = max;
            int n = 0;
            for (int i = 0; i < max * 8 && n < max; i++)
            {
                FlightPhysics.Step(ref p, plane, baseWind, thermals, 1f / 128f, 0f);
                if (p.pos.y <= FlightPhysics.Ground(p.pos.x, p.pos.z)) break;
                if (i % 8 == 0) predLine.SetPosition(n++, p.pos);
            }
            predLine.positionCount = n;
        }

        // ---------- Boucle ----------
        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            time += dt;
            ReadInput();

            float gust = 1f + 0.25f * Mathf.Sin(time * 0.7f) + 0.15f * Mathf.Sin(time * 1.9f + 1f);
            wind = baseWind * gust;

            if (mode == Mode.Ready)
            {
                if (aiming)
                {
                    AimValues(out float power, out float yaw);
                    s.psi = yaw;
                    if (power > 0.05f && settings.showPath) Predict(power, yaw); else predLine.positionCount = 0;
                }
                else { s.psi = 0f; predLine.positionCount = 0; }
                s.phi = 0f; s.gam = 0.12f;
            }
            else predLine.positionCount = 0;

            if (mode == Mode.Fly)
            {
                s.pitch = pitchIn;
                s.thrust = 0f;
                for (int i = 0; i < 4; i++) FlightPhysics.Step(ref s, plane, wind, thermals, dt / 4f, steer);

                foreach (var r in rings)
                {
                    if (r.hit) continue;
                    if (Mathf.Abs(s.pos.z - r.pos.z) < 0.5f && Vector2.Distance(new Vector2(s.pos.x, s.pos.y), new Vector2(r.pos.x, r.pos.y)) < 1.35f)
                    {
                        r.hit = true;
                        s.v += ringBoost;
                        s.gam = Mathf.Max(s.gam, 0.05f);
                        r.go.GetComponent<MeshRenderer>().sharedMaterial = ringDoneMat;
                        AddPop("BOOST !", Cyan);
                        shake = 0.12f;
                    }
                }
                for (int i = 0; i < thermals.Count; i++)
                {
                    if (thermalHit[i]) continue;
                    var th = thermals[i];
                    if (new Vector2(s.pos.x - th.x, s.pos.z - th.z).magnitude < th.r) { thermalHit[i] = true; AddPop("ÇA MONTE !", Yellow); }
                }
                float d = Dist;
                if (d >= nextMile) { if (Mathf.RoundToInt(nextMile) % 50 == 0) AddPop(nextMile + " m !", Pink, 0.4f); nextMile += 10f; }

                float g = FlightPhysics.Ground(s.pos.x, s.pos.z);
                if (s.pos.y <= g + 0.04f) { s.pos.y = g + 0.04f; Land(false); }
            }
            else if (mode == Mode.Landed) { landT += dt; resultDelay -= dt; }

            for (int i = 0; i < rings.Count; i++)
                rings[i].go.transform.rotation = Quaternion.Euler(0f, Mathf.Sin(time * 1.5f + i) * 23f, 0f);
            for (int i = pops.Count - 1; i >= 0; i--) { pops[i].life -= dt; if (pops[i].life <= 0f) pops.RemoveAt(i); }
            if (popHint > 0f) popHint -= dt;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            float bob = mode == Mode.Ready ? Mathf.Sin(time * 2.5f) * 0.04f : 0f;
            planeTf.position = s.pos + Vector3.up * bob;
            float roll = mode == Mode.Landed ? 0f : -s.phi * Mathf.Rad2Deg + (mode == Mode.Ready ? Mathf.Sin(time * 1.7f) * 4.6f : 0f);
            float pitch = mode == Mode.Landed ? 3f : -s.gam * Mathf.Rad2Deg;
            planeTf.rotation = Quaternion.Euler(pitch, s.psi * Mathf.Rad2Deg, roll);

            float gy = FlightPhysics.Ground(s.pos.x, s.pos.z);
            shadowTf.position = new Vector3(s.pos.x, gy + 0.02f, s.pos.z);
            shadowTf.GetComponent<MeshRenderer>().sharedMaterial.color = new Color(0, 0, 0, Mathf.Max(0.06f, 0.35f - (s.pos.y - gy) * 0.025f));

            Vector3 f = s.Forward, tp, tl;
            if (mode == Mode.Ready)
            {
                tp = s.pos - f * 1.6f + Vector3.up * 0.55f;
                tl = s.pos + f * 12f;
            }
            else
            {
                float k = mode == Mode.Landed ? Mathf.Min(1f, landT) : 0f;
                tp = s.pos - f * (2.6f + k * 2f) + new Vector3(k * 2f, 0f, 0f);
                tp.y = Mathf.Max(s.pos.y + 0.9f + k * 1.5f, FlightPhysics.Ground(tp.x, tp.z) + 0.6f);
                tl = s.pos + f * 4f * (1f - k);
            }
            camPos = Vector3.Lerp(camPos, tp, Mathf.Min(1f, dt * (mode == Mode.Fly ? 5f : 3f)));
            camLook = Vector3.Lerp(camLook, tl, Mathf.Min(1f, dt * 6f));
            var cp = camPos;
            if (shake > 0f) { shake -= dt; cp += new Vector3(Random.value - 0.5f, Random.value - 0.5f, 0f) * shake * 0.8f; }
            cam.transform.position = cp;
            cam.transform.LookAt(camLook);

            float baseFov = Screen.width < Screen.height ? 72f : 58f;
            float target = baseFov + (mode == Mode.Fly ? Mathf.Min(1f, s.v / 12f) * 10f : 0f);
            cam.fieldOfView += (target - cam.fieldOfView) * Mathf.Min(1f, dt * 3f);
        }

        // ---------- Interface ----------
        float JoyRadius => Mathf.Min(Screen.width, Screen.height) * 0.15f / Mathf.Max(0.3f, settings.joySensitivity);

        float U => Mathf.Min(Screen.width, Screen.height) / 400f;

        void Styles()
        {
            if (big != null && big.fontSize == Mathf.RoundToInt(46 * U)) return;
            big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(46 * U), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            mid = new GUIStyle(big) { fontSize = Mathf.RoundToInt(24 * U) };
            small = new GUIStyle(big) { fontSize = Mathf.RoundToInt(15 * U) };
            button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(26 * U), fontStyle = FontStyle.Bold };
            button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;
            smallButton = new GUIStyle(button) { fontSize = Mathf.RoundToInt(16 * U) };
        }

        static string Fmt(float d) => d.ToString(d < 100f ? "0.0" : "0");

        void Text(Rect r, string t, GUIStyle st, Color c, float outline = 2f)
        {
            var o = st.normal.textColor;
            st.normal.textColor = Ink;
            float w = outline * U;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                GUI.Label(new Rect(r.x + Mathf.Cos(a) * w, r.y + Mathf.Sin(a) * w, r.width, r.height), t, st);
            }
            st.normal.textColor = c;
            GUI.Label(r, t, st);
            st.normal.textColor = o;
        }

        void Line(Vector2 a, Vector2 b, float w, Color c)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.5f) return;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GUI.color = c;
            GUI.DrawTexture(new Rect(a.x, a.y - w / 2f, len, w), white);
            GUI.matrix = m;
            GUI.color = Color.white;
        }

        void Dot(Vector2 p, float r, Color c, Texture2D tex = null)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(p.x - r, p.y - r, r * 2f, r * 2f), tex ?? disc);
            GUI.color = Color.white;
        }

        Rect MenuButtonRect => new Rect(Screen.width - 86 * U, Screen.height - 64 * U, 74 * U, 48 * U);

        void OnGUI()
        {
            Styles();
            float W = Screen.width, H = Screen.height, u = U;
            if (mode == Mode.Menu) { MainMenu(W, H, u); return; }
            if (mode == Mode.Settings) { SettingsMenu(W, H, u); return; }

            // Distance et record
            float d = mode == Mode.Ready ? 0f : Dist;
            Text(new Rect(0, 14 * u, W, 60 * u), Fmt(d) + " m", big, Color.white, 3f);
            Text(new Rect(0, 70 * u, W, 26 * u), "Record " + (best > 0 ? Fmt(best) + " m" : "—"), small, Yellow);

            // Vent (flèche dans le sens où il souffle, vu depuis le départ)
            var wc = new Vector2(44 * u, 44 * u);
            Dot(wc, 30 * u, new Color(1, 1, 1, 0.35f));
            if (windKmh > 0)
            {
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(baseWind.x, baseWind.z) * Mathf.Rad2Deg, wc);
                Line(wc + new Vector2(0, 18 * u), wc + new Vector2(0, -18 * u), 7 * u, Ink);
                Line(wc + new Vector2(0, -18 * u), wc + new Vector2(-9 * u, -6 * u), 7 * u, Ink);
                Line(wc + new Vector2(0, -18 * u), wc + new Vector2(9 * u, -6 * u), 7 * u, Ink);
                GUI.matrix = m;
            }
            Text(new Rect(0, 78 * u, 88 * u, 22 * u), windKmh > 0 ? windKmh + " km/h" : "Calme", small, Color.white);

            if (mode == Mode.Fly)
                Text(new Rect(W - 160 * u, 20 * u, 150 * u, 22 * u), "Altitude " + Fmt(Mathf.Max(0, s.pos.y - FlightPhysics.Ground(s.pos.x, s.pos.z))) + " m", small, Color.white);

            // Visée
            if (mode == Mode.Ready)
            {
                if (!aiming) Text(new Rect(0, H * 0.7f, W, 40 * u), "TIRE VERS LE BAS !", mid, Yellow);
                else
                {
                    AimValues(out float power, out _);
                    Line(aim0, aim1, 12 * u, Ink);
                    Line(aim0, aim1, 6 * u, Yellow);
                    Dot(aim0, 12 * u, Ink); Dot(aim0, 9 * u, Color.white);
                    float r = (16 + power * 14) * u;
                    Dot(aim1, r + 4 * u, Ink); Dot(aim1, r, Pink);
                    Text(new Rect(aim1.x - 60 * u, aim1.y + r + 6 * u, 120 * u, 30 * u), Mathf.RoundToInt(power * 100) + " %", mid, Color.white);
                }
            }

            // Joystick
            if (mode == Mode.Fly && joyActive)
            {
                float R = JoyRadius;
                Dot(joy0, R, new Color(1, 1, 1, 0.25f));
                Dot(joy0, R, Color.white, ringTex);
                var k = joy0 + new Vector2(steer, pitchIn) * R;
                Dot(k, R * 0.38f + 4 * u, Ink); Dot(k, R * 0.38f, Yellow);
            }
            if (mode == Mode.Ready && !aiming)
            {
                GUI.backgroundColor = Ink;
                if (GUI.Button(MenuButtonRect, "MENU", smallButton)) mode = Mode.Menu;
                GUI.backgroundColor = Color.white;
            }
            if (mode == Mode.Fly && popHint > 0f) Text(new Rect(0, H * 0.62f, W, 36 * u), "GLISSE POUR PILOTER", mid, Cyan);

            // Messages
            foreach (var p in pops)
            {
                float k = 1f - p.life;
                var c = p.color; c.a = Mathf.Clamp01(p.life * 3f);
                Text(new Rect(0, H * p.y - k * 40 * u, W, 50 * u), p.text, mid, c);
            }

            // Résultat
            if (mode == Mode.Landed && resultDelay <= 0f)
            {
                var box = new Rect(W / 2 - 150 * u, H * 0.3f, 300 * u, 230 * u);
                GUI.color = new Color(1, 1, 1, 0.92f);
                GUI.DrawTexture(box, white);
                GUI.color = Color.white;
                Text(new Rect(box.x, box.y + 14 * u, box.width, 30 * u), "DISTANCE", small, Pink);
                Text(new Rect(box.x, box.y + 40 * u, box.width, 60 * u), Fmt(Dist) + " m", big, Yellow, 3f);
                if (newRecord) Text(new Rect(box.x, box.y + 100 * u, box.width, 30 * u), "NOUVEAU RECORD !", mid, Pink);
                Text(new Rect(box.x, box.y + 130 * u, box.width, 24 * u), plane.name + " · vent " + windKmh + " km/h", small, Ink, 0f);
                GUI.backgroundColor = Pink;
                if (GUI.Button(new Rect(box.x + 20 * u, box.y + 165 * u, box.width - 120 * u, 50 * u), "RELANCER", button)) Ready();
                GUI.backgroundColor = Ink;
                if (GUI.Button(new Rect(box.x + box.width - 92 * u, box.y + 165 * u, 72 * u, 50 * u), "MENU", smallButton)) mode = Mode.Menu;
                GUI.backgroundColor = Color.white;
            }
        }
    
        // ---------- Menus ----------
        static readonly (string name, string desc, bool ready)[] GameModes =
        {
            ("DISTANCE LIBRE", "Lance et bats ton record", true),
            ("LIGUES", "Saisons contre des bots · bientôt", false),
            ("DÉFI DU JOUR", "Même vent pour tout le monde · bientôt", false),
            ("EN LIGNE", "Classement mondial · bientôt", false),
        };

        void Backdrop(float W, float H)
        {
            GUI.color = new Color(Ink.r, Ink.g, Ink.b, 0.55f);
            GUI.DrawTexture(new Rect(0, 0, W, H), white);
            GUI.color = Color.white;
        }

        bool BigButton(Rect r, string title, string desc, Color bg, bool enabled = true)
        {
            GUI.color = enabled ? bg : new Color(0.55f, 0.55f, 0.65f);
            GUI.DrawTexture(r, white);
            GUI.color = Color.white;
            Text(new Rect(r.x, r.y + 6 * U, r.width, r.height * 0.55f), title, mid, Color.white);
            Text(new Rect(r.x, r.y + r.height * 0.55f, r.width, r.height * 0.4f), desc, small, Color.white, 1.2f);
            return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void MainMenu(float W, float H, float u)
        {
            Backdrop(W, H);
            Text(new Rect(0, H * 0.08f, W, 80 * u), "ZAK", new GUIStyle(big) { fontSize = Mathf.RoundToInt(72 * u) }, Yellow, 4f);
            Text(new Rect(0, H * 0.08f + 78 * u, W, 26 * u), best > 0 ? "Record " + Fmt(best) + " m" : "Plie, lance, plane !", small, Color.white);
            float bw = Mathf.Min(W - 40 * u, 340 * u), bh = 70 * u, x = (W - bw) / 2f, y = H * 0.08f + 130 * u;
            for (int i = 0; i < GameModes.Length; i++)
            {
                var gm = GameModes[i];
                if (BigButton(new Rect(x, y, bw, bh), gm.name, gm.desc, i == 0 ? Pink : Cyan, gm.ready)) { Ready(); return; }
                y += bh + 12 * u;
            }
            if (BigButton(new Rect(x, y + 10 * u, bw, 54 * u), "PARAMÈTRES", "", Ink)) mode = Mode.Settings;
        }

        float Slider(ref float y, float x, float w, string label, float v, float min, float max, string shown)
        {
            float u = U;
            Text(new Rect(x, y, w, 26 * u), label + " : " + shown, small, Color.white);
            y += 30 * u;
            v = GUI.HorizontalSlider(new Rect(x + 10 * u, y, w - 20 * u, 30 * u), v, min, max);
            y += 40 * u;
            return v;
        }

        void SettingsMenu(float W, float H, float u)
        {
            Backdrop(W, H);
            Text(new Rect(0, H * 0.06f, W, 50 * u), "PARAMÈTRES", big, Yellow, 3f);
            float w = Mathf.Min(W - 40 * u, 340 * u), x = (W - w) / 2f, y = H * 0.06f + 70 * u;
            settings.musicVolume = Slider(ref y, x, w, "Musique", settings.musicVolume, 0f, 1f, Mathf.RoundToInt(settings.musicVolume * 100) + " %");
            settings.sfxVolume = Slider(ref y, x, w, "Effets", settings.sfxVolume, 0f, 1f, Mathf.RoundToInt(settings.sfxVolume * 100) + " %");
            settings.joySensitivity = Slider(ref y, x, w, "Sensibilité du pilotage", settings.joySensitivity, 0.5f, 2f, settings.joySensitivity.ToString("0.0") + "×");
            int q = Mathf.RoundToInt(Slider(ref y, x, w, "Graphismes", settings.quality, 0, 2, GameSettings.QualityNames[settings.quality]));
            if (q != settings.quality) { settings.quality = q; settings.Apply(); }
            if (BigButton(new Rect(x, y, w, 50 * u), "TRAJECTOIRE PRÉVUE : " + (settings.showPath ? "OUI" : "NON"), "", Cyan)) settings.showPath = !settings.showPath;
            y += 66 * u;
            if (BigButton(new Rect(x, y, w, 56 * u), "RETOUR", "", Pink)) { settings.Save(); settings.Apply(); mode = Mode.Menu; }
        }
    }
}
