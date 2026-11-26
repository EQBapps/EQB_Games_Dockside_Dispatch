// Ad-creative recorder for Knot Loose, run in Play mode with `unity command script eval` (see Tools/promo/rec.py).
// Records the Game view as a 30 fps JPEG sequence into __DIR__, logs every sound effect with its frame (sfx.csv) so the
// audio can be rebuilt from the game's own sounds, and logs where the "finger" is (touch.csv: frame,kind,x,y in image
// pixels, kind = tap or drag) so the compositor can draw it. Game time is locked to the frames (Time.captureFramerate),
// so the footage is smooth however slowly the Editor writes the files.
var gc = KnotLoose.GameController.Instance;
if (gc == null) return "no gc";
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var T = typeof(KnotLoose.GameController);
string dir = @"__DIR__";
System.IO.Directory.CreateDirectory(dir);
foreach (var old in System.IO.Directory.GetFiles(dir)) System.IO.File.Delete(old);

var log = new System.Collections.Generic.List<string>();
var touch = new System.Collections.Generic.List<string>();
UnityEngine.MonoBehaviour runner = null;
int frame = 0; bool rec = true; int maxFrames = __MAXSEC__ * 30;
System.Action<string, float> hook = (n, v) => log.Add(frame + "," + n + "," + v.ToString(System.Globalization.CultureInfo.InvariantCulture));
KnotLoose.Sfx.EditorPlayed += hook;
UnityEngine.Time.captureFramerate = 30;
var rng = new System.Random(__SEED__);
string F(float v) => v.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
void Touch(string kind, UnityEngine.Vector2 screen) => touch.Add(frame + "," + kind + "," + F(screen.x) + "," + F(UnityEngine.Screen.height - screen.y));

System.Collections.IEnumerator Rec()
{
    while (rec && frame < maxFrames)
    {
        yield return new UnityEngine.WaitForEndOfFrame();
        var tex = UnityEngine.ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, frame.ToString("00000") + ".jpg"), tex.EncodeToJPG(92));
        UnityEngine.Object.Destroy(tex);
        frame++;
    }
    KnotLoose.Sfx.EditorPlayed -= hook;
    UnityEngine.Time.captureFramerate = 0;
    System.IO.File.WriteAllLines(System.IO.Path.Combine(dir, "sfx.csv"), log);
    System.IO.File.WriteAllLines(System.IO.Path.Combine(dir, "touch.csv"), touch);
    System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "done.txt"), frame.ToString());
}

KnotLoose.Core.GameSession S() => gc.Session;
bool Won() => S() != null && S().Won;
var tapM = T.GetMethod("OnRopeTapped", bf);
void Tap(int r)
{
    var view = gc.Board.Ropes[r];
    Touch("tap", gc.Board.BoardToScreen(view.Path.At(view.Path.Length * 0.5f)));
    tapM.Invoke(gc, new object[] { r });
}
System.Collections.Generic.List<int> Ropes(bool free)
{
    var list = new System.Collections.Generic.List<int>();
    var s = S();
    for (int r = 0; r < s.OnDeck.Length; r++)
        if (s.OnDeck[r] && gc.Board.Ropes.ContainsKey(r) && gc.Board.Ropes[r] && !gc.Board.Ropes[r].Busy && s.CanPull(r) == free) list.Add(r);
    return list;
}

// Pulls free ropes (a random one each time, as a player would) every `pace` seconds until the deck is clear.
System.Collections.IEnumerator Solve(float pace)
{
    for (int guard = 0; guard < 60 && !Won(); guard++)
    {
        var free = Ropes(true);
        if (free.Count == 0) { yield return null; continue; }
        Tap(free[rng.Next(free.Count)]);
        yield return new UnityEngine.WaitForSeconds(pace);
    }
}

// A rope that can't move yet: it twitches, snaps back and costs a heart.
System.Collections.IEnumerator Blocked()
{
    var stuck = Ropes(false);
    if (stuck.Count > 0) Tap(stuck[rng.Next(stuck.Count)]);
    yield return new UnityEngine.WaitForSeconds(1.3f);
}

// Tie-it, played like a confident player: the end slides along the path; it pauses at each crossing's lanes, picks
// the right one, and finally pulls the knot tight in the green.
System.Collections.IEnumerator Tie(int knot, float speed)
{
    T.GetMethod("OpenTieIt", bf).Invoke(gc, new object[] { KnotLoose.Core.KnotLibrary.Get(knot) });
    yield return new UnityEngine.WaitForSeconds(1.4f);
    var t = UnityEngine.Object.FindFirstObjectByType<KnotLoose.TieItScreen>();
    var ty = typeof(KnotLoose.TieItScreen);
    var stage = t.GetComponent<KnotLoose.KnotStage>();
    var view = t.GetComponentInChildren<KnotLoose.KnotView>();
    var moveTo = ty.GetMethod("MoveTo", bf);
    var pick = ty.GetMethod("PickLane", bf);
    var atStop = ty.GetMethod("AtLaneStop", bf);
    var crossings = (System.Collections.IList)ty.GetField("_crossings", bf).GetValue(t);
    var phase = ty.GetField("_phase", bf);
    var sField = ty.GetField("_s", bf);
    var nextField = ty.GetField("_next", bf);
    while (phase.GetValue(t).ToString() == "Tie")
    {
        float s = (float)sField.GetValue(t);
        Touch("drag", stage.StageToScreen(view.G.WorkingPath.At(s)));
        if ((bool)atStop.Invoke(t, null))
        {
            yield return new UnityEngine.WaitForSeconds(0.55f);
            var item = crossings[(int)nextField.GetValue(t)];
            var x = (KnotLoose.Core.KnotCrossing)item.GetType().GetField("Item1").GetValue(item);
            pick.Invoke(t, new object[] { x.LaterOver });
            continue;
        }
        moveTo.Invoke(t, new object[] { s + speed * UnityEngine.Time.deltaTime });
        yield return null;
    }
    yield return new UnityEngine.WaitForSeconds(0.5f);
    var tension = ty.GetField("_tension", bf);
    var setMeter = ty.GetMethod("SetMeter", bf);
    for (float e = 0; e < 1.1f; e += UnityEngine.Time.deltaTime)
    {
        Touch("hold", new UnityEngine.Vector2(UnityEngine.Screen.width * 0.5f, UnityEngine.Screen.height * 0.4f));
        tension.SetValue(t, UnityEngine.Mathf.Lerp(0, 0.74f, e / 1.1f));
        setMeter.Invoke(t, null);
        yield return null;
    }
    ty.GetMethod("Release", bf).Invoke(t, null);
}

System.Collections.IEnumerator Lesson(int knot, float hold)
{
    T.GetMethod("OpenLesson", bf).Invoke(gc, new object[] { KnotLoose.Core.KnotLibrary.Get(knot) });
    yield return new UnityEngine.WaitForSeconds(hold);
}

System.Collections.IEnumerator Plan()
{
__PLAN__
    rec = false;
    UnityEngine.Object.Destroy(runner.gameObject, 1f);
}

gc.StartLevel(__LEVEL__);
// The coroutines run on their own object: the game stops its own coroutines when it changes level.
runner = new UnityEngine.GameObject("PromoRecorder").AddComponent<UnityEngine.EventSystems.EventTrigger>();
runner.StartCoroutine(Rec());
runner.StartCoroutine(Plan());
return "recording level " + __LEVEL__;
