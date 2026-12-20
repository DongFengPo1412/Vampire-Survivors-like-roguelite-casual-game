using UnityEngine;

// Follow the camera after CinemachineBrain (execution order 100).
[DefaultExecutionOrder(150)]
public class Reposition : MonoBehaviour
{
    // SampleScene has two columns of 28 units and two rows of 20 units.
    public const int TileWidth = 28, TileHeight = 20;
    const float RepeatX = 2 * TileWidth, RepeatY = 2 * TileHeight;
    Transform view;
    bool ground;
    Collider2D enemyCollider;

    void Awake()
    {
        ground = transform.CompareTag("Ground");
        if (ground)
        {
            Camera main = Camera.main;
            if (main != null) view = main.transform;
        }
        else enemyCollider = GetComponent<Collider2D>();
    }

    void LateUpdate()
    {
        if (!ground) return;

        // Choose the nearest copy on both axes, even after a diagonal crossing
        // or a reversal before the next physics callback.
        Vector3 center = (view != null ? view : GameManager.instance.player.transform).position;
        Vector3 tile = transform.position;
        float dx = RepeatX * Mathf.Floor((center.x - tile.x) / RepeatX + 0.5f);
        float dy = RepeatY * Mathf.Floor((center.y - tile.y) / RepeatY + 0.5f);
        if (dx != 0f || dy != 0f)
            transform.position = new Vector3(tile.x + dx, tile.y + dy, tile.z);
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        if (ground || !collision.CompareTag("Area") || GameManager.instance.health <= 0) return;
        if (transform.CompareTag("Enemy") && enemyCollider.enabled)
        {
            Vector3 playerDir = GameManager.instance.player.inputVec;
            transform.Translate(playerDir * 30 + new Vector3(Random.Range(-5f, 5f), Random.Range(-5f, 5f), 0f));
        }
    }
}
