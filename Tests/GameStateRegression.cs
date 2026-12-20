// Compiles the actual GameManager.cs and Pause.cs with engine-interface stubs.
// Outside Assets: no Unity player dependency, Play Mode or real audio/input.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace Unity.VisualScripting { public class Unused { } }
namespace UnityEngine.Experimental.Rendering.Universal
{
    public sealed class PixelPerfectCamera
    {
        public int assetsPPU = 18, refResolutionX = 135, refResolutionY = 170;
    }
}
namespace UnityEngine
{
    public class Camera
    {
        public static Camera main;
        public Experimental.Rendering.Universal.PixelPerfectCamera lens =
            new Experimental.Rendering.Universal.PixelPerfectCamera();
        public T GetComponent<T>() where T : class => lens as T;
    }
    public static class Screen { public static int width, height; }
    public class MonoBehaviour
    {
        public GameObject gameObject = new GameObject();
        public List<IEnumerator> Routines = new List<IEnumerator>();
        protected T GetComponent<T>() where T : new() => new T();
        protected void StartCoroutine(IEnumerator routine)
        {
            Routines.Add(routine);
            routine.MoveNext();
        }
    }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string text) { } }
    public class GameObject
    {
        public bool activeSelf;
        public Transform transform = new Transform();
        public void SetActive(bool value) { activeSelf = value; }
    }
    public class Transform { public Vector3 position, localScale = Vector3.zero; }
    public class RectTransform : Transform { }
    public struct Vector3
    {
        public float x, y, z;
        public static Vector3 zero => new Vector3();
        public static Vector3 one => new Vector3 { x = 1, y = 1, z = 1 };
        public static bool operator ==(Vector3 a, Vector3 b) => a.x == b.x && a.y == b.y && a.z == b.z;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object obj) => obj is Vector3 v && this == v;
        public override int GetHashCode() => HashCode.Combine(x, y, z);
    }
    public static class Time { public static float timeScale = 1, deltaTime = .016f; }
    public enum KeyCode { Escape }
    public static class Input
    {
        public static bool Escape;
        public static bool GetKeyDown(KeyCode key) => Escape;
    }
    public static class Mathf
    {
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int CeilToInt(float value) => (int)Math.Ceiling(value);
    }
    public static class Application { public static void Quit() { } }
    public class WaitForSeconds { public WaitForSeconds(float seconds) { } }
}
namespace UnityEngine.SceneManagement
{
    public static class SceneManager
    {
        public static int Loads;
        public static void LoadScene(int scene) { Loads++; }
    }
}
public class Player { public UnityEngine.Transform transform = new UnityEngine.Transform(); }
public static class Reposition { public const int TileWidth = 28, TileHeight = 20; }
public class ObjectManager { }
public class LevelUp : UnityEngine.MonoBehaviour
{
    public void Select(int index) { }
    public int Shown;
    public void Show() { Shown++; GameManager.instance.StopGame(); }
}
public class Result : UnityEngine.MonoBehaviour
{
    public bool Won, Lost;
    public void Win() { Won = true; }
    public void Lose() { Lost = true; }
}
public class AudioManager
{
    public static AudioManager instance = new AudioManager();
    public enum Sfx { Select, Lose, Win }
    public void PlayBgm(bool value) { }
    public void PlaySfx(Sfx value) { }
    public void FilterBgm(bool value) { }
}

