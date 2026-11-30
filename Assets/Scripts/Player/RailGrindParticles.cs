using UnityEngine;

public class RailGrindParticles : MonoBehaviour
{
    [Header("Referências")]
    [Tooltip("Se vazio, busca automaticamente no mesmo objeto ou nos pais.")]
    [SerializeField] private PlayerController player;

    [Tooltip("Partícula de eletricidade no trilho (Fica sempre vertical).")]
    [SerializeField] private ParticleSystem electricityParticles;

    [Tooltip("Partícula de faíscas do atrito (Gira e segue a direção).")]
    [SerializeField] private ParticleSystem sparksParticles;

    [Header("Posição e Direção")]
    [Tooltip("Faz a eletricidade espelhar (flip X) acompanhando o lado que o Player olha.")]
    [SerializeField] private bool flipElectricityWithPlayer = true;

    [Tooltip("Distância (unidades) para recuar a origem das faíscas para TRÁS da personagem.")]
    [SerializeField] private float sparksBackwardOffset = 0.5f;

    [Tooltip("Ajuste de ângulo para as faíscas (ex: 90, -90).")]
    [SerializeField] private float sparksRotationOffset = 0f;

    [Header("Faixa de Velocidade")]
    [Min(0f)][SerializeField] private float minSpeed = 1f;
    [Min(0.1f)][SerializeField] private float maxSpeed = 20f;

    [Header("Eletricidade (Taxa de Emissão)")]
    [SerializeField] private float minElectricityRate = 5f;
    [SerializeField] private float maxElectricityRate = 35f;

    [Header("Faíscas (Taxa de Emissão)")]
    [Tooltip("Lembre-se de usar Rate Over Distance na partícula para curvas perfeitas!")]
    [SerializeField] private float minSparksRate = 10f;
    [SerializeField] private float maxSparksRate = 80f;

    [Header("Ajuste Extra por Velocidade")]
    [Tooltip("DESMARQUE se estiver usando Start Speed = 0 para manter o rastro perfeitamente na curva.")]
    [SerializeField] private bool scaleSparksSpeed = false;
    [SerializeField] private Vector2 sparksStartSpeedRange = new Vector2(2f, 7f);

    private ParticleSystem.EmissionModule _electricityEmission;
    private ParticleSystem.EmissionModule _sparksEmission;
    private ParticleSystem.MainModule _sparksMain;
    private bool _wasGrinding;

    private void Awake()
    {
        if (player == null)
            player = GetComponentInParent<PlayerController>();

        transform.SetParent(null);

        if (electricityParticles != null)
            _electricityEmission = electricityParticles.emission;

        if (sparksParticles != null)
        {
            _sparksEmission = sparksParticles.emission;
            _sparksMain = sparksParticles.main;
        }

        StopAllParticles();
    }

    private void Update()
    {
        if (player == null) return;

        Vector2 velocity = player.rb != null ? player.rb.linearVelocity : player.currentVelocity;
        float speed = velocity.magnitude;
        Vector2 dir = velocity.normalized;

        // Raiz do sistema acompanha os pés da personagem
        Vector2 feet = player.FeetPosition;
        Vector3 basePos = new Vector3(feet.x, feet.y, transform.position.z);
        transform.position = basePos;

        bool shouldEmit = player.IsGrinding && speed >= minSpeed;

        if (shouldEmit)
        {
            if (!_wasGrinding)
                PlayAllParticles();

            float t = Mathf.InverseLerp(minSpeed, maxSpeed, speed);
            UpdateParticleIntensity(t);

            if (flipElectricityWithPlayer)
            {
                UpdateElectricityFlip();
            }

            // Lógica isolada para as Faíscas
            if (sparksParticles != null && speed > 0.1f)
            {
                // 1. Recua as faíscas para trás da direção do movimento
                sparksParticles.transform.position = basePos - (Vector3)(dir * sparksBackwardOffset);

                // 2. Rotaciona para trás (caso ainda use velocidade inicial ou queira alinhar o shape)
                float angle = Mathf.Atan2(-dir.y, -dir.x) * Mathf.Rad2Deg;
                sparksParticles.transform.rotation = Quaternion.Euler(0, 0, angle + sparksRotationOffset);
            }
        }
        else if (_wasGrinding)
        {
            StopAllParticles();
        }

        _wasGrinding = shouldEmit;
    }

    private void UpdateElectricityFlip()
    {
        if (electricityParticles == null) return;
        int facing = player.FacingDirection;
        Vector3 scale = electricityParticles.transform.localScale;
        scale.x = Mathf.Abs(scale.x) * facing;
        electricityParticles.transform.localScale = scale;
    }

    private void UpdateParticleIntensity(float normalizedSpeed)
    {
        if (electricityParticles != null)
        {
            _electricityEmission.rateOverTime = Mathf.Lerp(minElectricityRate, maxElectricityRate, normalizedSpeed);
        }

        if (sparksParticles != null)
        {
            // Se você mudou para Rate Over Distance no Unity, este código agora ajusta o Rate Over Distance em vez do Rate Over Time!
            _sparksEmission.rateOverDistance = Mathf.Lerp(minSparksRate, maxSparksRate, normalizedSpeed);
            _sparksEmission.rateOverTime = 0f;

            if (scaleSparksSpeed)
            {
                _sparksMain.startSpeed = Mathf.Lerp(sparksStartSpeedRange.x, sparksStartSpeedRange.y, normalizedSpeed);
            }
        }
    }

    private void PlayAllParticles()
    {
        if (electricityParticles != null && !electricityParticles.isEmitting)
            electricityParticles.Play();

        if (sparksParticles != null && !sparksParticles.isEmitting)
            sparksParticles.Play();
    }

    private void StopAllParticles()
    {
        if (electricityParticles != null && electricityParticles.isPlaying)
            electricityParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        if (sparksParticles != null && sparksParticles.isPlaying)
            sparksParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}