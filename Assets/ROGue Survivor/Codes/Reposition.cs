using UnityEngine;

public class Reposition : MonoBehaviour
{
    // SampleScene has two columns of 28 units and two rows of 20 units.
    const float RepeatX = 56f, RepeatY = 40f;
    bool ground;
    Collider2D enemyCollider;

    void Awake()
    {
        ground = transform.CompareTag("Ground");
        if (!ground) enemyCollider = GetComponent<Collider2D>();
    }

    void LateUpdate()
    {
        if (!ground || !GameManager.instance.isLive) return;

        // Choose the nearest copy on both axes, even after a diagonal crossing
        // or a reversal before the next physics callback.
        Vector3 player = GameManager.instance.player.transform.position;
        Vector3 tile = transform.position;
        float dx = RepeatX * Mathf.Floor((player.x - tile.x) / RepeatX + 0.5f);
        float dy = RepeatY * Mathf.Floor((player.y - tile.y) / RepeatY + 0.5f);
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
