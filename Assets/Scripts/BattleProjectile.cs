using UnityEngine;

/// <summary>
/// Pocisk magiczny / dystansowy uzywany przez klasy Zoner (Goniec) i Shoto-Mag (Krol).
/// </summary>
public class BattleProjectile : MonoBehaviour
{
    private Vector2 _direction;
    private float _speed;
    private float _lifetime;
    private AttackData _attackData;
    private FighterController _owner;
    private bool _hitDone = false;

    public static void Spawn(FighterController owner, AttackData data, Vector2 origin, bool facingRight)
    {
        GameObject go = new GameObject("Projectile_" + data.name);
        go.transform.position = origin;
        go.transform.localScale = Vector3.one * 1.5f;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 50;

        // Prosty magiczny sprite (okragla niebieska/fioletowa kula energii)
        Texture2D tex = new Texture2D(8, 8);
        Color magicCol = new Color(0.4f, 0.7f, 1f, 1f);
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(3.5f, 3.5f));
                tex.SetPixel(x, y, dist <= 3.5f ? magicCol : Color.clear);
            }
        }
        tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f));

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.4f;
        col.isTrigger = true;

        var proj = go.AddComponent<BattleProjectile>();
        proj._direction = facingRight ? Vector2.right : Vector2.left;
        proj._speed = data.projectileSpeed > 0 ? data.projectileSpeed : 9f;
        proj._lifetime = data.projectileLifetime > 0 ? data.projectileLifetime : 2.5f;
        proj._attackData = data;
        proj._owner = owner;

        Destroy(go, proj._lifetime);
    }

    void Update()
    {
        transform.Translate(_direction * _speed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_hitDone) return;
        var targetFighter = other.GetComponent<FighterController>();
        if (targetFighter != null && targetFighter != _owner)
        {
            _hitDone = true;
            targetFighter.ReceiveHit(_attackData, transform.position);
            Destroy(gameObject);
        }
    }
}