public static class GameStateRegression
{
    static void Call(object instance, string method) => instance.GetType()
        .GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(instance, null);
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
    static GameManager Fresh(bool live = true)
    {
        UnityEngine.Input.Escape = false;
        UnityEngine.Time.timeScale = 1;
        var game = new GameManager
        {
            player = new Player(), nextExp = new[] { 3, 5, 10 },
            uiLevelUp = new LevelUp(), uiResult = new Result(),
            enemyCleaner = new UnityEngine.GameObject(), pause = new Pause(), isLive = live
        };
        GameManager.instance = game;
        Call(game.pause, "Awake");
        return game;
    }
    static void EndingIgnoresInput(bool win)
    {
        var game = Fresh();
        game.player.transform.position = new UnityEngine.Vector3 { x = 600, y = -750 };
        if (win) game.GameWon(); else game.GameOver();
        Check(game.enemyCleaner.activeSelf == win &&
              (!win || game.enemyCleaner.transform.position == game.player.transform.position),
              "Cleaner should activate at the player only on victory");
        Check(!game.isLive && game.IsEnding && !game.uiResult.gameObject.activeSelf,
              "Ending must stop gameplay before the result delay");
        UnityEngine.Input.Escape = true;
        Call(game, "Update");
        game.ResumeGame(); game.pause.Show(); game.pause.Hide(); game.GameStart();
        Check(!game.isLive && !game.pause.IsPaused && UnityEngine.Time.timeScale == 1,
              "Input or resume changed ending state/froze its delay");
        game.GameOver(); game.GameWon();
        Check(game.Routines.Count == 1, "Duplicate result coroutine");
        game.Routines[0].MoveNext();
        Check(game.uiResult.gameObject.activeSelf && !game.isLive && UnityEngine.Time.timeScale == 0,
              "Result coroutine must still finish normally");
        Check(win ? game.uiResult.Won : game.uiResult.Lost, "Wrong result selected");
        Call(game, "Update");
        Check(!game.isLive, "Completed result resumed via Escape");
    }
    static void CheckPixelCamera()
    {
        var game = Fresh(false);
        var camera = UnityEngine.Camera.main = new UnityEngine.Camera();
        UnityEngine.Screen.width = 3840;
        UnityEngine.Screen.height = 1080;
        Call(game, "Awake");
        foreach (var (w,h) in new[] { (3840,1080), (1920,1080), (3440,1440), (5120,1440),
                                      (1080,3840), (3840,1080), (1920,1080) })
        {
            UnityEngine.Screen.width = w;
            UnityEngine.Screen.height = h;
            Call(game, "Update");
            var lens = camera.lens;
            int zoom = Math.Max(1, Math.Min(w / lens.refResolutionX, h / lens.refResolutionY));
            if (w == 1920 || w == 3440)
                Check(lens.refResolutionX == 135 && lens.refResolutionY == 170, "Unexpected normal zoom");
            Check(w / (float)zoom + 2 <= Reposition.TileWidth * lens.assetsPPU &&
                  h / (float)zoom + 2 <= Reposition.TileHeight * lens.assetsPPU,
                  $"Viewport exceeds terrain at {w}x{h}");
        }
        UnityEngine.Camera.main = null;
    }

    public static int Main()
    {
        CheckPixelCamera();
        EndingIgnoresInput(false);
        EndingIgnoresInput(true);

        var game = Fresh();
        game.gameTime = game.maxGameTime;
        UnityEngine.Input.Escape = true;
        Call(game, "Update");
        Check(game.IsEnding && !game.pause.IsPaused && UnityEngine.Time.timeScale == 1,
              "Timeout and Escape in one frame paused the ending coroutine");

        game = Fresh();
        game.pause.Show();
        Check(game.pause.IsPaused && !game.isLive && UnityEngine.Time.timeScale == 0, "Pause failed");
        UnityEngine.Input.Escape = true;
        Call(game, "Update");
        Check(!game.pause.IsPaused && game.isLive && UnityEngine.Time.timeScale == 1, "Pause resume failed");

        game = Fresh(false);
        UnityEngine.Input.Escape = true;
        Call(game, "Update");
        Check(!game.isLive, "Start menu resumed as a pause");

        game = Fresh();
        game.StopGame();
        game.uiLevelUp.gameObject.transform.localScale = UnityEngine.Vector3.one;
        UnityEngine.Input.Escape = true;
        Call(game, "Update"); game.pause.Hide();
        Check(!game.isLive && UnityEngine.Time.timeScale == 0, "Upgrade selection resumed as a pause");

        game = Fresh();
        game.pause.Hide();
        Check(game.isLive && !game.pause.IsPaused, "Hiding an unopened pause changed state");

        game = Fresh();
        game.GameOver();
        UnityEngine.Time.timeScale = 0;
        int loads = UnityEngine.SceneManagement.SceneManager.Loads;
        game.GameRetry();
        Check(UnityEngine.Time.timeScale == 1 && !game.isLive &&
              UnityEngine.SceneManagement.SceneManager.Loads == loads + 1, "Retry did not restore scene time");

        game = Fresh();
        game.exp = game.kill = 2;
        game.GetExp();
        game.GetExp();
        Check(!game.isLive && game.level == 1 && game.kill == 4 && game.exp == 1 &&
              game.uiLevelUp.Shown == 1, "Same-step death was lost or selected a second upgrade");
        game.FinishUpgrade();
        Check(game.isLive && game.exp == 1, "Remainder lost on resume");

        game = Fresh();
        for (int i = 0; i < 9; i++) game.GetExp();
        game.FinishUpgrade();
        Check(!game.isLive && game.level == 2 && game.kill == 9 && game.exp == 1 &&
              game.uiLevelUp.Shown == 2, "Queued upgrade skipped or resumed early");
        game.FinishUpgrade();
        Check(game.isLive && game.exp == 1 && UnityEngine.Time.timeScale == 1, "Queue did not drain");

        game = Fresh();
        game.pause.Show();
        game.GetExp();
        game.pause.Hide();
        game.GameOver();
        game.GetExp();
        Check(game.kill == 0 && game.exp == 0, "Manual pause or game over accepted a kill");

        Console.WriteLine("PASS: 11 state scenarios, remote cleaner and viewport resize checks.");
        return 0;
    }
}
