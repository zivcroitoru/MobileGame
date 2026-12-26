using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays the real Level scene through the swipe code, with an in-memory save.
// Checks that no opening swipe can win, that every course can still be finished,
// that running out of moves loses, and how often each move upgrade would have won.
// Batch: Unity -batchmode -projectPath . -executeMethod CourseBot.Batch [-courses 1,3] [-runs 20]
public static class CourseBot
{
    private const string Active = "PawPath.CourseBot";
    private const string Report = "Logs/CourseBot.txt";
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const float TimeLimit = 150, CourseMiddle = 1.8f;
    // Extra move upgrades in the bot's save. Large, so runs measure the moves a course needs.
    private static int _extraMoves = 1000;
    private static readonly StringBuilder Log = new();
    private static bool _won, _lost;
    private static int _moves;
    private static readonly float[] RoomTime = new float[16];

    [MenuItem("Paw Path/Check Courses (plays every level)")]
    public static void Batch()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        // Services must exist before Level wakes, so start from an empty scene.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        SessionState.SetBool(Active, true);
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Begin()
    {
        if (!SessionState.GetBool(Active, false)) return;
        SessionState.SetBool(Active, false);
        var economy = AssetDatabase.LoadAssetAtPath<EconomyConfig>("Assets/Settings/EconomyConfig.asset");
        Services.Save = new BotSave();
        Services.Config = new ConfigService(economy);
        Services.Settings = new SettingsService(Services.Save);
        // Editor scripts cannot be components. Borrow a runtime one to host the coroutine.
        var host = new GameObject("Course bot").AddComponent<ButtonMotion>();
        Object.DontDestroyOnLoad(host.gameObject);
        // An exception ends the coroutine, so report it instead of idling forever.
        if (Application.isBatchMode)
            Application.logMessageReceived += (text, _, type) =>
            {
                if (type != LogType.Exception) return;
                System.IO.File.AppendAllText(Report, text);
                if (text.Contains("MissingMethod") || text.Contains("NullReference")) EditorApplication.Exit(2);
            };
        host.StartCoroutine(Run(host));
    }

