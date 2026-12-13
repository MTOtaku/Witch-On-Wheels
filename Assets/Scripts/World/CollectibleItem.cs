using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class CollectibleItem : MonoBehaviour {
    [Header("Configuração")]
    [SerializeField] private int value = 1;
    [SerializeField] private string playerTag = "Player";

    [Header("Reaparecer")]
    [Tooltip("Tempo (s) para o item reaparecer depois de coletado. 0 = não reaparece (o item é destruído, como antes).")]
    [Min(0f)]
    [SerializeField] private float respawnTime = 5f;

    [Tooltip("Se o Player ainda estiver em cima do item quando o tempo acabar, espera ele sair para reaparecer (evita coletar de novo na mesma hora).")]
    [SerializeField] private bool waitPlayerLeave = true;

    [Header("Filtro de Colisão")]
    [Tooltip("Se marcado, ignora colisores que estejam configurados como Trigger (ex: sensores/hitboxes secundárias)")]
    [SerializeField] private bool ignoreTriggers = true;

    private BoxCollider2D boxCollider;
    private Renderer[] renderers;        // SpriteRenderer, partículas, etc. (deste objeto e dos filhos)
    private bool isCollected = false;
    private float respawnTimer;

    public bool IsAvailable => !isCollected;

    private void Awake(){
        boxCollider = GetComponent<BoxCollider2D>();
        boxCollider.isTrigger = true;
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    private void Update(){
        if (!isCollected || respawnTime <= 0f) return;

        respawnTimer -= Time.deltaTime;
        if (respawnTimer > 0f) return;

        if (waitPlayerLeave && IsPlayerOverlapping()) return;

        SetVisible(true);
    }

    private void OnTriggerEnter2D(Collider2D other){
        // Evita coletar mais de uma vez no mesmo frame (ou enquanto está escondido)
        if (isCollected) return;

        // Ignora outros colisores Trigger, caso configurado
        if (ignoreTriggers && other.isTrigger) return;

        PlayerCollector player = FindCollector(other);
        if (player == null) return;

        player.AddCollectible(value);

        if (respawnTime <= 0f) {
            isCollected = true;
            Destroy(gameObject);
            return;
        }

        respawnTimer = respawnTime;
        SetVisible(false);
    }

    // Esconde/mostra sem desativar o GameObject (o Update continua contando o tempo)
    private void SetVisible(bool visible){
        isCollected = !visible;
        boxCollider.enabled = visible;   // reativar o collider dispara o OnTriggerEnter2D de novo se alguém estiver dentro

        foreach (Renderer r in renderers)
            if (r != null) r.enabled = visible;
    }

    private PlayerCollector FindCollector(Collider2D other){
        // Verifica se quem entrou no trigger é o Player (pela Tag ou pelo Script)
        if (!other.CompareTag(playerTag) && other.GetComponentInParent<PlayerCollector>() == null) return null;

        PlayerCollector player = other.GetComponent<PlayerCollector>();
        if (player == null) player = other.GetComponentInParent<PlayerCollector>();
        return player;
    }

    // Com o collider desligado não há trigger: verifica a área do item manualmente
    private bool IsPlayerOverlapping(){
        Bounds b = boxCollider.bounds;
        if (b.size == Vector3.zero) {
            // Collider desligado pode devolver bounds vazios: calcula pela caixa
            Vector2 size = Vector2.Scale(boxCollider.size, transform.lossyScale);
            b = new Bounds((Vector2)transform.TransformPoint(boxCollider.offset), size);
        }

        Collider2D[] hits = Physics2D.OverlapBoxAll(b.center, b.size, transform.eulerAngles.z);
        foreach (Collider2D h in hits) {
            if (h == boxCollider) continue;
            if (ignoreTriggers && h.isTrigger) continue;
            if (FindCollector(h) != null) return true;
        }

        return false;
    }
}
