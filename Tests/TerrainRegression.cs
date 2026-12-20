// Standalone geometry and gear checks using the two production scripts.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using UnityEngine;

namespace UnityEngine
{
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) {} }
    public class Camera
    {
        public static Camera main;
        public Transform transform = new Transform();
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z = 0) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3();
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
    }

    public class Transform
    {
        public Vector3 position, localPosition;
        public Transform parent;
        public string tag = "Ground";
        public bool CompareTag(string value) => tag == value;
        public void Translate(Vector3 delta) => position += delta;
        public Weapon[] weapons = { new Weapon { id = 0 }, new Weapon { id = 1 } };
        public T[] GetComponentsInChildren<T>() => weapons as T[];
    }
    public class MonoBehaviour
    {
        public Transform transform = new Transform();
        public string name;
        public T GetComponent<T>() where T : new() => new T();
    }
    public class Collider2D { public bool enabled = true; public bool CompareTag(string value) => value == "Area"; }
    public static class Mathf { public static float Floor(float n) => MathF.Floor(n); }
    public static class Random { public static float Range(float min, float max) => 0; }
}
public class GameManager
{
    public static GameManager instance = new GameManager();
    public Player player = new Player();
    public float health = 100;
    public bool isLive = true;
}
public class Player : MonoBehaviour { public Vector3 inputVec; public float speed, BaseSpeed; }
public class Weapon { public int id; public float speed; }
public class ItemData
{
    public enum ItemType { Glove, Shoe }
    public ItemType itemType;
    public int itemId;
    public float[] damages;
}

public static class TerrainRegression
{
    const BindingFlags Callbacks = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly Player player = GameManager.instance.player;
    static readonly MethodInfo update = typeof(Reposition).GetMethod("LateUpdate", Callbacks);

    static Reposition Make(float x, float y, string tag = "Ground")
    {
        var tile = new Reposition();
        tile.transform.tag = tag;
        tile.transform.position = new Vector3(x, y);
        typeof(Reposition).GetMethod("Awake", Callbacks).Invoke(tile, null);
        return tile;
    }

    static void CheckCoverage(Reposition[] tiles, Vector3 position)
    {
        player.transform.position = position;
        foreach (var tile in tiles) update.Invoke(tile, null);
        var centers = tiles.Select(t => (t.transform.position.x, t.transform.position.y)).ToHashSet();
        // Four distinct cells spanning exactly two rows and columns around the player.
        if (centers.Count != 4 || centers.Max(t => t.x) - centers.Min(t => t.x) != 28 ||
            centers.Max(t => t.y) - centers.Min(t => t.y) != 20 ||
            centers.Any(t => Math.Abs(position.x - t.x) > 28 || Math.Abs(position.y - t.y) > 20))
            throw new Exception($"Gap or overlap at {position.x},{position.y}");
    }

    static void CheckGloves()
    {
        var lines = File.ReadAllLines("Assets/ROGue Survivor/Data/Item 2.asset");
        var template = JsonSerializer.Deserialize<string>(
            lines.Single(s => s.StartsWith("  itemDescription: ")).Split(": ", 2)[1]);
        var rates = lines.SkipWhile(s => s != "  damages:").Skip(1).TakeWhile(s => s.StartsWith("  - "))
            .Select(s => float.Parse(s.Substring(4), CultureInfo.InvariantCulture)).ToArray();
        if (rates.Length != 5) throw new Exception("Expected five glove levels");
        var gear = new Gear();
        gear.Init(new ItemData { itemType = ItemData.ItemType.Glove, damages = rates });
        for (int i = 0; i < rates.Length; i++)
        {
            if (i > 0) gear.LevelUp(rates[i]);
            var weapons = player.transform.weapons;
            int orbit = (int)Math.Round((weapons[0].speed / 150f - 1f) * 100);
            int interval = (int)Math.Round((1f - weapons[1].speed / .5f) * 100);
            if (string.Format(template, rates[i] * 100) != $"环绕速度 +{orbit}%\n射击间隔 -{interval}%")
                throw new Exception($"Glove card mismatch at level {i+1}");
        }
    }

    static void Main()
    {
        foreach (int sx in new[] { -1, 1 })
        foreach (int sy in new[] { -1, 1 })
        {
            var tiles = new[] { Make(-14, -10), Make(14, -10), Make(-14, 10), Make(14, 10) };
            var p = Vector3.zero;
            for (int step = 1; step <= 1500; step++)
            {
                var v = step <= 50 ? new Vector3(sx, 0) : new Vector3(sx, sy) * .70710678f;
                p += v * (step <= 750 ? .08f : -.08f);
                CheckCoverage(tiles, p);
            }
            CheckCoverage(tiles, new Vector3(sx * 14, sy * 10));
            CheckCoverage(tiles, new Vector3(-sx * 140, -sy * 100));
        }
        var view = Camera.main = new Camera();
        var ground = new[] { Make(-14, -10), Make(14, -10), Make(-14, 10), Make(14, 10) };
        player.transform.position = new Vector3(16, 12);
        view.transform.position = new Vector3(13, 9);
        foreach (var tile in ground) update.Invoke(tile, null);
        if (ground.Min(t => t.transform.position.x) != -14 || ground.Min(t => t.transform.position.y) != -10)
            throw new Exception("Damped camera crossed a gap before reaching the seam");
        GameManager.instance.isLive = false;
        view.transform.position = new Vector3(15, 11);
        foreach (var tile in ground) update.Invoke(tile, null);
        if (ground.Min(t => t.transform.position.x) != 14 || ground.Min(t => t.transform.position.y) != 10)
            throw new Exception("Terrain should follow camera settling during the ending");
        GameManager.instance.isLive = true;
        Camera.main = null;
        var enemy = Make(12, 5, "Enemy");
        player.inputVec = new Vector3(1, 0);
        update.Invoke(enemy, null);
        typeof(Reposition).GetMethod("OnTriggerExit2D", Callbacks).Invoke(enemy, new object[] { new Collider2D() });
        if (enemy.transform.position.x != 42 || enemy.transform.position.y != 5)
            throw new Exception("Enemy exit behavior changed");
        CheckGloves();
        Console.WriteLine("PASS: 6,008 terrain positions, enemy exit and five glove levels");
    }
}