    private static string Argument(string name, string fallback)
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
    }

    private static IEnumerator Run(MonoBehaviour host)
    {
        // One physics step per rendered frame, as fast as the machine allows.
        Time.captureDeltaTime = Time.fixedDeltaTime;
        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 0;
        Random.InitState(7);
        bool passed = true;
        int runs = int.Parse(Argument("-runs", "20"));
        foreach (int level in Argument("-courses", "1,2,3,4,5").Split(',').Select(int.Parse))
        {
            int lucky = 0, tries = 0;
            float furthest = 0;
            for (int side = -1; side <= 1; side += 2)
            for (int angle = 28; angle <= 74; angle += 23)
            for (int power = 0; power < 3; power++)
            for (int air = 0; air < 4; air++)
            {
                yield return Load(level);
                var swipe = Swipe(side, angle, .04f + .1f * power);
                Gesture(swipe);
                yield return Settle(air);
                tries++;
                if (_won) lucky++;
                furthest = Mathf.Max(furthest, Goal.Course.Progress);
            }
            Write($"Level {level}: {lucky}/{tries} opening swipes won, furthest progress {furthest:0.00}");

            // Waste every move against the wall behind the start.
            _extraMoves = 0;
            yield return Load(level);
            int budget = Goal.MovesLeft, away = Cat.Pelvis.position.x < CourseMiddle ? -1 : 1;
            while (!_won && !_lost && Time.timeSinceLevelLoad < TimeLimit)
            {
                Gesture(Swipe(away, 74, .04f));
                yield return null;
            }
            Write($"  Wasting all {budget} moves: {(_lost ? "lost" : "DID NOT LOSE")} after {_moves}");
            passed &= _lost && _moves == budget;
            _extraMoves = 1000;

            System.Array.Clear(RoomTime, 0, RoomTime.Length);
            var launches = new List<int>();
            var times = new List<float>();
            var stuck = new List<string>();
            for (int run = 0; run < runs; run++)
            {
                yield return Load(level);
                yield return Play(level);
                if (_won)
                {
                    launches.Add(_moves);
                    times.Add(Time.timeSinceLevelLoad);
                }
                else stuck.Add(Goal.CatPelvis.position.ToString("0.0"));
            }
            launches.Sort();
            times.Sort();
            Write($"  Bot finished {launches.Count}/{runs}" + (launches.Count == 0 ? "" :
                $", moves min {launches[0]} median {launches[launches.Count / 2]} max {launches[^1]}" +
                $", median time {times[times.Count / 2]:0}s") +
                (stuck.Count == 0 ? "" : ", ran out of time at " + string.Join(" ", stuck)));
            var economy = Services.Config.Economy;
            Write("  Win rate by move upgrade: " + string.Join(", ", Enumerable.Range(0, economy.maxMoveUpgrades + 1)
                .Select(t => budget + t * economy.movesPerUpgrade)
                .Select(n => $"{n} moves {100 * launches.Count(l => l <= n) / runs}%")));
            Write("  Moves used: " + string.Join(" ", launches));
            Write("  Average seconds per room: " + string.Join(" ", RoomTime.Select(t => (t / runs).ToString("0.0"))));
            passed &= lucky == 0 && launches.Count > 0 && launches[0] > 1;
        }
        Write(passed ? "PASSED" : "FAILED");
        Time.captureDeltaTime = 0;
        if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }

    private static LevelGoal Goal { get; set; }
    private static TapToPush3D Input { get; set; }
    private static CatRagdoll Cat { get; set; }

    private static IEnumerator Load(int level)
    {
        typeof(ScreenFlow).GetProperty(nameof(ScreenFlow.CurrentLevel)).GetSetMethod(true)
            .Invoke(null, new object[] { level });
        _won = _lost = false;
        _moves = 0;
        Time.timeScale = 1;
        SceneManager.LoadScene("Level");
        yield return null;
        yield return null;
        Goal = Object.FindAnyObjectByType<LevelGoal>();
        Cat = Goal.CatPelvis.GetComponentInParent<CatRagdoll>();
        Input = Cat.GetComponent<TapToPush3D>();
        Goal.Result.Finished += (won, _) => { _won = won; _lost = !won; };
        Input.Launched += _ => _moves++;
        Input.MidFlightActionTriggered += (_, _) => _moves++;
        // Vary the phase of the moving parts between runs.
        for (int i = Random.Range(8, 90); i > 0; i--) yield return null;
    }

    private static Vector2 Swipe(int side, float angle, float size)
    {
        float a = angle * Mathf.Deg2Rad;
        return new Vector2(side * Mathf.Cos(a), Mathf.Sin(a)) * (size * Screen.height);
    }

    private static void Gesture(Vector2 drag)
    {
        var from = new Vector2(Screen.width, Screen.height) * .5f - drag * .5f;
        Call("BeginGesture", from);
        Call("EndGesture", from + drag);
    }

    private static void Call(string method, Vector2 at) =>
        typeof(TapToPush3D).GetMethod(method, Hidden).Invoke(Input, new object[] { at });

    // Follow one launch, with an optional dive or dash, until the cat rests.
    private static IEnumerator Settle(int air)
    {
        float start = Time.time;
        float still = 0;
        while (!_won && Time.time < start + 9 && still < .4f)
        {
            bool resting = Time.time > start + .5f && Cat.HasFooting && Cat.GetAverageVelocity().magnitude < .5f;
            still = resting ? still + Time.deltaTime : 0;
            if (air > 0 && Time.time > start + .34f && Input.CanUseAirMove)
            {
                Gesture(air == 1 ? Vector2.zero : Swipe(air == 2 ? -1 : 1, 20, .1f));
                air = 0;
            }
            yield return null;
        }
    }

    // A rough player: aims for the next opening, with plenty of error.
    private static IEnumerator Play(int level)
    {
        float next = 0;
        while (!_won && Time.timeSinceLevelLoad < TimeLimit)
        {
            yield return null;
            var p = Cat.Pelvis.position;
            float target = Target(p.y, out int room, out float height, out bool climb);
            RoomTime[room] += Time.deltaTime;
            float dx = target - p.x;
            float speed = Cat.GetAverageVelocity().magnitude;
            if (Input.CanUseAirMove && Time.time > next - .45f)
            {
                // On the way up, wait for the top of the shaft before dashing ashore.
                if (climb)
                {
                    float rise = Cat.GetAverageVelocity().y;
                    if (height > .9f && rise < 5 && rise > -3 && Mathf.Abs(dx) > 1.5f && Random.value < .15f)
                        Gesture(Swipe(dx < 0 ? -1 : 1, 20, .1f));
                    continue;
                }
                if (Mathf.Abs(dx) < .75f && Random.value < .3f) Gesture(Vector2.zero);
                else if (Random.value < .05f) Gesture(Swipe(dx < 0 ? -1 : 1, 20, .1f));
                continue;
            }
            if (Time.time < next || (!Cat.IsIdle && speed > .9f)) continue;
            int side = dx < 0 ? -1 : 1;
            if (Random.value < .12f) side = -side;
            Gesture(Swipe(side, Random.Range(30, 78), Random.Range(.04f, .24f)));
            next = Time.time + Random.Range(.7f, 1.1f);
        }
    }

    // Read the course layout without exposing it outside the Game assembly.
    private static float Target(float y, out int room, out float height, out bool climb)
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var type = typeof(PawCourse).Assembly.GetType("CourseBook");
        var book = type.GetProperty("Current", any).GetValue(null);
        room = (int)type.GetMethod("RoomAt", any).Invoke(book, new object[] { y });
        height = y - (float)type.GetMethod("Floor", any).Invoke(book, new object[] { room });
        climb = (bool)type.GetProperty("Climb", any).GetValue(book);
        var route = (System.Array)type.GetField("Route", any).GetValue(book);
        if (room >= route.Length) return Goal.transform.position.x;
        var opening = route.GetValue(room);
        return (float)opening.GetType().GetField("X", any).GetValue(opening);
    }

    private static void Write(string line)
    {
        Log.AppendLine(line);
        Debug.Log("[CourseBot] " + line);
        System.IO.File.WriteAllText(Report, Log.ToString());
    }

    private sealed class BotSave : ISaveService
    {
        private readonly Dictionary<string, int> _values = new();
        // Skip the first-use lessons. They pause or slow the game.
        public int GetInt(string key, int fallback = 0) =>
            key.StartsWith("guide_") ? 1 : key == PlayerProgress.MovesKey ? _extraMoves : _values.TryGetValue(key, out int value) ? value : fallback;
        public void SetInt(string key, int value) => _values[key] = value;
        public void SetInts(string firstKey, int firstValue, string secondKey, int secondValue)
        {
            SetInt(firstKey, firstValue);
            SetInt(secondKey, secondValue);
        }
        public void SaveNow() { }
    }
}
