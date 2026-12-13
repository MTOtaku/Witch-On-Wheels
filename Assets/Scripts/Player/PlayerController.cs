using System;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using FMOD.Studio;
using FMODUnity;
using FMOD;

// Uma manobra do trilho no inspetor: animação + tempo tocando
[Serializable]
public class RailTrick {
    [Tooltip("Nome do estado de animação no Animator (idêntico).")]
    public string animation;

    [Tooltip("Tempo (s) que a manobra fica tocando antes de voltar para a animação de Grind. A animação repete até completar o tempo " +
             "(ligue 'Loop Time' no clipe; sem loop ela para no último frame). 0 = toca um ciclo completo e volta.")]
    [Min(0f)]
    public float duration;
}

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour {
    [Header("Velocidade")] [Tooltip("Velocidade horizontal máxima (unidades por segundo).")]
    public float maxSpeed = 10f;

    [Tooltip("Tempo em segundos para ir do repouso até a velocidade máxima.")] [Min(0.01f)]
    public float accelerationTime = 1f;

    [Tooltip("Tempo em segundos para frear da velocidade máxima até parar.")] [Min(0.01f)]
    public float decelerationTime = 0.5f;

    [Tooltip("Tempo em segundos para desacelerar do Rail Boost Max Speed até a Max Speed quando a velocidade horizontal está ACIMA da Max Speed " +
             "(ex.: depois do boost do rail e do pulo). É separada do 'Deceleration Time', que continua valendo para frear no chão " +
             "(sem input, freio e inverter o sentido). Vale no ar e, no chão, só enquanto segura o direcional para a frente.")]
    [Min(0.01f)]
    public float overspeedDeceleration = 1f;

    [Tooltip("Velocidade mínima para disparar o Turn Over ao inverter o sentido.")] [Min(0.1f)]
    public float turnOverMinSpeed = 1f;

    [Header("Pulo")]
    [Tooltip("Define a ALTURA do pulo (velocidade vertical de referência: altura ≈ Jump Force² ÷ (2 × gravidade)).")]
    public float jumpForce = 12f;

    [Tooltip(
        "VELOCIDADE da subida do pulo (u/s), independente da altura. A altura continua sendo a do Jump Force; este valor só muda o quão rápido o Player chega ao topo. " +
        "Maior = sobe mais rápido e seco. Menor = sobe mais devagar e flutuante. 0 = usa o mesmo valor do Jump Force (comportamento antigo).")]
    [Min(0f)]
    public float jumpSpeed = 0f;

    [Tooltip("Multiplicador da velocidade vertical ao soltar o botão na subida (0 a 1).")] [Range(0f, 1f)]
    public float jumpCutMultiplier = 0.5f;

    [Tooltip("Multiplicador de gravidade na queda.")]
    public float fallMultiplier = 2f;

    [Tooltip("Tolerância para pular logo depois de sair da plataforma.")]
    public float coyoteTime = 0.15f;

    [Tooltip("Tolerância para registrar o pulo logo antes de tocar o chão.")]
    public float jumpBufferTime = 0.15f;

    [Header("Chão")] public Transform groundCheck;
    public LayerMask groundLayer;
    public int CurrentGroundLayer;

    public float groundCheckRadius = 0.2f;

    [Header("Parede")] [Tooltip("Camada considerada parede. Se vazia (Nothing), usará groundLayer.")]
    public LayerMask wallLayer;

    [Tooltip("Distância do raycast lateral para detectar parede.")]
    public float wallCheckDistance = 0.15f;

    [Tooltip("Ativa ou desativa o Wall Grab (travar na parede ao encostar).")]
    public bool wallGrabEnabled = true;

    [Tooltip("Tempo (s) que o jogador fica preso na parede antes de começar a deslizar.")]
    public float wallGrabDuration = 0.6f;

    [Tooltip("Velocidade máxima de descida ao deslizar pela parede após o Wall Grab.")]
    public float wallSlideSpeed = 2.5f;

    [Tooltip("Ativa ou desativa o Wall Jump.")]
    public bool wallJumpEnabled = true;

    [Tooltip("Força vertical do Wall Jump.")]
    public float wallJumpForce = 12f;

    [Tooltip("Força horizontal do Wall Jump (sempre oposta à parede).")]
    public float wallJumpHorizontalForce = 10f;

    [Tooltip("Duração (s) do bloqueio de controle horizontal após o Wall Jump.")]
    public float wallJumpControlLockDuration = 0.4f;

    [Tooltip("Cooldown (s) entre Wall Jumps consecutivos do mesmo lado.")]
    public float wallJumpCooldown = 0.1f;

    [Header("Ledge Grab & Climb")] [Tooltip("Distância horizontal para checagem da quina/borda.")]
    public float ledgeCheckDistance = 0.5f;

    [Tooltip("Offset da posição do jogador em relação à quina enquanto pendurado (X afasta da quina, Y desce).")]
    public Vector2 ledgeGrabOffset = new Vector2(0.35f, 0.7f);

    [Tooltip(
        "Offset da posição final em cima da plataforma após subir (X avança para cima da quina, Y altura dos pés).")]
    public Vector2 ledgeClimbOffset = new Vector2(0.5f, 1.0f);

    [Tooltip("Duração do movimento de subida na plataforma.")]
    public float ledgeClimbDuration = 0.2f;

    [Tooltip("Tempo (s) sem poder agarrar NENHUMA quina depois de SOLTAR a quina (Baixo ou direção contrária). " +
             "Evita agarrar de novo a mesma borda por causa do tamanho do Rigidbody enquanto cai.")]
    [Min(0f)]
    public float ledgeDropCooldown = 1f;

    [Tooltip("Objeto do sprite de Ledge Grab. Se vazio, procura por 'LedgeGrab_Sprite' nos filhos.")]
    public Transform ledgeGrabVisual;

    [Tooltip(
        "Camada das plataformas 1 Way (Platform Effector 2D). Ela entra na detecção de quina, mas a plataforma só pode ser agarrada pelas PONTAS (laterais), " +
        "nunca pelo meio quando o Player a atravessa por baixo. Qualquer collider com Platform Effector 2D (Use One Way) nas camadas de parede/chão também é tratado como 1 Way.")]
    public LayerMask oneWayPlatformLayer;

    public Transform LedgeVisualRoot => ledgeGrabVisual != null ? ledgeGrabVisual : transform.Find("LedgeGrab_Sprite");

    [Header("Rail Grinding")]
    [Tooltip("Ação do Input System utilizada para entrar manualmente em um trilho.")]
    [SerializeField]
    private InputActionReference railGrindInput;

    [Tooltip("Ativa ou desativa o grind em trilhos.")]
    public bool railGrindEnabled = true;

    [Tooltip("Camada dos trilhos (objetos com RailPath).")]
    public LayerMask railLayer;

    [Tooltip("Raio ao redor dos pés para encontrar um trilho. Quanto maior, mais perdoa.")]
    public float railCheckRadius = 0.6f;

    [Tooltip("Ao cair, ignora trilhos que estejam acima dos pés por mais que isso (evita grudar vindo por baixo).")]
    public float railAboveTolerance = 0.3f;

    [Tooltip("Só gruda no ar se a velocidade vertical for menor ou igual a isso (ou seja, caindo).")]
    public float railMaxAttachRiseSpeed = 0.5f;

    [Tooltip("Valor do input para cima (MoveInputY) para subir no trilho a partir do chão.")] [Range(0.1f, 1f)]
    public float railHopInput = 0.5f;

    [Tooltip("Tempo (s) sem poder grudar de novo depois de sair de um trilho.")]
    public float railReattachCooldown = 0.25f;

    [Tooltip("Alcance (unidades) para trocar de trilho para cima ou para baixo durante o grind.")]
    public float railSwitchRange = 3f;

    [Header("Rail Grinding - Tempo limite")] [Tooltip("Liga o limite de tempo no trilho. Desligado = tempo ilimitado.")]
    public bool railTimeLimitEnabled = true;

    [Tooltip(
        "Tempo máximo (s) no trilho em cada nível de upgrade. Elemento 0 = nível 0 (início do jogo, ex.: 45), elemento 1 = nível 1, e assim por diante. Quando o nível chega ao fim da lista, o tempo passa a ser ILIMITADO.")]
    public float[] railTimeUpgradeLevels = { 45f, 60f, 90f, 120f };

    [Tooltip(
        "Nível atual de upgrade (índice da lista acima). Se for maior ou igual ao tamanho da lista, o tempo é ilimitado. Pelo código: UpgradeRailTime() ou SetRailTimeLevel(n).")]
    [Min(0)]
    public int railTimeUpgradeLevel = 0;

    [Tooltip(
        "Tempo (s) de trilho recarregado por segundo quando o Player está FORA do trilho. 0 = não recarrega (o tempo vira um total fixo).")]
    [Min(0f)]
    public float railTimeRechargeRate = 10f;

    [Tooltip("Espera (s) depois de sair do trilho antes de começar a recarregar.")] [Min(0f)]
    public float railTimeRechargeDelay = 1f;

    [Tooltip("Tempo mínimo (s) restante para poder entrar em um trilho. Evita grudar e ser solto no mesmo instante.")]
    [Min(0f)]
    public float railTimeMinToEnter = 1.5f;

    [Tooltip("Tempo restante no trilho (leitura). Infinito quando o tempo é ilimitado.")]
    public float railTimeRemaining = 45f;

    [Header("Rail Grinding - Velocidade")]
    [Tooltip(
        "Velocidade FIXA do Player no trilho (u/s). Nunca passa da Velocidade máxima de corrida (maxSpeed), nem pelo Inspector.")]
    [Min(0f)]
    public float railCruiseSpeed = 9f;

    [Tooltip("Aceleração (u/s²) até a velocidade fixa do trilho ao entrar ou depois de virar.")] [Min(0.01f)]
    public float railAcceleration = 12f;

    [Tooltip(
        "Frenagem (u/s²) ao apertar para o lado OPOSTO no trilho. O Player freia até parar, vira e acelera de novo. Menor = freada mais longa.")]
    [Min(0.01f)]
    public float railTurnDeceleration = 18f;

    [Header("Rail Grinding - Rampas (gravidade no trilho)")]
    [Tooltip("Liga o efeito das rampas: descendo o trilho ganha velocidade, subindo perde.")]
    public bool railSlopeEnabled = true;

    [Tooltip("FORÇA da rampa: quanta velocidade o Player ganha (descendo) ou perde (subindo) por segundo. " +
             "Quanto mais inclinada a rampa, mais forte: em 45° ganha uns 70% deste valor por segundo, em 30° metade. " +
             "Ex.: 20 numa rampa de 45° = +14 de velocidade a cada segundo descendo. Maior = rampas mais 'escorregadias'.")]
    [Min(0f)]
    public float railSlopeGravity = 20f;

    [Tooltip("Ângulo mínimo (graus) para o trecho contar como rampa. Abaixo disso o trilho se comporta como plano (velocidade fixa).")]
    [Range(0f, 45f)]
    public float railSlopeMinAngle = 5f;

    [Tooltip("Velocidade máxima (u/s) descendo uma rampa. Pode ser MAIOR que a do boost (ex.: boost 40, rampa 60): o boost leva até a velocidade dele e a descida leva o resto. " +
             "Fora da rampa, a velocidade extra cai devagar com o 'Rail Boost End Deceleration'.")]
    [Min(0f)]
    public float railSlopeMaxSpeed = 25f;

    [Tooltip("Velocidade mínima (u/s) subindo uma rampa: o Player perde velocidade até aqui, mas não para nem escorrega para trás.")]
    [Min(0f)]
    public float railSlopeMinSpeed = 3f;

    [Header("Rail Grinding - Boost")] [Tooltip("Ação do Input System utilizada para ativar o boost (apertar liga / apertar de novo desliga; ou segurar, se 'Rail Boost Toggle' estiver desligado).")]
    public InputActionReference railBoostAction;

    [Tooltip("Ligado: apertar o botão LIGA o boost e apertar de novo DESLIGA (não precisa segurar). Desliga sozinho quando a carga acaba ou ao sair do trilho. " +
             "Desligado: modo antigo, segura para usar e solta para desligar.")]
    public bool railBoostToggle = true;

    [Tooltip("Objeto do EFEITO do boost (sprite + Animator próprio, não é a animação da personagem). Fica ligado só enquanto o boost está ativo; " +
             "ao ligar, a animação dele começa do início. Coloque como filho do Player (ou do Rail Visual, para inclinar junto com o trilho). Vazio = sem efeito.")]
    public GameObject railBoostEffect;

    [Tooltip(
        "Velocidade máxima que pode ser alcançada durante o boost (u/s). O impulso vai para o lado em que o Player aponta.")]
    [Min(0f)]
    public float railBoostMaxSpeed = 20f;

    [Tooltip("Aceleração aplicada enquanto o boost estiver ativo (unidades/s²).")] [Min(0f)]
    public float railBoostAcceleration = 20f;

    [Tooltip("Carga máxima do boost.")] [Min(0.1f)]
    public float railBoostMaxCharge = 100f;

    [Tooltip("Consumo de carga por segundo enquanto o boost estiver ativo.")] [Min(0f)]
    public float railBoostDrainRate = 15f;

    [Tooltip("Recarga automática de carga por segundo quando o boost estiver desativado (após o tempo de espera).")] [Min(0f)]
    public float railBoostRechargeRate = 25f;

    [Tooltip("Tempo de espera (s) após desativar ou esgotar o boost para começar a recarregar sozinho.")] [Min(0f)]
    public float railBoostRechargeDelay = 1.5f;

    [Tooltip("Carga mínima necessária para conseguir ativar o boost.")] [Min(0f)]
    public float railBoostMinChargeToStart = 20f;

    [Tooltip("Quantidade de carga recarregada no boost ao coletar um CollectibleItem (multiplicado pelo value do item).")] [Min(0f)]
    public float railBoostCollectibleRecharge = 30f;

    [Tooltip("Opcional. Se vazio, procura PlayerCollector no Player, filhos ou pai.")]
    public PlayerCollector collector;

    [Tooltip(
        "Desaceleração (u/s²) da velocidade acima da fixa, depois do boost, até voltar à velocidade normal. 0 = mantém a velocidade para sempre.")]
    [Min(0f)]
    public float railBoostEndDeceleration = 10f;

    [Header("Rail Grinding - Visual")]
    [Tooltip(
        "Gira o sprite seguindo o trilho, inclusive de cabeça para baixo nos loops. O sprite gira em volta do pivô do Player (posição incluída) e volta ao normal ao sair do trilho.")]
    public bool railTiltVisual = true;

    [Tooltip("Objeto que inclina. Se vazio, usa o objeto do Animator (o sprite filho).")]
    public Transform railVisual;

    [Tooltip("Rapidez com que o sprite acompanha a inclinação.")]
    public float railTiltSpeed = 12f;

    [Tooltip("Alterna a direção (espelha no X) do Rail Visual conforme o sentido do grind.")]
    public bool railFlipVisual = true;

    [Header("Lançamento do Rail Grinding")]
    [Tooltip(
        "Força do pulo ao sair do trilho. O impulso segue a direção perpendicular ao sprite, apontando para cima.")]
    [Min(0f)]
    public float railJumpForce = 12f;

    [Tooltip(
        "Força de lançamento PADRÃO (u/s) ao chegar na ponta de um trilho. Só vale nos trilhos com End Launch = PlayerDefault; trilhos Custom usam a própria força. O lançamento segue a inclinação e o sentido do movimento e nunca reduz a velocidade que o Player já tinha.")]
    [Min(0f)]
    public float railEndLaunchForce = 18f;

    [Header("Rail Grinding - Troca de trilho")]
    [Tooltip(
        "Velocidade (u/s) com que o Player se desloca até o novo trilho ao trocar. Tempo da troca ≈ distância entre os trilhos ÷ esta velocidade " +
        "(ex.: 3 u de distância a 10 u/s = 0,3 s). Ajuste para encaixar com a animação RailSwitch. 0 = troca instantânea (teleporte).")]
    [Min(0f)]
    public float railSwitchSpeed = 12f;

    [Tooltip(
        "Tempo (s) em que a animação de troca de trilho toca antes de voltar para a de Grind. Enquanto não existir o estado 'RailSwitch' no Animator, toca a animação de pulo (Rise).")]
    [Min(0.05f)]
    public float railSwitchAnimDuration = 0.3f;

    [Header("Rail Grinding - Flip (virar de lado / gravidade invertida)")]
    [Tooltip("Ação do Input System (botão) para 'flipar' no trilho: passa para o outro lado dele (em pé <-> de cabeça para baixo). Vazio = flip desligado.")]
    public InputActionReference railFlipAction;

    [Tooltip("Liga o flip no trilho.")]
    public bool railFlipEnabled = true;

    [Tooltip("Velocidade (u/s) com que o Player passa para o outro lado do trilho ao flipar. 0 = instantâneo.")]
    [Min(0f)]
    public float railFlipSlideSpeed = 16f;

    [Tooltip("Tempo (s) mínimo entre dois flips.")]
    [Min(0f)]
    public float railFlipCooldown = 0.2f;

    [Tooltip("Tempo (s) em que a animação 'RailFlip' toca antes de voltar para a de Grind. Só vale se o estado 'RailFlip' existir no Animator.")]
    [Min(0.05f)]
    public float railFlipAnimDuration = 0.25f;

    [Tooltip("Ao PULAR do trilho de cabeça para baixo, inverte a gravidade (estado InvertedAir) para o Player voltar ao trilho. Desligado: o pulo de cabeça para baixo usa a gravidade normal.")]
    public bool railInvertGravityOnJump = true;

    [Tooltip("O Player só conta como 'de cabeça para baixo' se a normal do trilho apontar para baixo mais que isso (0 = horizontal, 1 = totalmente para baixo). Evita inverter em trechos quase verticais de loops.")]
    [Range(0.05f, 1f)]
    public float railInvertedNormalThreshold = 0.3f;

    [Tooltip("Tempo máximo (s) com a gravidade invertida no ar. Passou disso, a gravidade volta ao normal e o Player cai (proteção contra o Player 'voar' para cima).")]
    [Min(0.1f)]
    public float invertedAirMaxTime = 2f;

    [Tooltip("Apertar o botão de flip no ar, de cabeça para baixo, cancela a gravidade invertida e o Player cai normalmente.")]
    public bool railFlipCancelsInvertedAir = true;

    [Header("Manobras (Trilho e Ar)")]
    [Tooltip("Botão da manobra NO TRILHO. Pode ser o mesmo botão da manobra no ar. Vazio = sem manobra no trilho.")]
    public InputActionReference railTrickAction;

    [Tooltip("Botão da manobra NO AR (Rise, Fall e de cabeça para baixo). Vazio = sem manobra no ar.")]
    public InputActionReference airTrickAction;

    [Tooltip("Manobras do TRILHO: estado de animação no Animator (nome idêntico) + quanto tempo ela fica tocando. " +
             "Uma é sorteada a cada manobra, nunca a mesma da anterior. Para criar novas: faça o estado no Animator e adicione aqui.")]
    public List<RailTrick> railTricks = new List<RailTrick>();

    // Lista antiga (só nomes). Convertida sozinha para railTricks (duração 0) ao abrir o Player no editor ou ao dar Play.
    [HideInInspector]
    public List<string> railTrickAnimations = new List<string> { "Manobra_Rail_1" };

    [Tooltip("Manobras do AR: nomes dos estados de animação no Animator (idênticos). Uma é sorteada a cada manobra, nunca a mesma da anterior. Tocam um ciclo completo.")]
    public List<string> airTrickAnimations = new List<string>();

    [Tooltip("Tempo (s) de espera, depois de uma manobra terminar, para poder fazer outra.")]
    [Min(0f)]
    public float trickCooldown = 0.1f;

    [Tooltip("Tempo de transição (s) para a animação da manobra.")]
    [Min(0f)]
    public float trickFadeTime = 0.05f;

    [Tooltip("Proteção: duração máxima (s) de uma manobra. Passou disso, ela é encerrada mesmo que a animação não tenha acabado.")]
    [Min(0.1f)]
    public float trickMaxDuration = 4f;

    [Header("Rail Grinding - Pulo, Queda e Embalo")]
    [Tooltip(
        "Valor do input para BAIXO (MoveInputY) que conta como 'segurando baixo'. Baixo + Pulo = descer do trilho.")]
    [Range(0.1f, 1f)]
    public float railDropInputThreshold = 0.5f;

    [Tooltip(
        "Tempo (s) em que o trilho do qual o Player desceu é ignorado, para ele cair de verdade e não grudar de novo.")]
    [Min(0f)]
    public float railDropIgnoreTime = 0.4f;

    [Tooltip(
        "Se ligado, apertar só BAIXO no trilho troca para o trilho de baixo (quando existir). Desligado (recomendado): baixo só serve para o combo Baixo + Pulo.")]
    public bool railDownSwitchesRail = false;

    [Tooltip(
        "Tempo (s) que o Player mantém a velocidade horizontal do trilho depois de pular, descer ou sair pela ponta. Também vale para voltar ao trilho com a mesma velocidade. 0 = não mantém. Termina ao pousar ou bater na parede.")]
    [Min(0f)]
    public float railMomentumDuration = 2f;

    [Tooltip(
        "Frenagem (u/s²) no ar ao apertar para o lado oposto enquanto mantém o embalo do trilho. O Player freia, vira e acelera de novo.")]
    [Min(0.01f)]
    public float railAirTurnDeceleration = 18f;

    [Tooltip("Velocidade horizontal mínima (u/s) para o Player CONTINUAR no sentido em que vinha ao entrar no trilho, mesmo segurando o lado oposto. " +
             "Nesse caso ele freia (Rail Turn Deceleration) e só depois vira. Abaixo disso, quem decide o sentido é o direcional ou para onde ele olha.")]
    [Min(0f)]
    public float railEntryKeepDirectionSpeed = 2f;

    [Header("Visual do Feio")] [Tooltip("Objeto do sprite que é espelhado")]
    public Transform TurnOverSprite;


    [Header("Orientação do Sprite")]
    [Tooltip("Liga o espelhamento do sprite (escala X negativa) conforme o lado para onde o Player anda.")]
    public bool flipSpriteToFacing = true;

    [Tooltip("Objeto do sprite que é espelhado. Se vazio, usa o mesmo do Rail Visual (ou o objeto do Animator).")]
    public Transform facingVisual;

    [Tooltip(
        "Marque se a arte original olha para a DIREITA (escala X positiva). Desmarque se ela olha para a esquerda.")]
    public bool spriteFacesRight = true;

    [Header("Interação")]
    [Tooltip(
        "Se ligado, o jogador também pode entrar em Interagindo no ar (Rise/Fall). Desligado: só no chão (Idle/Run/TurnOver).")]
    public bool interactAllowedInAir = false;

    [Tooltip("Chamado quando o jogador entra em Interagindo (ex.: abrir a caixa de diálogo, travar a câmera).")]
    public UnityEvent onInteractionStarted;

    [Header("Animação")]
    [Tooltip(
        "Nomes dos estados do Animator que trocam instantaneamente (sem crossfade), evitando que bones e sprites apareçam ao mesmo tempo.")]
    [SerializeField]
    private List<string> instantTransitionAnims = new List<string> {
        "TurnOver",
        "Grind",
        "LedgeGrab"
    };

    [Tooltip("Chamado quando o jogador sai de Interagindo (ex.: fim do diálogo).")]
    public UnityEvent onInteractionEnded;
    [Header("Informações de Som do Personagem")]
    // ------------------------------------------- Musics Variable -------------------------------------------

    public EventInstance PlayerSoundInstance;
    public EventInstance BoostSoundInstance;

    [SerializeField] public EventReference LedgeGrabSound;
    [SerializeField] public EventReference LedgeClimbSound;
    [SerializeField] public EventReference fallSound;
    [SerializeField] public EventReference jumpSound;
    [SerializeField] public EventReference groundedSound;
    [SerializeField] public EventReference idleSound;
    [SerializeField] public EventReference runSound;
    [SerializeField] public EventReference railBoostSound;
    [SerializeField] public EventReference railBoostMaxPowerSound;

    [Header("Componentes e Entrada")] public Rigidbody2D rb;
    public Animator animator;
    public InputActionReference moveAction;
    public InputActionReference jumpAction;
    public InputActionReference interactAction;
    public InputActionReference bookAction;
    [Header("Status (leitura)")] public bool isGrounded;
    public int wallDirection; // -1 = esquerda, 1 = direita, 0 = nenhuma
    public float currentSpeed;
    public Vector2 currentVelocity;
    [SerializeField] private PlayerQuestManager playerQuestManager;
    [SerializeField] private string currentState;
    // ------------------------------------------- Player Info ------------------------------------------------------------------

    [SerializeField] private AvatarData data;
    // ------------------------------------------- Acesso as outras classes do Player -------------------------------------------

    [SerializeField] private PlayerInteractable playerInteractable;

    // ------------------------------------------- State Machine -------------------------------------------
    public PlayerStateMachine StateMachine { get; private set; }
    public IdleState Idle { get; private set; }
    public RunState Run { get; private set; }
    public TurnOverState TurnOver { get; private set; }
    public RiseState Rise { get; private set; }
    public FallState Fall { get; private set; }
    public WallGrabState WallGrab { get; private set; }
    public WallSlideState WallSlide { get; private set; }
    public LedgeGrabState LedgeGrab { get; private set; }
    public LedgeClimbState LedgeClimb { get; private set; }
    public GrindState Grind { get; private set; }
    public InteractState Interact { get; private set; }
    public DeathState Death { get; private set; }
    public RespawnState Respawn { get; private set; }
    public InvertedAirState InvertedAir { get; private set; }

    // ------------------------------------------- Leitura de entrada -------------------------------------------
    public float MoveInput { get; private set; }
    public float MoveInputY { get; private set; }
    public bool JumpHeld { get; private set; }
    public bool HasInput => Mathf.Abs(MoveInput) > 0.1f;

    public float VelocityX => rb.linearVelocity.x;
    public float VelocityY => rb.linearVelocity.y;
    public float Speed => Mathf.Abs(rb.linearVelocity.x);

    public bool WantsToJump => _jumpBufferTimer > 0f && _coyoteTimer > 0f;
    public bool HasJumpBuffer => _jumpBufferTimer > 0f;
    public bool HasCoyoteTime => _coyoteTimer > 0f;
    public bool IsTouchingWall => wallDirection != 0;
    public bool RailBoostPressed => railBoostAction?.action != null && railBoostAction.action.WasPressedThisFrame();
    public bool RailBoostHeld => railBoostAction?.action != null && railBoostAction.action.IsPressed();
    public bool RailFlipPressed => railFlipAction?.action != null && railFlipAction.action.WasPressedThisFrame();

    // Manobras (leitura para o jogo, pontos futuros, VFX)
    public bool IsDoingTrick => _trickKind != TrickKind.None;
    public bool IsDoingRailTrick => _trickKind == TrickKind.Rail;
    public bool IsDoingAirTrick => _trickKind == TrickKind.Air;
    public event Action<bool, string> TrickStarted;   // (foi no trilho?, nome da animação)
    public event Action<bool> TrickEnded;             // (foi no trilho?)

    // ------------------------------------------- Rail: leitura para o jogo / HUD -------------------------------------------
    public bool IsGrinding { get; private set; }
    public float RailCruiseSpeed => Mathf.Min(railCruiseSpeed, maxSpeed);
    public bool RailBoostActive => _railBoostActive;
    public bool RailBoostReady => railBoostMaxCharge > 0f &&
                                  _railBoostCharge >= Mathf.Max(0.01f, Mathf.Min(railBoostMinChargeToStart, railBoostMaxCharge));
    public float RailBoostCharge => _railBoostCharge;
    public float RailBoostMaxCharge => railBoostMaxCharge;
    public float RailBoostChargeNormalized => railBoostMaxCharge > 0f ? Mathf.Clamp01(_railBoostCharge / railBoostMaxCharge) : 0f;
    public bool RailMomentumActive => _railMomentumTimer > 0f;

    // Flip / gravidade invertida (leitura para o jogo, animação, VFX)
    public bool CanRailFlip => railFlipEnabled && railFlipAction != null && Time.time >= _railFlipCooldownUntil;
    public bool IsRailUpsideDown { get; private set; }          // no trilho, de cabeça para baixo (normal apontando para baixo)
    public bool IsGravityInverted => _invertedGravity;          // gravidade invertida ligada (estado InvertedAir)
    public int GravitySign => _invertedGravity ? -1 : 1;        // +1 normal, -1 invertida
    public event Action<RailPath, bool> RailFlipped;            // (trilho, ficou de cabeça para baixo?)

    // Troca de trilho: o evento avisa (trilho de origem, trilho de destino, +1 subiu / -1 desceu)
    public event Action<RailPath, RailPath, int> RailSwitched;
    public bool IsSwitchingRail => _railSwitchAnimTimer > 0f;
    public int LastRailSwitchDirection { get; private set; }

    public bool RailTimeIsUnlimited => !railTimeLimitEnabled || railTimeUpgradeLevels == null ||
                                       railTimeUpgradeLevels.Length == 0 ||
                                       railTimeUpgradeLevel >= railTimeUpgradeLevels.Length;

    public float RailTimeMax => RailTimeIsUnlimited
        ? float.PositiveInfinity
        : Mathf.Max(0f, railTimeUpgradeLevels[Mathf.Max(0, railTimeUpgradeLevel)]);

    public float RailTimeNormalized => RailTimeIsUnlimited
        ? 1f
        : (RailTimeMax > 0f ? Mathf.Clamp01(railTimeRemaining / RailTimeMax) : 0f);

    public bool CanUseRail => RailTimeIsUnlimited || railTimeRemaining >= Mathf.Max(railTimeMinToEnter, 0.01f);

    // ------------------------------------------- Wall Jump & Wall Grab Tracking -------------------------------------------
    public bool IsWallJumpLocked => _wallJumpControlTimer > 0f;
    public int WallJumpLockedDir => _wallJumpDir; // lado DA PAREDE do último jump
    public bool WallJumpOnCooldown => _wallJumpCooldownTimer > 0f;

    public int LastWallJumpSide => _lastWallJumpSide; // -1 / 1 / 0

    // Flag que informa ao RiseState que a velocidade JÁ foi definida pelo DoWallJump
    public bool IsFromWallJump { get; private set; }

    public int LastGrabbedWallSide => _lastGrabbedWallSide;
    public float CurrentWallGrabTimer { get; set; }

    public void ResetWallGrabTimer(int wallDir){
        _lastGrabbedWallSide = wallDir;
        CurrentWallGrabTimer = wallGrabDuration;
    }

    public void DepleteWallGrabTimer(int wallDir){
        _lastGrabbedWallSide = wallDir;
        CurrentWallGrabTimer = 0f;
    }

    // ------------------------------------------- Ledge -------------------------------------------
    public Vector2 LedgeCorner { get; private set; }
    public int LedgeDir { get; private set; }
    public bool CanGrabLedge => _ledgeGrabCooldown <= 0f;

    // ------------------------------------------- Rail Grinding -------------------------------------------
    public RailPath GrindRail { get; private set; }
    public float GrindStartDistance { get; private set; }

    public RailEntry
        GrindEntry { get; private set; } // sentido/lado obrigatórios da entrada (loop); dir = 0 em trilho comum

    public Vector2 FeetPosition => new Vector2(_col.bounds.center.x, _col.bounds.min.y);

    // "Pés" quando o Player está de cabeça para baixo: os pés normais espelhados em volta do pivô (igual ao sprite girado 180°)
    public Vector2 InvertedFeetPosition => new Vector2(_col.bounds.center.x, 2f * rb.position.y - _col.bounds.min.y);
    public float PivotToFeet => rb.position.y - _col.bounds.min.y;
    public Transform RailVisualRoot => railVisual != null ? railVisual : (animator != null ? animator.transform : null);

    public LayerMask EffectiveWallLayer => wallLayer.value != 0 ? wallLayer : groundLayer;

    // Camadas usadas na detecção de quina: parede/chão + plataformas 1 Way
    private LayerMask LedgeLayer => EffectiveWallLayer.value | oneWayPlatformLayer.value;

    // ------------------------------------------- Pulo: velocidade x altura -------------------------------------------
    // Velocidade vertical inicial do pulo comum
    public float JumpStartSpeed => jumpSpeed > 0f ? jumpSpeed : jumpForce;

    // Multiplicador de gravidade na SUBIDA que mantém a altura do Jump Force mesmo com outra velocidade:
    // altura = v² ÷ (2g)  ->  para a mesma altura com v = jumpSpeed, g' = g × (jumpSpeed ÷ jumpForce)²
    public float JumpRiseGravityMultiplier {
        get {
            if (jumpSpeed <= 0f || jumpForce <= 0.01f) return 1f;
            float ratio = jumpSpeed / jumpForce;
            return ratio * ratio;
        }
    }
    // ------------------------------------------- Privados -------------------------------------------
    private Collider2D _col;
    private float _defaultGravity = 1f;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private bool _jumpReleased;
    private bool _isBookOpen;
    // ------------------------------------------- Wall Jump & Wall Grab -------------------------------------------
    private float _wallJumpControlTimer; // bloqueio do controle horizontal
    private int _wallJumpDir; // lado da parede de onde pulou (para manter impulso)
    private int _lastWallJumpSide; // -1/1 — impede dois jumps seguidos do mesmo lado
    private float _wallJumpCooldownTimer;
    private int _lastGrabbedWallSide; // -1/1 — lado da última parede agarrada

    // ------------------------------------------- Ledge -------------------------------------------
    private float _ledgeGrabCooldown;

    // ------------------------------------------- Rail Grinding -------------------------------------------
    private const float SwitchHorizontalTolerance = 1.5f;
    private readonly Collider2D[] _railHits = new Collider2D[8];
    private float _railCooldownUntil;

    // Boost (a carga e os tempos ficam aqui para continuarem contando fora do trilho)
    private bool _railBoostActive;
    private bool _railBoostLocked;   // carga zerou com o botão ainda segurado: só reativa soltando e apertando de novo
    private float _railBoostCharge;
    private float _railBoostRechargeDelayTimer;

    // Manobras: uma camada em cima dos estados atuais (a física do trilho/ar continua sendo a do estado);
    // só controla qual animação toca e por quanto tempo.
    private enum TrickKind { None, Air, Rail }
    private TrickKind _trickKind;
    private int _trickHash;
    private float _trickTimer;
    private float _trickCooldownUntil;
    private bool _trickReached;                 // o Animator já chegou no estado da manobra
    private int _lastAnimHash;                  // última animação pedida pelos estados (volta a ela quando a manobra acaba)
    private float _trickDuration;               // > 0: tempo fixo da manobra (trilho); 0: um ciclo da animação
    private string _lastRailTrickName;          // última manobra sorteada (não repete na próxima)
    private string _lastAirTrickName;
    private Transform _trickFacing;             // Facing Visual acompanhando a inclinação do trilho durante a manobra
    private Vector3 _trickFacingRest;           // posição local "sem girar" (a que o Animator escreve)
    private Vector3 _trickFacingLastSet;        // última posição girada que gravamos
    private Quaternion _trickFacingRot = Quaternion.identity;   // inclinação atual do Rail Visual
    private readonly HashSet<int> _warnedTricks = new HashSet<int>();

    // Flip e gravidade invertida
    private float _railFlipCooldownUntil;
    private bool _invertedGravity;
    private bool _invertedVisualOn;
    private readonly Transform[] _invertedTargets = new Transform[2];   // sprites girados de cabeça para baixo (Facing Visual e/ou Rail Visual)
    private readonly Vector3[] _invertedRest = new Vector3[2];          // posição local original de cada um (a do Animator)
    private readonly Vector3[] _invertedLastSet = new Vector3[2];       // última posição girada que gravamos

    // Tempo no trilho
    private float _railRechargeDelayTimer;

    // Troca de trilho
    private float _railSwitchAnimTimer;

    // Embalo depois de sair do trilho
    private float _railMomentumTimer;
    private float _railMomentumSpeed; // velocidade horizontal com sinal
    private float _railReturnSpeed; // módulo da velocidade ao longo do trilho

    // Trilho ignorado temporariamente (ex.: depois de descer com Baixo + Pulo)
    private RailPath _ignoredRail;
    private float _ignoredRailUntil;

    // Estados que trocam sem crossfade para evitar flash entre bones e sprites
    private readonly HashSet<int> _instantTransitionHashes = new HashSet<int>();

    private void Awake(){
        BuildInstantTransitionSet();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        _col = GetComponent<Collider2D>();
        rb.freezeRotation = true;
        _defaultGravity = rb.gravityScale;
        RefillRailTime();
        RefillRailBoost();

        if (collector == null) {
            collector = GetComponent<PlayerCollector>()
                        ?? GetComponentInChildren<PlayerCollector>()
                        ?? GetComponentInParent<PlayerCollector>();
        }

        if (ledgeGrabVisual == null)
            ledgeGrabVisual = transform.Find("LedgeGrab_Sprite");

        // Lado inicial = o da escala atual do sprite (não força nada ao começar)
        Transform facingRoot = FacingRoot;
        if (facingRoot != null)
            FacingDirection = (facingRoot.localScale.x >= 0f) == spriteFacesRight ? 1 : -1;

        StateMachine = new PlayerStateMachine();
        Idle = new IdleState(this);
        Run = new RunState(this);
        TurnOver = new TurnOverState(this);
        Rise = new RiseState(this);
        Fall = new FallState(this);
        WallGrab = new WallGrabState(this);
        WallSlide = new WallSlideState(this);
        LedgeGrab = new LedgeGrabState(this);
        LedgeClimb = new LedgeClimbState(this);
        Grind = new GrindState(this);
        Interact = new InteractState(this);
        Death = new DeathState(this);
        Respawn = new RespawnState(this);
        InvertedAir = new InvertedAirState(this);

        StateMachine.StateChanged += (_, next) => {
            currentState = next != null ? next.GetType().Name : string.Empty;

            // A manobra só vale dentro dos estados do seu tipo (ar: Rise/Fall/InvertedAir; trilho: Grind)
            if (_trickKind != TrickKind.None && !IsTrickCompatible(next)) CancelTrick(true);
        };

        Time.timeScale = 1;
        _isBookOpen = false;
        BuildInstantTransitionSet();
    }

    private void OnEnable(){
        if (moveAction?.action != null) moveAction.action.Enable();
        if (jumpAction?.action != null) jumpAction.action.Enable();
        if (interactAction?.action != null) interactAction.action.Enable();
        if (railBoostAction?.action != null) railBoostAction.action.Enable();
        if (railFlipAction?.action != null) railFlipAction.action.Enable();
        if (railTrickAction?.action != null) railTrickAction.action.Enable();
        if (airTrickAction?.action != null) airTrickAction.action.Enable();
        if (bookAction?.action != null) bookAction.action.Enable();
        if (collector != null) collector.OnItemCollected += HandleCollectibleCollected;

        GameEvents.System.PauseGame += PausePlayer;
    }

    private void OnDisable(){
        if (moveAction?.action != null) moveAction.action.Disable();
        if (jumpAction?.action != null) jumpAction.action.Disable();
        if (interactAction?.action != null) interactAction.action.Disable();
        if (railBoostAction?.action != null) railBoostAction.action.Disable();
        if (railFlipAction?.action != null) railFlipAction.action.Disable();
        if (railTrickAction?.action != null) railTrickAction.action.Disable();
        if (airTrickAction?.action != null) airTrickAction.action.Disable();
        if (bookAction?.action != null) bookAction.action.Disable();
        if (collector != null) collector.OnItemCollected -= HandleCollectibleCollected;

        GameEvents.System.PauseGame -= PausePlayer;
    }

    private void Start(){
        StateMachine.Initialize(Idle);
        if (railBoostEffect != null) railBoostEffect.SetActive(false);
    }

    // Liga/desliga o efeito visual do boost junto com o boost (só mexe quando muda)
    private void UpdateRailBoostEffect(){
        if (railBoostEffect == null) return;
        if (railBoostEffect.activeSelf != _railBoostActive) railBoostEffect.SetActive(_railBoostActive);
    }

    private void OnValidate(){
        MigrateLegacyRailTricks();
        railCruiseSpeed = Mathf.Min(railCruiseSpeed, maxSpeed);
        railTimeUpgradeLevel = Mathf.Max(0, railTimeUpgradeLevel);
        BuildInstantTransitionSet();
    }

    private void Update(){
        ReadInput();
        CheckGround();
        CheckWall();
        UpdateTimers();
        StateMachine.Tick();
        UpdateTricks();
        UpdateFacing(); // depois do Tick: já considera o estado novo (ex.: TurnOver)
    }

    private void FixedUpdate(){
        StateMachine.PhysicsTick();

        if (rb != null) {
            currentSpeed = rb.linearVelocity.magnitude;
            currentVelocity = rb.linearVelocity;
        }
    }

    private void LateUpdate(){
        UpdateRailBoostEffect();

        // Durante o LedgeGrab, garante que a posição local X do sprite espelhe conforme a direção da quina,
        // já que o Animator sobrescreve o localPosition.x a cada frame (-0.4f na animação original).
        if (StateMachine != null && StateMachine.Current == LedgeGrab) {
            Transform ledge = LedgeVisualRoot;
            if (ledge != null) {
                Vector3 lp = ledge.localPosition;
                float baseX = Mathf.Abs(lp.x);
                if (Mathf.Approximately(baseX, 0f)) baseX = -0.28f;
                lp.x = LedgeDir > 0 ? baseX : -baseX;
                ledge.localPosition = lp;
            }
        }

        // De cabeça para baixo: reaplica a pose DEPOIS do Animator (que sobrescreve o localPosition a cada frame)
        if (_invertedVisualOn) ApplyInvertedPose();

        // Manobra no trilho: mesma coisa para o Facing Visual inclinado junto com o trilho
        if (_trickFacing != null) ApplyTrickFacingPose();
    }

    // ------------------------------------------- Ler Input -------------------------------------------
    private void ReadInput(){
        if (IsDeadOrRespawning) {
            MoveInput = 0f;
            MoveInputY = 0f;
            JumpHeld = false;
            _jumpBufferTimer = 0f;
            _jumpReleased = false;
            return;
        }

        if (IsInteracting) {
            MoveInput = 0f;
            MoveInputY = 0f;
            JumpHeld = false;

            switch (Interact.CurrentType) {
                case InteractType.Dialog:
                    if (interactAction?.action != null && interactAction.action.WasPressedThisFrame()) {
                        GameEvents.Dialog.AdvancedDialogAction();
                    }

                    break;

                case InteractType.QuestBook:
                    if (bookAction?.action != null && bookAction.action.WasPressedThisFrame()) {
                        GameEvents.UI.SetBookVisibility?.Invoke(TypeBook.GameBook, playerQuestManager.PlayerQuest);
                    }

                    break;
            }

            return;
        }

        if (moveAction?.action != null) {
            Vector2 move = moveAction.action.ReadValue<Vector2>();
            MoveInput = move.x;
            MoveInputY = move.y;
        }

        if (jumpAction?.action != null) {
            if (jumpAction.action.WasPressedThisFrame()) _jumpBufferTimer = jumpBufferTime;
            if (jumpAction.action.WasReleasedThisFrame()) _jumpReleased = true;
            JumpHeld = jumpAction.action.IsPressed();
        }

        if (interactAction?.action != null && interactAction.action.WasPressedThisFrame()) {
            playerInteractable?.TryExecutInteraction(data);
        }

        if (bookAction?.action != null && bookAction.action.WasPressedThisFrame()) {
            PausePlayer(!_isBookOpen, PauseTypeEnum.QuestBook);
            GameEvents.UI.SetBookVisibility?.Invoke(TypeBook.GameBook, playerQuestManager.PlayerQuest);
        }
    }

    // -------------------------------------------  Chão   -------------------------------------------


    private void CheckGround(){
        Vector2 origin;
        if (groundCheck != null)
            origin = groundCheck.position;
        else if (_col != null)
            origin = new Vector2(_col.bounds.center.x, _col.bounds.min.y);
        else {
            isGrounded = false;
            return;
        }

        var touchingCollider = Physics2D.OverlapCircle(origin, groundCheckRadius, groundLayer);
        if(touchingCollider != null)
        {
            CurrentGroundLayer = touchingCollider.gameObject.layer;
        }
        bool touching = touchingCollider != null;
        isGrounded = touching && rb.linearVelocity.y <= 0.05f;
    }

    // ------------------------------------------- Parede -------------------------------------------
    private void CheckWall(){
        if (_col == null) {
            wallDirection = 0;
            return;
        }

        Bounds bounds = _col.bounds;
        Vector2 center = bounds.center;
        float rayLength = bounds.extents.x + wallCheckDistance;
        LayerMask mask = EffectiveWallLayer;

        Vector2 originMid = center;
        Vector2 originHigh = new Vector2(center.x, bounds.max.y - 0.2f);

        bool hitLeft = Physics2D.Raycast(originMid, Vector2.left, rayLength, mask) ||
                       Physics2D.Raycast(originHigh, Vector2.left, rayLength, mask);
        bool hitRight = Physics2D.Raycast(originMid, Vector2.right, rayLength, mask) ||
                        Physics2D.Raycast(originHigh, Vector2.right, rayLength, mask);

        if (hitLeft && hitRight) wallDirection = MoveInput < -0.1f ? -1 : MoveInput > 0.1f ? 1 : 0;
        else if (hitLeft) wallDirection = -1;
        else if (hitRight) wallDirection = 1;
        else wallDirection = 0;
    }

    // ------------------------------------------- Timers -------------------------------------------
    private void UpdateTimers(){
        if (isGrounded) {
            _coyoteTimer = coyoteTime;
            _lastWallJumpSide = 0; // reseta restrição de lado ao tocar o chão
            _lastGrabbedWallSide = 0; // reseta parede do grab ao tocar o chão
            CurrentWallGrabTimer = wallGrabDuration;
        }
        else {
            _coyoteTimer -= Time.deltaTime;
        }

        if (_jumpBufferTimer > 0f) _jumpBufferTimer -= Time.deltaTime;
        if (_wallJumpControlTimer > 0f) _wallJumpControlTimer -= Time.deltaTime;
        if (_wallJumpCooldownTimer > 0f) _wallJumpCooldownTimer -= Time.deltaTime;
        if (_ledgeGrabCooldown > 0f) _ledgeGrabCooldown -= Time.deltaTime;

        UpdateRailTimers();
    }

    // Boost, tempo no trilho e embalo. Contam dentro e fora do trilho.
    private void UpdateRailTimers(){
        float dt = Time.deltaTime;

        // Boost: drena carga enquanto ativo; após desativar e passar o delay, recarrega sozinho.
        if (_railBoostCharge > railBoostMaxCharge) _railBoostCharge = railBoostMaxCharge;

        // Soltou o botão: libera o travamento (ver abaixo), mesmo fora do trilho
        if (_railBoostLocked && !RailBoostHeld) _railBoostLocked = false;

        if (_railBoostActive) {
            if (!IsGrinding) {
                StopRailBoost();
            }
            else {
                _railBoostCharge = Mathf.Max(0f, _railBoostCharge - railBoostDrainRate * dt);
                _railBoostRechargeDelayTimer = railBoostRechargeDelay;
                if (_railBoostCharge <= 0f) {
                    // Zerou com o botão segurado: trava até soltar e apertar de novo (senão reativaria sozinho
                    // a cada pedacinho de carga que o item coletável ou a recarga devolver)
                    _railBoostLocked = !railBoostToggle && RailBoostHeld;   // só no modo segurar
                    StopRailBoost();
                }
            }
        }
        else {
            if (_railBoostRechargeDelayTimer > 0f) {
                _railBoostRechargeDelayTimer -= dt;
            }
            else
            {
                if (_railBoostCharge < railBoostMaxCharge && railBoostRechargeRate > 0f)
                {
                    _railBoostCharge = Mathf.Min(railBoostMaxCharge, _railBoostCharge + railBoostRechargeRate * dt);
                    if(_railBoostCharge == railBoostMaxCharge)
                        PlayBoostSounds(railBoostMaxPowerSound);                        
                }
            } 
        }

        // Tempo no trilho: recarrega fora do trilho, depois de uma espera
        float max = RailTimeMax;
        if (railTimeRemaining > max) railTimeRemaining = max;

        if (!IsGrinding && !RailTimeIsUnlimited) {
            if (_railRechargeDelayTimer > 0f) _railRechargeDelayTimer -= dt;
            else if (railTimeRechargeRate > 0f)
                railTimeRemaining = Mathf.Min(max, railTimeRemaining + railTimeRechargeRate * dt);
        }

        // Animação de troca de trilho: ao acabar volta para a animação de Grind
        if (_railSwitchAnimTimer > 0f) {
            _railSwitchAnimTimer -= dt;
            if (_railSwitchAnimTimer <= 0f) {
                _railSwitchAnimTimer = 0f;
                if (IsGrinding) PlayAnimation(PlayerAnim.Grind);
            }
        }

        // Embalo: acaba pelo tempo ou ao pousar
        if (_railMomentumTimer > 0f) {
            _railMomentumTimer -= dt;
            if (_railMomentumTimer <= 0f || isGrounded) ClearRailMomentum();
        }
    }


    // -------------------------------------------  API do Wall Grab / Wall Jump -------------------------------------------


    // Retorna true se o jogador pode se agarrar à parede naquela direção.
    public bool CanWallGrab(int wallDir){
        if (!wallGrabEnabled) return false;
        if (wallDir == 0) return false;
        if (isGrounded) return false;

        // Se for a mesma parede e o tempo de grab nela já esgotou, não reseta nem agarra novamente
        if (wallDir == _lastGrabbedWallSide && CurrentWallGrabTimer <= 0f) {
            return false;
        }

        // Durante o lockout de wall jump, impede re-agarrar a MESMA parede de onde saltou.
        // Isso evita entrar imediatamente de volta no WallGrab antes de se afastar da parede.
        if (IsWallJumpLocked && wallDir == WallJumpLockedDir) return false;

        // Fora do lockout: o jogador precisa estar segurando em direção à parede.
        // Durante o lockout (indo para a parede oposta), o grab da parede oposta é permitido.
        if (!IsWallJumpLocked) {
            bool holdingTowards = (wallDir > 0 && MoveInput > 0.1f) ||
                                  (wallDir < 0 && MoveInput < -0.1f);
            if (!holdingTowards) return false;
        }

        return true;
    }

    // Retorna true se o jogador pode deslizar pela parede (WallSlide).
    public bool CanWallSlide(int wallDir){
        if (wallDir == 0) return false;
        if (isGrounded) return false;
        if (IsWallJumpLocked && wallDir == WallJumpLockedDir) return false;

        bool holdingTowards = (wallDir > 0 && MoveInput > 0.1f) ||
                              (wallDir < 0 && MoveInput < -0.1f);
        return holdingTowards;
    }

    // Retorna true se o jogador pode fazer Wall Jump nessa direção de parede.
    public bool CanWallJump(int wallDir){
        if (!wallJumpEnabled) return false;
        if (wallDir == 0) return false;
        if (isGrounded) return false;
        if (WallJumpOnCooldown) return false;
        // Alterna lados: não pode pular duas vezes do mesmo lado consecutivo
        return wallDir != _lastWallJumpSide;
    }

    // Executa o Wall Jump: sempre lança o jogador para o lado OPOSTO à parede, independente do input atual.
    public void DoWallJump(int wallDir){
        _lastWallJumpSide = wallDir;
        _wallJumpDir = wallDir;
        _wallJumpControlTimer = wallJumpControlLockDuration;
        _wallJumpCooldownTimer = wallJumpCooldown;
        IsFromWallJump = true; // sinaliza ao RiseState que NÃO deve resetar a velocidade
        ConsumeJump();

        // A direção do salto é SEMPRE oposta à parede
        float jumpDirX = -wallDir;
        rb.linearVelocity = new Vector2(jumpDirX * wallJumpHorizontalForce, wallJumpForce);
    }

    /// <summary>Chamado por RiseState.Enter para consumir a flag após usar.</summary>
    public void ClearWallJumpFlag() => IsFromWallJump = false;

    //------------------------------------------- API do Ledge Grab -------------------------------------------
    public bool CheckLedge(out Vector2 cornerPos, out int ledgeDir){
        cornerPos = Vector2.zero;
        ledgeDir = 0;

        if (_col == null || !CanGrabLedge || isGrounded) return false;

        Bounds bounds = _col.bounds;
        LayerMask mask = LedgeLayer;

        int[] testDirs;
        if (wallDirection != 0) testDirs = new[] { wallDirection };
        else if (MoveInput > 0.1f) testDirs = new[] { 1, -1 };
        else if (MoveInput < -0.1f) testDirs = new[] { -1, 1 };
        else testDirs = new[] { 1, -1 };

        foreach (int dir in testDirs) {
            Vector2 dirVec = new Vector2(dir, 0f);

            // 1. Raio no peito/ombro — deve acertar a parede
            Vector2 chestOrigin = new Vector2(bounds.center.x, bounds.center.y + bounds.extents.y * 0.3f);
            float forwardDist = bounds.extents.x + ledgeCheckDistance;
            RaycastHit2D wallHit = Physics2D.Raycast(chestOrigin, dirVec, forwardDist, mask);
            if (!wallHit) continue;

            // Plataforma 1 Way: só vale se for uma PONTA (face lateral). Ignora quando o Player
            // está atravessando a plataforma por baixo (centro dentro do collider).
            if (IsOneWayPlatform(wallHit.collider) && !IsOneWayEdgeHit(wallHit, chestOrigin, dir)) continue;

            // 2. Raio acima da cabeça — deve ser espaço livre
            Vector2 headOrigin = new Vector2(bounds.center.x, bounds.max.y + 0.15f);
            if (Physics2D.Raycast(headOrigin, dirVec, forwardDist, mask)) continue;

            // 3. Raio vertical para achar a quina
            Vector2 downOrigin = new Vector2(wallHit.point.x + dir * 0.05f, bounds.max.y + 0.3f);
            RaycastHit2D downHit = Physics2D.Raycast(downOrigin, Vector2.down, bounds.size.y, mask);
            if (!downHit) continue;

            // Plataforma 1 Way: se o raio já começou dentro do collider, não existe quina de verdade
            if (downHit.fraction <= 0f && IsOneWayPlatform(downHit.collider)) continue;

            float ledgeY = downHit.point.y;
            if (ledgeY >= bounds.center.y && ledgeY <= bounds.max.y + 0.3f) {
                cornerPos = new Vector2(wallHit.point.x, ledgeY);
                ledgeDir = dir;
                return true;
            }
        }

        return false;
    }

    // True se o collider é uma plataforma 1 Way: está na camada de plataformas ou usa Platform Effector 2D com Use One Way
    private bool IsOneWayPlatform(Collider2D c){
        if (c == null) return false;
        if (((1 << c.gameObject.layer) & oneWayPlatformLayer.value) != 0) return true;

        return c.usedByEffector && c.TryGetComponent(out PlatformEffector2D effector) && effector.useOneWay;
    }

    // Valida se o raio do peito acertou a PONTA de uma plataforma 1 Way:
    //   - o raio não pode ter começado dentro do collider (Player atravessando a plataforma);
    //   - a superfície acertada precisa ser uma face lateral virada para o Player.
    private bool IsOneWayEdgeHit(RaycastHit2D wallHit, Vector2 origin, int dir){
        if (wallHit.fraction <= 0f || wallHit.collider.OverlapPoint(origin)) return false;
        return wallHit.normal.x * dir < -0.5f;
    }

    public void GrabLedge(Vector2 corner, int dir){
        LedgeCorner = corner;
        LedgeDir = dir;
        SetFacing(-dir); // olha para a quina já no primeiro frame
        rb.linearVelocity = Vector2.zero;
        SetGravityMultiplier(0f);
        transform.position = new Vector3(
            corner.x - dir * ledgeGrabOffset.x,
            corner.y - ledgeGrabOffset.y,
            transform.position.z);
    }

    public void StartLedgeCooldown() => _ledgeGrabCooldown = 0.3f;

    // Ao soltar a quina de propósito: tempo editável (ledgeDropCooldown)
    public void StartLedgeDropCooldown() => _ledgeGrabCooldown = Mathf.Max(_ledgeGrabCooldown, ledgeDropCooldown);

    // ------------------------------------------- API do Rail Grinding -------------------------------------------

    // Tenta entrar no grind. Retorna true se trocou de estado (quem chamou deve dar return).
    public bool TryEnterGrind(){
        if (!railGrindEnabled || _col == null || Time.time < _railCooldownUntil)
            return false;

        if (!CanUseRail) return false; // sem tempo de trilho sobrando

        bool manualRequest = railGrindInput != null &&
                             railGrindInput.action.WasPressedThisFrame();

        // Com a gravidade invertida "cair" é subir: a velocidade vertical é medida no referencial do Player
        bool automaticRequest = !isGrounded &&
                                VelocityY * GravitySign <= railMaxAttachRiseSpeed;

        if (!manualRequest && !automaticRequest)
            return false;

        if (!FindRail(manualRequest, out RailPath rail, out RailEntry entry))
            return false;

        GrindRail = rail;
        GrindStartDistance = entry.distance;
        GrindEntry = entry;
        ClearRailReentry();
        StateMachine.ChangeState(Grind);

        return true;
    }

    // Procura o trilho mais próximo dos pés
    private bool FindRail(bool manualRequest, out RailPath best, out RailEntry bestEntry){
        best = null;
        bestEntry = default;

        // De cabeça para baixo (gravidade invertida) os "pés" do Player ficam em cima e o trilho é procurado acima dele
        int gSign = GravitySign;
        Vector2 feet = gSign > 0 ? FeetPosition : InvertedFeetPosition;
        int count = OverlapRails(feet, railCheckRadius);
        float bestSqr = float.MaxValue;

        for (int i = 0; i < count; i++) {
            if (!_railHits[i].TryGetComponent(out RailPath rail)) continue;
            if (!rail.isActiveAndEnabled || !rail.IsValid) continue;
            if (IsRailIgnored(rail)) continue;

            if (!manualRequest && !rail.autoGrab) continue;

            // O trilho decide se aceita o Player e onde (trilho comum: ponto mais próximo; loop: pela entrada, no sentido e lado certos, ou reentrada)
            if (!rail.TryGetEntry(feet, rb.position, rb.linearVelocity, railCheckRadius, GetRailReentry(rail),
                    out RailEntry entry)) continue;
            Vector2 point = rail.GetPoint(entry.distance);

            // Ignora trilhos "do outro lado" dos pés (vindo por baixo; no invertido, vindo por cima)
            if (!manualRequest && (point.y - feet.y) * gSign > railAboveTolerance) continue;

            float sqr = (point - feet).sqrMagnitude;

            if (sqr < bestSqr) {
                bestSqr = sqr;
                best = rail;
                bestEntry = entry;
            }
        }

        return best != null;
    }

    // Trilho vizinho para trocar durante o grind. vertical: +1 = acima, -1 = abaixo.
    public bool FindNeighborRail(RailPath current, int vertical, out RailPath best, out RailEntry bestEntry){
        best = null;
        bestEntry = default;
        if (_col == null) return false;

        Vector2 feet = FeetPosition;
        int count = OverlapRails(feet, railSwitchRange);
        float bestDy = float.MaxValue;

        for (int i = 0; i < count; i++) {
            if (!_railHits[i].TryGetComponent(out RailPath rail) || rail == current) continue;
            if (!rail.isActiveAndEnabled || !rail.IsValid) continue;
            if (IsRailIgnored(rail)) continue;

            // Trocar de trilho nunca usa a reentrada: para entrar em um loop vale só a entrada normal
            if (!rail.TryGetEntry(feet, rb.position, rb.linearVelocity, railSwitchRange, default,
                    out RailEntry entry)) continue;
            Vector2 point = rail.GetPoint(entry.distance);

            float dy = (point.y - feet.y) * vertical; // positivo = está na direção pedida
            if (dy < 0.1f || Mathf.Abs(point.x - feet.x) > SwitchHorizontalTolerance) continue;

            if (dy < bestDy) {
                bestDy = dy;
                best = rail;
                bestEntry = entry;
            }
        }

        return best != null;
    }

    private int OverlapRails(Vector2 center, float radius){
        var filter = new ContactFilter2D();
        filter.SetLayerMask(railLayer);
        filter.useTriggers = true; // o collider do trilho é trigger
        return Physics2D.OverlapCircle(center, radius, filter, _railHits);
    }

    public void StartRailCooldown() => _railCooldownUntil = Time.time + railReattachCooldown;

    // ------------------------------------------- Orientação do sprite (espelhar o X) -------------------------------------------

    // Lado do mundo para onde o Player olha: +1 direita, -1 esquerda
    public int FacingDirection { get; private set; } = 1;

    private Transform FacingRoot => facingVisual != null ? facingVisual : RailVisualRoot;
    private Transform TurnFacing => TurnOverSprite != null ? TurnOverSprite : RailVisualRoot;

    public void SetFacing(int direction){
        if (direction == 0) return;

        FacingDirection = direction > 0 ? 1 : -1;
        ApplyVisualFlip(FacingDirection);
    }

    // Usado pelo GrindState (no trilho o espelho segue o sentido do trilho, não o lado do mundo)
    public void SetVisualFlip(float sign) => ApplyVisualFlip(sign);

    // Igual ao SetFacing, mas para o Player de cabeça para baixo (sprite girado 180°: o espelho do X compensa a rotação)
    public void SetFacingInverted(int direction){
        if (direction == 0) return;

        FacingDirection = direction > 0 ? 1 : -1;
        ApplyVisualFlip(railTiltVisual ? -FacingDirection : FacingDirection);
    }

    private void ApplyVisualFlip(float sign){
        if (!flipSpriteToFacing) return;

        FlipTransform(FacingRoot, sign);
        FlipTransform(TurnFacing, sign);

        if (railFlipVisual && railVisual != null && railVisual != FacingRoot) {
            FlipTransform(railVisual, sign);
        }

        Transform ledge = LedgeVisualRoot;
        if (ledge != null && ledge != FacingRoot) {
            FlipTransform(ledge, sign);
        }

    }

    private void FlipTransform(Transform t, float sign){
        if (t == null) return;

        Vector3 scale = t.localScale;
        float wanted = Mathf.Abs(scale.x) * (sign >= 0f ? 1f : -1f) * (spriteFacesRight ? 1f : -1f);

        if (!Mathf.Approximately(scale.x, wanted)) {
            scale.x = wanted;
            t.localScale = scale;
        }
    }

    // Segue o input (ou a velocidade). Estados especiais seguram o lado:
    //   - TurnOver: mantém o lado ANTIGO durante a animação, para ela não tocar espelhada ao contrário.
    //     Ao terminar o TurnOver, o lado novo é aplicado.
    //   - Grind: o GrindState controla. Interagindo: mantém. Parede e quina: sempre olham para a parede.
    private void UpdateFacing(){
        if (!flipSpriteToFacing || StateMachine == null) return;

        PlayerState current = StateMachine.Current;
        if (current == Grind || current == Interact || current == TurnOver || current == Death || current == Respawn) return;

        // Quina: sempre olha para a parede/quina (LedgeDir = lado da quina), não importa como chegou
        if (current == LedgeGrab || current == LedgeClimb) {
            if (LedgeDir != 0) SetFacing(LedgeDir);
            return;
        }

        if (current == WallGrab || current == WallSlide) {
            if (wallDirection != 0) SetFacing(-wallDirection);
            return;
        }


        int direction = 0;
        if (HasInput && !IsWallJumpLocked) direction = MoveInput > 0f ? 1 : -1;
        else if (Mathf.Abs(VelocityX) > 0.1f) direction = VelocityX > 0f ? 1 : -1;

        if (direction == 0) return;

        // De cabeça para baixo o sprite está girado 180°, então o espelho do X é o contrário
        if (current == InvertedAir) SetFacingInverted(direction);
        else SetFacing(direction);
    }

    // ------------------------------------------- Interação (diálogo, NPCs, objetos) -------------------------------------------

    // C#: player.InteractionStarted += ...  (os mesmos avisos existem como UnityEvent no Inspector)
    public event Action InteractionStarted;
    public event Action InteractionEnded;

    // Flag de leitura: o jogador está no estado Interagindo (movimento desabilitado)
    public bool IsInteracting => StateMachine != null && StateMachine.Current == Interact;
    public bool IsDeadOrRespawning => StateMachine != null && (StateMachine.Current == Death || StateMachine.Current == Respawn);

    public void EnterDeathState(){
        if (StateMachine == null || IsDeadOrRespawning) return;
        StateMachine.ChangeState(Death);
    }

    public void EnterRespawnState(){
        if (StateMachine == null) return;
        StateMachine.ChangeState(Respawn);
    }

    public void FinishRespawnState(){
        if (StateMachine == null || StateMachine.Current != Respawn) return;
        StateMachine.ChangeState(isGrounded ? Idle : Fall);
    }

    // Só pode começar a interagir parado no chão (ou no ar, se permitido) e fora de outro estado especial
    public bool CanInteract {
        get {
            if (!enabled || StateMachine == null || IsInteracting || IsDeadOrRespawning) return false;

            PlayerState current = StateMachine.Current;
            if (current is GroundedState) return true;

            return interactAllowedInAir && (current == Rise || current == Fall);
        }
    }

    // ------------------------------------------- Rail: tempo, boost, embalo -------------------------------------------

    // Chamado pelo GrindState ao entrar (true) e sair (false) do trilho
    // Chamado pelo GrindState quando o Player troca de trilho (ponto único para animação, som, efeitos...)
    public void NotifyRailSwitched(RailPath from, RailPath to, int direction){
        LastRailSwitchDirection = direction;
        _railSwitchAnimTimer = railSwitchAnimDuration;

        // Sem animação própria ainda: reaproveita a de pulo
        bool hasOwn = animator != null && animator.runtimeAnimatorController != null &&
                      animator.HasState(0, PlayerAnim.RailSwitch);
        PlayAnimation(hasOwn ? PlayerAnim.RailSwitch : PlayerAnim.Rise);

        RailSwitched?.Invoke(from, to, direction);
    }

    // Chamado pelo GrindState quando o Player flipa de lado no trilho.
    public void NotifyRailFlipped(RailPath rail, bool upsideDown){
        _railFlipCooldownUntil = Time.time + railFlipCooldown;
        IsRailUpsideDown = upsideDown;

        // Só toca se o estado "RailFlip" existir no Animator (sem ele, continua a animação de Grind)
        bool hasOwn = animator != null && animator.runtimeAnimatorController != null &&
                      animator.HasState(0, PlayerAnim.RailFlip);
        if (hasOwn) {
            _railSwitchAnimTimer = railFlipAnimDuration;   // reaproveita o timer que devolve para a animação de Grind
            PlayAnimation(PlayerAnim.RailFlip);
        }

        RailFlipped?.Invoke(rail, upsideDown);
    }

    // Atualizado pelo GrindState a cada frame (para animação, VFX, etc.)
    public void SetRailUpsideDown(bool upsideDown) => IsRailUpsideDown = upsideDown;

    // Ao pular do trilho, o Player inverte a gravidade se estiver de cabeça para baixo (normal apontando para baixo)
    public bool ShouldInvertGravity(Vector2 railNormal) =>
        railInvertGravityOnJump && railNormal.y <= -railInvertedNormalThreshold;

    // Gravidade invertida: o Player "cai" para cima. Qualquer SetGravityMultiplier() volta ao normal.
    public void SetInvertedGravity(float multiplier){
        _invertedGravity = true;
        rb.gravityScale = -_defaultGravity * Mathf.Abs(multiplier);
    }

    // Tem chão/teto (camada Ground) encostado na cabeça do collider? Usado no estado de gravidade invertida.
    public bool IsTouchingCeiling(){
        if (_col == null) return false;
        Bounds b = _col.bounds;
        Vector2 origin = new Vector2(b.center.x, b.max.y);
        return Physics2D.OverlapCircle(origin, groundCheckRadius, groundLayer) != null;
    }

    // Gira o sprite 180° (de cabeça para baixo) enquanto a gravidade está invertida, e restaura ao sair.
    // Chamado todo frame pelo InvertedAirState (o Animator pode sobrescrever a posição local).
    // Gira cada sprite 180° em volta do pivô do Player. O Animator reescreve o localPosition a cada frame (animação com ossos);
    // se a posição atual for diferente da que NÓS gravamos, é a do Animator e vira a nova "posição de repouso" a girar.
    private void ApplyInvertedPose(){
        if (!railTiltVisual) return;

        Quaternion upside = Quaternion.Euler(0f, 0f, 180f);
        for (int i = 0; i < 2; i++) {
            Transform t = _invertedTargets[i];
            if (t == null) continue;

            Vector3 cur = t.localPosition;
            if ((cur - _invertedLastSet[i]).sqrMagnitude > 1e-8f) _invertedRest[i] = cur;

            Vector3 pos = upside * _invertedRest[i];
            t.localRotation = upside;
            t.localPosition = pos;
            _invertedLastSet[i] = pos;
        }
    }

    // Gira o Facing Visual (sprites de pulo/queda, etc.) E o Rail Visual (sprite do grind), que podem ser objetos diferentes.
    // Se um for filho do outro, gira só o pai (senão giraria 360° e voltaria ao normal).
    public void SetInvertedVisual(bool inverted){
        if (inverted) {
            if (!_invertedVisualOn) {
                _invertedVisualOn = true;

                Transform a = FacingRoot;
                Transform b = RailVisualRoot;
                if (a == b || (a != null && b != null && b.IsChildOf(a))) b = null;       // b dentro de a: só a
                else if (a != null && b != null && a.IsChildOf(b)) { a = b; b = null; }    // a dentro de b: só b

                _invertedTargets[0] = a;
                _invertedTargets[1] = b;
                for (int i = 0; i < 2; i++) {
                    if (_invertedTargets[i] == null) continue;
                    _invertedRest[i] = _invertedTargets[i].localPosition;
                    _invertedLastSet[i] = new Vector3(1e9f, 1e9f, 1e9f);   // força a 1ª leitura a valer como "posição do Animator"
                }
            }

            ApplyInvertedPose();
            ApplyVisualFlip(railTiltVisual ? -FacingDirection : FacingDirection);
        }
        else if (_invertedVisualOn) {
            _invertedVisualOn = false;

            for (int i = 0; i < 2; i++) {
                Transform t = _invertedTargets[i];
                if (t == null) continue;

                t.localRotation = Quaternion.identity;
                t.localPosition = _invertedRest[i];
                _invertedTargets[i] = null;
            }

            ApplyVisualFlip(FacingDirection);
        }
    }

    public void SetRailGrinding(bool grinding){
        GameEvents.Audio.SetRailGrinding?.Invoke(grinding);
        IsGrinding = grinding;
        if (!grinding) IsRailUpsideDown = false;
        if (!grinding) _railSwitchAnimTimer = 0f;
        if (!grinding) _railRechargeDelayTimer = railTimeRechargeDelay;
    }

    // Gasta tempo do trilho. Retorna false quando o tempo acabou (o GrindState solta o Player).
    public bool DrainRailTime(float deltaTime){
        if (RailTimeIsUnlimited) return true;
        railTimeRemaining = Mathf.Max(0f, railTimeRemaining - deltaTime);
        return railTimeRemaining > 0f;
    }

    public void RefillRailTime() => railTimeRemaining = RailTimeMax;

    // Sobe um nível de upgrade e enche o tempo. Retorna false se já está ilimitado.
    public bool UpgradeRailTime(){
        if (RailTimeIsUnlimited) return false;
        railTimeUpgradeLevel++;
        RefillRailTime();
        return true;
    }

    public void SetRailTimeLevel(int level){
        railTimeUpgradeLevel = Mathf.Max(0, level);
        RefillRailTime();
    }

    // Controla o boost por botão segurado: ativa se tiver carga suficiente e desativa ao soltar.
    // Chamado pelo GrindState todo frame: lê o botão do boost no modo escolhido (alternar ou segurar).
    public void UpdateRailBoostInput(){
        if (!railBoostToggle) {
            SetRailBoostInput(RailBoostHeld);
            return;
        }

        // Alternar: cada aperto inverte. Sem carga suficiente, o aperto não liga.
        // Desliga sozinho quando a carga zera ou ao sair do trilho (UpdateRailTimers).
        if (!RailBoostPressed) return;

        if (_railBoostActive) {
            StopRailBoost();
        }
        else if (RailBoostReady) {
            _railBoostActive = true;
            PlayBoostSounds(railBoostSound);
            _railBoostRechargeDelayTimer = railBoostRechargeDelay;
        }
    }

    // Modo segurar: ativa enquanto o botão estiver segurado (se tiver carga) e desativa ao soltar.
    public void SetRailBoostInput(bool held){
        if (!held) _railBoostLocked = false;

        if (held) {
            if (!_railBoostActive && !_railBoostLocked && RailBoostReady) {
                _railBoostActive = true;
                _railBoostRechargeDelayTimer = railBoostRechargeDelay;
            }
        }
        else if (_railBoostActive) {
            StopRailBoost();
            PlayPlayerSounds(runSound);
        }
    }

    public void StopRailBoost(){
        if (!_railBoostActive) return;
        _railBoostActive = false;
        _railBoostRechargeDelayTimer = railBoostRechargeDelay;
    }

    public void AddRailBoostCharge(float amount){
        if (amount <= 0f || railBoostMaxCharge <= 0f) return;
        _railBoostCharge = Mathf.Min(railBoostMaxCharge, _railBoostCharge + amount);

        if(_railBoostCharge == railBoostMaxCharge)
            PlayBoostSounds(railBoostMaxPowerSound);
    }

    public void RefillRailBoost() => _railBoostCharge = Mathf.Max(0f, railBoostMaxCharge);

    private void HandleCollectibleCollected(int amount){
        if (amount <= 0 || railBoostCollectibleRecharge <= 0f) return;
        AddRailBoostCharge(amount * railBoostCollectibleRecharge);
    }

    // Guarda a velocidade do trilho: no ar mantém a velocidade horizontal e, se voltar ao trilho, recupera o módulo.
    public void BeginRailMomentum(float horizontalVelocity, float railSpeed){
        if (railMomentumDuration <= 0f) {
            ClearRailMomentum();
            return;
        }

        _railMomentumTimer = railMomentumDuration;
        _railMomentumSpeed = horizontalVelocity;
        StoreRailReturnSpeed(railSpeed);
    }

    public void StoreRailReturnSpeed(float speed) => _railReturnSpeed = Mathf.Abs(speed);

    // Recupera a velocidade guardada, uma única vez, enquanto o embalo estiver ativo
    public bool TryConsumeRailReturnSpeed(out float speed){
        speed = _railReturnSpeed;
        if (_railMomentumTimer <= 0f || _railReturnSpeed <= 0f) return false;

        _railReturnSpeed = 0f;
        return true;
    }

    public void ClearRailMomentum(){
        _railMomentumTimer = 0f;
        _railMomentumSpeed = 0f;
        _railReturnSpeed = 0f;
    }

    // Ignora um trilho por alguns segundos (ex.: depois de descer com Baixo + Pulo)
    public void IgnoreRailTemporarily(RailPath rail, float seconds){
        _ignoredRail = rail;
        _ignoredRailUntil = Time.time + seconds;
    }

    // ------------------------------------------- Reentrada em loops -------------------------------------------
    // Ao sair de um loop no ar (pulo ou tempo esgotado), lembra o sentido e o lado. Por um tempo, o loop aceita o Player
    // de volta em QUALQUER ponto (pelo lado de dentro), em vez de só pela zona de entrada.
    private RailPath _reentryRail;
    private int _reentryDir;
    private float _reentryNormalSign;
    private float _reentryUntil;

    public void StoreRailReentry(RailPath rail, int dir, float normalSign){
        float window = rail != null ? rail.ReentryWindow : 0f;
        if (window <= 0f) {
            ClearRailReentry();
            return;
        }

        _reentryRail = rail;
        _reentryDir = dir;
        _reentryNormalSign = normalSign;
        _reentryUntil = Time.time + window;
    }

    public void ClearRailReentry(){
        _reentryRail = null;
        _reentryUntil = 0f;
    }

    // Reentrada válida para este trilho (some ao pousar no chão ou quando a janela acaba)
    private RailReentry GetRailReentry(RailPath rail){
        if (rail == null || rail != _reentryRail || Time.time >= _reentryUntil || isGrounded)
            return default;

        return new RailReentry { active = true, dir = _reentryDir, normalSign = _reentryNormalSign };
    }

    // Velocidade mínima de lançamento ao sair pela ponta de um trilho (0 = sem lançamento)
    public float GetRailEndLaunchSpeed(RailPath rail){
        if (rail == null) return 0f;

        switch (rail.endLaunch) {
            case RailEndLaunch.PlayerDefault: return railEndLaunchForce;
            case RailEndLaunch.Custom: return rail.customEndLaunchForce;
            default: return 0f;
        }
    }

    private bool IsRailIgnored(RailPath rail) => rail == _ignoredRail && Time.time < _ignoredRailUntil;

    // Mantém a velocidade horizontal do trilho no ar. Retorna true se controlou o movimento neste passo.
    //   - Acima da maxSpeed (ex.: boost do rail + pulo): desacelera até a maxSpeed usando overspeedDeceleration.
    //   - Apertar para o lado oposto: freia aos poucos até parar; depois o controle normal vira e acelera de novo.
    //   - Bateu em algo (perdeu velocidade) ou pousou: o embalo termina.
    private bool HandleRailMomentum(float input){
        if (_railMomentumTimer <= 0f || isGrounded) return false;

        float dt = Time.fixedDeltaTime;
        float vx = rb.linearVelocity.x;

        if (Mathf.Abs(vx) < Mathf.Abs(_railMomentumSpeed) * 0.5f) {
            ClearRailMomentum();
            return false;
        }

        if (input * _railMomentumSpeed < -0.001f) {
            _railMomentumSpeed = Mathf.MoveTowards(_railMomentumSpeed, 0f, railAirTurnDeceleration * dt);
            rb.linearVelocity = new Vector2(_railMomentumSpeed, rb.linearVelocity.y);

            if (Mathf.Approximately(_railMomentumSpeed, 0f)) {
                ClearRailMomentum();
                return false;
            }

            return true;
        }

        if (Mathf.Abs(_railMomentumSpeed) > maxSpeed + 0.01f) {
            float cappedTarget = Mathf.Sign(_railMomentumSpeed) * maxSpeed;
            _railMomentumSpeed = Mathf.MoveTowards(_railMomentumSpeed, cappedTarget, GetOverspeedDecelerationRate() * dt);
        }

        rb.linearVelocity = new Vector2(_railMomentumSpeed, rb.linearVelocity.y);
        return true;
    }

    private float GetOverspeedDecelerationRate(){
        float speedRange = railBoostMaxSpeed > maxSpeed ? (railBoostMaxSpeed - maxSpeed) : maxSpeed;
        return speedRange / Mathf.Max(0.01f, overspeedDeceleration);
    }


    //  ------------------------------------------- Ferramentas de movimento usadas pelos states -------------------------------------------
    public void ConsumeJump(){
        _jumpBufferTimer = 0f;
        _coyoteTimer = 0f;
        _jumpReleased = false;
    }

    public bool ConsumeJumpRelease(){
        bool released = _jumpReleased;
        _jumpReleased = false;
        return released;
    }

    public bool IsReversing(float minSpeed){
        return (VelocityX > minSpeed && MoveInput < -0.1f) ||
               (VelocityX < -minSpeed && MoveInput > 0.1f);
    }

    // Move o personagem horizontalmente
    // Durante o lock do Wall Jump, o impulso da parede é preservado sem ser cancelado pelo input
    // Após o lock, o jogador retoma controle total
    public void MoveHorizontal(float input, bool braking = false){
        if (_wallJumpControlTimer > 0f) {
            ClearRailMomentum();
            return;
        } // Mantém o impulso horizontal gerado pelo Wall Jump, não deixa o input cancelar imediatamente

        // Embalo vindo do trilho: mantém a velocidade (e freia/vira se o input for oposto)
        if (HandleRailMomentum(input)) return;

        float currentX = rb.linearVelocity.x;
        float targetX = input * maxSpeed;

        bool noInput = Mathf.Abs(input) < 0.001f;
        bool reversing = currentX * targetX < 0f;

        // Acima da velocidade máxima (embalo do boost do rail): usa a desaceleração própria, separada da do chão.
        // O freio do chão (sem input no chão, braking, inverter o sentido) continua usando decelerationTime.
        bool overspeed = Mathf.Abs(currentX) > maxSpeed + 0.01f && !braking && !reversing && (!isGrounded || !noInput);

        float rate;
        if (overspeed) {
            rate = GetOverspeedDecelerationRate();
        }
        else {
            float time = (braking || noInput || reversing) ? decelerationTime : accelerationTime;
            rate = maxSpeed / time;
        }

        float newX = Mathf.MoveTowards(currentX, targetX, rate * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
    }

    public void SetVelocityY(float y) => rb.linearVelocity = new Vector2(rb.linearVelocity.x, y);
    public void SetGravityMultiplier(float multiplier){
        _invertedGravity = false;   // qualquer estado que defina a gravidade "normal" desliga a invertida
        rb.gravityScale = _defaultGravity * multiplier;
    }

    private void BuildInstantTransitionSet(){
        _instantTransitionHashes.Clear();
        if (instantTransitionAnims == null) return;
        for (int i = 0; i < instantTransitionAnims.Count; i++) {
            string animName = instantTransitionAnims[i];
            if (!string.IsNullOrWhiteSpace(animName))
                _instantTransitionHashes.Add(Animator.StringToHash(animName));
        }
    }

    public void PlayAnimation(int stateHash, float fadeSeconds = 0.05f){
        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (!animator.HasState(0, stateHash)) return;

        if (_trickKind != TrickKind.None) {
            // Trocar de trilho / flipar é ação do jogador: interrompe a manobra e toca a animação pedida
            if (stateHash == PlayerAnim.RailSwitch || stateHash == PlayerAnim.RailFlip) {
                CancelTrick(false);
            }
            else {
                // Durante a manobra os estados continuam pedindo animações (ex.: Rise -> Fall no ápice):
                // só guarda a última, que volta a tocar quando a manobra acabar
                _lastAnimHash = stateHash;
                return;
            }
        }

        _lastAnimHash = stateHash;
        PlayAnimationRaw(stateHash, fadeSeconds);
    }

    private void PlayAnimationRaw(int stateHash, float fadeSeconds){
        if (fadeSeconds <= 0f || _instantTransitionHashes.Contains(stateHash))
            animator.Play(stateHash, 0, 0f);
        else
            animator.CrossFadeInFixedTime(stateHash, fadeSeconds);
    }

    // ------------------------------------------- Manobras -------------------------------------------
    // Funciona como uma camada sobre o estado atual: a física (trilho, pulo, queda) continua a do estado;
    // a manobra só toca uma animação sorteada da lista e devolve a animação normal quando termina.
    // Cancela sozinha ao mudar para um estado que não é do seu tipo (pousar, agarrar parede, pular do trilho...).

    private bool IsTrickCompatible(PlayerState state){
        switch (_trickKind) {
            case TrickKind.Rail: return state == Grind;
            case TrickKind.Air:  return state == Rise || state == Fall || state == InvertedAir;
            default:             return true;
        }
    }

    private void UpdateTricks(){
        if (_trickKind != TrickKind.None) {
            TickTrick();
            return;
        }

        if (Time.time < _trickCooldownUntil) return;

        PlayerState cur = StateMachine.Current;

        if (cur == Grind) {
            if (railTrickAction?.action != null && railTrickAction.action.WasPressedThisFrame())
                StartTrick(TrickKind.Rail);
        }
        else if ((cur == Rise || cur == Fall || cur == InvertedAir) && !isGrounded) {
            if (airTrickAction?.action != null && airTrickAction.action.WasPressedThisFrame())
                StartTrick(TrickKind.Air);
        }
    }

    private void StartTrick(TrickKind kind){
        if (animator == null || animator.runtimeAnimatorController == null) return;

        bool rail = kind == TrickKind.Rail;

        List<string> names;
        if (rail) {
            MigrateLegacyRailTricks();
            names = new List<string>(railTricks.Count);
            for (int i = 0; i < railTricks.Count; i++) names.Add(railTricks[i]?.animation);
        }
        else {
            names = airTrickAnimations;
        }

        int pickedIndex = PickTrickIndex(names, rail ? _lastRailTrickName : _lastAirTrickName);
        if (pickedIndex < 0) return;   // lista vazia ou sem nenhum nome válido no Animator

        string animName = names[pickedIndex];
        if (rail) _lastRailTrickName = animName;
        else _lastAirTrickName = animName;

        _trickHash = Animator.StringToHash(animName);
        _trickKind = kind;
        _trickTimer = 0f;
        _trickReached = false;
        _trickDuration = rail ? Mathf.Max(0f, railTricks[pickedIndex].duration) : 0f;

        if (rail) CaptureTrickFacing();

        PlayAnimationRaw(_trickHash, trickFadeTime);
        TrickStarted?.Invoke(rail, animName);
    }

    // Sorteia um índice entre os nomes que existem no Animator, nunca a mesma animação da anterior
    // (a não ser que só exista uma). -1 se não houver nenhum.
    private int PickTrickIndex(List<string> list, string lastName){
        if (list == null || list.Count == 0) return -1;

        List<int> candidates = new List<int>(list.Count);
        for (int i = 0; i < list.Count; i++) {
            string n = list[i];
            if (string.IsNullOrWhiteSpace(n)) continue;

            int hash = Animator.StringToHash(n);
            if (!animator.HasState(0, hash)) {
                if (_warnedTricks.Add(hash))
                    UnityEngine.Debug.LogWarning($"[PlayerController] Manobra '{n}' não existe como estado no Animator (o nome precisa ser idêntico).", this);
                continue;
            }

            candidates.Add(i);
        }

        if (candidates.Count == 0) return -1;

        // Tira a anterior (pelo nome, então nome repetido na lista também não repete), se sobrar outra opção
        if (!string.IsNullOrEmpty(lastName)) {
            bool hasOther = false;
            for (int i = 0; i < candidates.Count; i++)
                if (list[candidates[i]] != lastName) { hasOther = true; break; }

            if (hasOther) candidates.RemoveAll(i => list[i] == lastName);
        }

        return candidates[UnityEngine.Random.Range(0, candidates.Count)];
    }

    // Converte a lista antiga (só nomes) para railTricks, uma vez. Duração 0 = um ciclo, igual a antes.
    private void MigrateLegacyRailTricks(){
        if (railTrickAnimations == null || railTrickAnimations.Count == 0) return;
        if (railTricks == null) railTricks = new List<RailTrick>();

        if (railTricks.Count == 0) {
            foreach (string n in railTrickAnimations)
                if (!string.IsNullOrWhiteSpace(n)) railTricks.Add(new RailTrick { animation = n, duration = 0f });
        }

        railTrickAnimations.Clear();
    }

    private void TickTrick(){
        _trickTimer += Time.deltaTime;

        // Com tempo definido (manobra do trilho): acaba no tempo, a animação repete até lá.
        // Sem tempo: acaba ao completar um ciclo, com o trickMaxDuration de proteção.
        bool timed = _trickDuration > 0f;
        if (_trickTimer >= (timed ? _trickDuration : trickMaxDuration)) {
            CancelTrick(true);
            return;
        }

        if (animator == null) return;

        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        bool inTransition = animator.IsInTransition(0);

        if (info.shortNameHash == _trickHash) {
            _trickReached = true;
            if (!timed && !inTransition && info.normalizedTime >= 1f) CancelTrick(true);   // terminou um ciclo
        }
        else if (_trickReached && !inTransition) {
            CancelTrick(true);   // outra animação assumiu antes de terminar
        }
    }

    // Encerra a manobra. replay = volta a tocar a animação do estado atual (Grind, Fall...).
    private void CancelTrick(bool replay){
        if (_trickKind == TrickKind.None) return;

        bool wasRail = _trickKind == TrickKind.Rail;
        _trickKind = TrickKind.None;
        _trickCooldownUntil = Time.time + trickCooldown;

        ReleaseTrickFacing();

        if (replay && _lastAnimHash != 0) PlayAnimationRaw(_lastAnimHash, trickFadeTime);

        TrickEnded?.Invoke(wasRail);
    }

    // No trilho, o Rail Visual (sprite do grind) é inclinado pela normal do trilho, mas a manobra usa o sprite com ossos (Facing Visual).
    // Durante a manobra o Facing Visual acompanha a mesma inclinação (o GrindState chama SyncRailTrickVisual todo frame).
    private void CaptureTrickFacing(){
        Transform f = FacingRoot;
        Transform r = RailVisualRoot;

        bool separate = f != null && r != null && f != r && !f.IsChildOf(r) && !r.IsChildOf(f);
        _trickFacing = separate ? f : null;
        if (_trickFacing == null) return;

        _trickFacingRest = _trickFacing.localPosition;
        _trickFacingLastSet = new Vector3(1e9f, 1e9f, 1e9f);   // força a 1ª leitura a valer como "posição do Animator"
        _trickFacingRot = r.localRotation;                      // já começa na inclinação atual do trilho
        ApplyTrickFacingPose();
    }

    // Gira o Facing Visual em volta do pivô do Player. Roda no LateUpdate, depois do Animator:
    // com Write Defaults ligado ele reescreve o localPosition todo frame; se a posição atual for diferente
    // da que NÓS gravamos, é a do Animator e vira a nova posição de repouso a girar.
    private void ApplyTrickFacingPose(){
        if (_trickFacing == null) return;

        Vector3 cur = _trickFacing.localPosition;
        if ((cur - _trickFacingLastSet).sqrMagnitude > 1e-8f) _trickFacingRest = cur;

        Vector3 pos = _trickFacingRot * _trickFacingRest;
        _trickFacing.localRotation = _trickFacingRot;
        _trickFacing.localPosition = pos;
        _trickFacingLastSet = pos;
    }

    private void ReleaseTrickFacing(){
        if (_trickFacing == null) return;

        _trickFacing.localRotation = Quaternion.identity;
        _trickFacing.localPosition = _trickFacingRest;
        _trickFacing = null;
    }

    // Chamado pelo GrindState a cada frame com o Rail Visual já inclinado: só guarda a inclinação,
    // quem aplica é o LateUpdate (ApplyTrickFacingPose), depois do Animator.
    public void SyncRailTrickVisual(Transform railVisualTransform){
        if (_trickKind != TrickKind.Rail || _trickFacing == null || railVisualTransform == null) return;

        _trickFacingRot = railVisualTransform.localRotation;
    }

    // ------------------------------------------- Gizmos -------------------------------------------
    private void OnDrawGizmosSelected(){
        if (groundCheck != null) {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        Collider2D col = _col != null ? _col : GetComponent<Collider2D>();
        if (col == null) return;

        Bounds b = col.bounds;

        Gizmos.color = Color.blue;
        float wallDist = b.extents.x + wallCheckDistance;
        Gizmos.DrawLine(b.center, b.center + Vector3.left * wallDist);
        Gizmos.DrawLine(b.center, b.center + Vector3.right * wallDist);

        Gizmos.color = Color.yellow;
        Vector3 chest = new Vector3(b.center.x, b.center.y + b.extents.y * 0.3f, 0f);
        float forwardDist = b.extents.x + ledgeCheckDistance;
        Gizmos.DrawLine(chest, chest + Vector3.left * forwardDist);
        Gizmos.DrawLine(chest, chest + Vector3.right * forwardDist);

        Vector3 head = new Vector3(b.center.x, b.max.y + 0.15f, 0f);
        Gizmos.DrawLine(head, head + Vector3.left * forwardDist);
        Gizmos.DrawLine(head, head + Vector3.right * forwardDist);


// Ledge Grab: detecção da quina e posicionamento do Grab
        LayerMask ledgeMask = LedgeLayer;

        foreach (int dir in new[] { 1, -1 }) {
            Vector2 direction = new Vector2(dir, 0f);

            // Reproduz a detecção da parede no peito
            Vector2 chestOrigin = new Vector2(
                b.center.x,
                b.center.y + b.extents.y * 0.3f
            );

            RaycastHit2D wallHit = Physics2D.Raycast(
                chestOrigin, direction, forwardDist, ledgeMask
            );

            if (!wallHit) continue;

            // Plataforma 1 Way: só as pontas contam (mesma regra do CheckLedge)
            if (IsOneWayPlatform(wallHit.collider) && !IsOneWayEdgeHit(wallHit, chestOrigin, dir)) continue;

            // Verifica se existe espaço livre acima da cabeça
            Vector2 headOrigin = new Vector2(
                b.center.x,
                b.max.y + 0.15f
            );

            RaycastHit2D headHit = Physics2D.Raycast(
                headOrigin, direction, forwardDist, ledgeMask
            );

            if (headHit) continue;

            // Origem da detecção vertical da quina
            Vector2 downOrigin = new Vector2(
                wallHit.point.x + dir * 0.05f,
                b.max.y + 0.3f
            );

            Gizmos.color = Color.red;
            Gizmos.DrawSphere(wallHit.point, 0.04f);

            Gizmos.color = Color.white;
            Gizmos.DrawLine(
                downOrigin,
                downOrigin + Vector2.down * b.size.y
            );

            RaycastHit2D downHit = Physics2D.Raycast(
                downOrigin, Vector2.down, b.size.y, ledgeMask
            );

            if (!downHit) continue;
            if (downHit.fraction <= 0f && IsOneWayPlatform(downHit.collider)) continue;

            float ledgeY = downHit.point.y;

            if (ledgeY < b.center.y || ledgeY > b.max.y + 0.3f)
                continue;

            // Posição da quina detectada
            Vector2 corner = new Vector2(wallHit.point.x, ledgeY);

            Gizmos.color = Color.green;
            Gizmos.DrawSphere(corner, 0.07f);

            // Posição do Transform do jogador após agarrar
            Vector2 grabPosition = new Vector2(
                corner.x - dir * ledgeGrabOffset.x,
                corner.y - ledgeGrabOffset.y
            );

            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(corner, grabPosition);
            Gizmos.DrawWireSphere(grabPosition, 0.09f);
        }


        //Rail Check Radius
        Vector3 railCheckPosition = new Vector3(
            b.center.x,
            b.min.y,
            transform.position.z
        );

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(railCheckPosition, railCheckRadius);

        Gizmos.DrawSphere(railCheckPosition, 0.04f);

        // Rail Above Tolerance: ao cair, trilhos ACIMA desta linha são ignorados (só grudam os abaixo dela)
        float tolY = railCheckPosition.y + railAboveTolerance;
        float dyTol = Mathf.Min(railAboveTolerance, railCheckRadius);
        float halfChord = Mathf.Sqrt(Mathf.Max(0f, railCheckRadius * railCheckRadius - dyTol * dyTol));

        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(
            new Vector3(railCheckPosition.x - halfChord, tolY, railCheckPosition.z),
            new Vector3(railCheckPosition.x + halfChord, tolY, railCheckPosition.z));
        Gizmos.DrawLine(railCheckPosition, new Vector3(railCheckPosition.x, tolY, railCheckPosition.z));

        // Switch Range: alcance para trocar de trilho (círculo) e a faixa horizontal aceita (linhas verticais)
        Gizmos.color = new Color(1f, 0.6f, 0f);
        Gizmos.DrawWireSphere(railCheckPosition, railSwitchRange);

        float zx = SwitchHorizontalTolerance;
        float h = railSwitchRange;
        Gizmos.DrawLine(
            new Vector3(railCheckPosition.x - zx, railCheckPosition.y - h, railCheckPosition.z),
            new Vector3(railCheckPosition.x - zx, railCheckPosition.y + h, railCheckPosition.z));
        Gizmos.DrawLine(
            new Vector3(railCheckPosition.x + zx, railCheckPosition.y - h, railCheckPosition.z),
            new Vector3(railCheckPosition.x + zx, railCheckPosition.y + h, railCheckPosition.z));
    }

    private void PausePlayer(bool isPaused, PauseTypeEnum pauseType){
        if(pauseType == PauseTypeEnum.Dialog)
        {
            if (isPaused) {
                Interact.SetInteractType(InteractType.Dialog);
                StateMachine.ChangeState(Interact);
            }
            else {
                Interact.SetInteractType(InteractType.None);
                StateMachine.ChangeState(isGrounded ? (PlayerState)Idle : Fall);
            }
        }
        else
        {
            _isBookOpen = isPaused;
            Time.timeScale = isPaused ? 0 : 1;
            if(isPaused)
                interactAction.action.Disable();
            else
                interactAction.action.Enable();
        }
    }

    public void PlayPlayerSounds(EventReference soundReference)
    {
        StopPlayerSounds(PlayerSoundInstance);
        PlayerSoundInstance = Utils.FmodSoundPlay(PlayerSoundInstance, soundReference);
    }

    public void PlayBoostSounds(EventReference soundReference)
    {
        StopPlayerSounds(BoostSoundInstance);
        BoostSoundInstance= Utils.FmodSoundPlay(BoostSoundInstance, soundReference);
    }

    public void StopPlayerSounds(EventInstance instance)
    {
        if (Utils.IsMusicPlaying(instance))
        {
            instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        }
    }
}