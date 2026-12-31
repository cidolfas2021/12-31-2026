//lots of scripts fo handeling features in ummorpg.  this is still a work in progress.  would like to thank trugord for implementing many of these features already into his arsenal.  
//hopefully someone will find use for these ideas.
/*
using Controller2k;
using Mirror;
using UnityEngine;
using System.Collections;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UMA.CharacterSystem;
using UMA;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Data;
using SQLite;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.AI;
using Heathen.SteamworksIntegration;
using Heathen.SteamworksIntegration.API;
using Heathen.SteamworksIntegration.UI;
using Heathen;
using System.Threading.Tasks;
using uMMORPG;
using UnityEngine.Rendering.Universal;
using Steamworks;
using static uMMORPG.MailMessage;
using GameZero;
using static UnityEngine.GraphicsBuffer;
using UnityEngine.SceneManagement;
using Fhiz;
using System.Security.Cryptography;
using TMPro;
using static uMMORPG.ScriptableSkill;
using static UnityEngine.UIElements.UxmlAttributeDescription;

namespace uMMORPG
{

    public enum TurretType { Gun, LeftRocket, RightRocket }
    public enum EquipmentSlotLocations
    {
        None = 0,
        Helmet = 1,
        Glasses = 2,
        Cigar = 3,
        Mask = 4,
        Necklace = 5,
        Cape = 6,
        Wings = 7,

        Shoulders = 8,
        Tabard = 9,
        Chest = 10,
        Tie = 11,
        Shirt = 12,
        Wrist = 13,
        Empty = 14,
        Gloves = 15,
        Waist = 16,
        Tail = 17,
        Legs = 18,
        Feet = 19,
        Ring1 = 20,
        Ring2 = 21,
        MainHand = 22,
        OffHand = 23,
        Trinket1 = 24,
        Trinket2 = 25,

        Artifact = 26,
        Ammo = 27

    }

    public enum HOLSTER_STATE : byte
    {
        SHEATHED,
        DRAWN
    }
    public enum FieldColor { Red, Green, Blue, Magenta, Cyan, Yellow, Orange, Gray }
    public enum PlayerClass
    {
        None = 0,        // For characters without a class (new characters)
        Gladiator = 1,   // 2H weapons, heavy armor, melee DPS/Tank
        Assassin = 2,    // 1H weapons, dual wield, burst damage, mobility
        Wizard = 3,      // Staves, elemental magic, high mana, low armor
        Ranger = 4,       // Bows/Guns/Crossbows, ranged DPS, traps, pets
        Brawler = 5,     // unarmed pros
        Redeemer = 6,    //staves, wands, books, 
        Accuser = 7,      //maces, polearms, books
        Sentry = 8,      //armored ranged/melee class that throws weapons and uses a shield
    }


    [Serializable] public class BoolEvent : UnityEvent<bool> { }

    public partial class battlescripts : NetworkBehaviour
    {
        [Header("Enchant Effect Prefabs")]
        public GameObject fireEnchantPrefab;
        public GameObject iceEnchantPrefab;
        public GameObject holyEnchantPrefab;
        public GameObject poisonEnchantPrefab;
        public GameObject bloodEnchantPrefab;



        [Header("the tube")]
        private thetube _tubeScript;
        public float horizontal2;
        public float horizontalintube = 0f;
        public float verticalintube = 0f;
        [Header("Animations")]
        private bool isResettingAnimators = false;
        public Animator[] cachedAnimators;
        private Coroutine emoteCoroutine;


        [Header("Flying and Capes")]
        public bool WearingWings = false;
        public bool ANGEL;
        Animator capeAnimator;
        private bool capeInitialized = false;
        private bool wingInitialized = false;
        public GameObject wingObject;
        public GameObject capeObject;
        public JetpacksNWings jet;

        [Header("mousemanager")]
        public bool isPreviewMode = false;
        private float bothButtonsRunTimer = 0f;
        private float bothButtonsMoveTimer = 0f;
        private float stanceCooldownTimer = 0f;
        bool stanceClearedForMove;
        private bool movementIntent;
        private string currentStance = "";
        private bool wasMoving = false;
        private bool hasActiveTarget = false;
        public LayerMask raycastBlockingLayers;
        public Transform content;
        public bool isAOE;
        public int storedSkillIndex;
        public bool cursorSelect;

        [SyncVar] public int currentItemIndex;
        [SyncVar] public int skillIndex;
        [SyncVar] public bool isTargeting;
        [SyncVar] public Vector3 storedMousePosition;

        public Texture2D defaultCursor;
        public Texture2D targetcursor;
        public Texture2D attackCursor;
        private CursorMode cursorMode = CursorMode.ForceSoftware;
        private Vector2 hotSpot = Vector2.zero;
        private Vector2 defualtSpot = new Vector2(18f, 5f);
        private Vector2 targetSpot = new Vector2(30f, 30f);
        public Vector2 attackSpot = new Vector2(30f, 30f);
        [SyncVar] public Vector3 mouseHitPosition;
        public Vector3 posUp;
        public float maxAbility2Distance;
        public RectTransform crosshairRect;
        private Vector3 targetPos;

        [Header("Entities")]
        private float lastMonsterCheckTime = 0f;
        private const float monsterCheckInterval = 0.1f;
        private bool combatActive;
        private Energy energy;
        public PlayerInventory inventory;
        private Entity entity;
        public Health health;
        public PlayerEquipment pe;
        public CharacterController2k controller;
        private Transform casterTransform;
        public Player player;

        public PlayerCharacterControllerMovement pccm;
        bool serverDead = false;
        [Header("UMA")]
        [SyncVar] public string hairColor;
        [SyncVar] public string skinColor;
        [SyncVar] public string eyeColor;
        [SyncVar] public int hairIndex;
        [SyncVar] public int beardIndex;
        [SyncVar] public int eyebrowIndex;
        [SyncVar] public int tattooIndex;

        [SyncVar(hook = nameof(OnAppearanceChanged))]
        private int syncedHairIndex;

        [SyncVar(hook = nameof(OnAppearanceChanged))]
        private int syncedBeardIndex;

        [SyncVar(hook = nameof(OnAppearanceChanged))]
        private int syncedEyebrowIndex;

        [SyncVar(hook = nameof(OnAppearanceChanged))]
        private int syncedTattooIndex;

        [SyncVar(hook = nameof(OnAppearanceChanged))]
        private string syncedHairColor;

        [SyncVar(hook = nameof(OnAppearanceChanged))]
        private string syncedEyeColor;

        [SyncVar(hook = nameof(OnAppearanceChanged))]
        private string syncedSkinColor;

        public DynamicCharacterAvatar dca;
        public AvatarDefinition avatarDef;
        public string currentDnaRecipe;
        public UINpcBarberDialogue barber;
        Dictionary<string, Transform> skinBones = new Dictionary<string, Transform>();
        private bool appearanceLoaded = false;
        private bool isUMACreated = false;
        public SyncList<ItemSlot> slots = new SyncList<ItemSlot>();
        [SyncVar]
        public string savedUMADna = "";
        [SyncVar] public int costumeHash;
        public SyncHashSet<int> unlockedCostume = new SyncHashSet<int>();
        public List<int> sortedCostume;


        [Header("battlestances")]
        bool isDrawn = true;
        public GameObject twohandmainhandsheath;
        public GameObject onehandmainhandsheath;
        public GameObject twohandoffhandsheath;
        public GameObject onehandoffhandsheath;
        public GameObject shieldsheath;
        public GameObject staffsheath;
        private MethodInfo eventDiedMethod;
        private MethodInfo eventUnderWaterMethod;
        public bool rootmotion;

        public bool unarmedAIM;

        public bool twoMainHandidlenoOH;
        public bool oneMainHandidlenoOH;
        public bool oneMainHandidleOH;
        public bool twoMainHandidleOH;
        public bool Shieldidle;

        public bool oneOffHandidleOH;
        public bool twoOffHandidleOH;
        public bool oneOffHandidlenoOH;
        public bool twoOffHandidlenoOH;

        public bool twoMainhandGunidlenoOH;
        public bool twoMainhandGunidleOH;
        public bool oneMainhandGunidlenoOH;
        public bool oneMainhandGunidleOH;

        public bool twoOffhandGunidlenoOH;
        public bool twoOffhandGunidleOH;
        public bool oneOffhandGunidlenoOH;
        public bool oneOffhandGunidleOH;

        [SyncVar]
        public bool weaponDrawnOnLogout = false;
        private Transform GetMainHandWeaponLocation => pe.slotInfo[(int)EquipmentSlotLocations.MainHand].location;
        private Transform GetOffHandWeaponLocation => pe.slotInfo[(int)EquipmentSlotLocations.OffHand].location;
        private bool _hasMainHandWeapon => pe.slots[(int)EquipmentSlotLocations.MainHand].amount > 0;
        private bool _hasOffHandWeapon => pe.slots.Count > (int)EquipmentSlotLocations.OffHand ? pe.slots[(int)EquipmentSlotLocations.OffHand].amount > 0 : false;
        public bool AllowedWeaponDrawState => pccm.state != MoveState.DEAD && pccm.state != MoveState.MOUNTED;
        [Header("Health")]
        public int baseHealth = 100;

        [Header("Mana")]
        public int baseMana = 100;

        // ✅ ADD THESE 2 LINES:
        [SyncVar] public int classHealthBonus = 0;
        [SyncVar] public int classManaBonus = 0;

        public GameObject mainhand;
        public GameObject offhand;

        //public HandsRequired hands;
        private bool IsSwappingWeapon = false;
        [SyncVar(hook = nameof(OnHolsterChanged))] public HOLSTER_STATE CURRENT_HOLSTER_STATE = HOLSTER_STATE.SHEATHED;
        public bool isInitial = false;
        public List<Transform> HolsterLocations;

        [Header("Physics")]
        public float gravityMultiplier = 2;
        public PlayerMountControl mountControl;
        public Rigidbody rb;
        public LayerMask raycastLayers = Physics.DefaultRaycastLayers;
        private Vector3 lastMoveDir;
        public float rawHorizontal = 0;
        public float rawVertical = 0;
        private Vector3 moveDirection = Vector3.zero;

        [Header("doublejump")]
        float stepCycle;
        float nextStep;
        public Transform freeLookParent;
        [HideInInspector] public float jumpLeg;
        bool jumpKeyPressed;
        public float mountedJumpSpeed = 10;
        [Header("Instances")]
        public Instance instanceTemplate;
        public static int partyId = -1;


        [Header("Skills")]
        private float castingSkillDuration = 0f;
        private float currentCastTime = 0f;
        public Skills skills;
        public Skill skill;


        [Header("charge")]
        public float stopDistance;
        public Vector3 goal;
        public string buffName;
        public Buff buff;
        public bool charging;

        [Header("Fishing")]

        public float reelSpeed = 2f;
        public float tension = 0f;
        public float tensionMax = 100f;
        public float tensionIncreaseRate = 20f;
        public float tensionDecreaseRate = 10f;
        private BobberAttractor bobber;
        public DecalProjector activeAOEDecal;
        private bool reeling = false;


        [Header("Current Class")]
        [SyncVar(hook = nameof(OnClassChanged))]
        public PlayerClass currentClass = PlayerClass.None;

        [Header("Class Database")]
        [Tooltip("Drag all your PlayerClassData ScriptableObjects here")]
        public List<PlayerClassData> availableClasses = new List<PlayerClassData>();
        private Entity previousTarget = null;
        PlayerIndicator playerIndicator;

        














        //public PlayerMountControl mountcontrol;





        public LinearInt damage;
        public LinearInt stunChance; // range [0,1]
        public LinearInt stunTime; // in seconds

        //public GameObject weaponObject;
        //public NpcCostume costume;





        private float sitting = 0f;

        //holster stuff
        //public List<Transform> HolsterLocations;






        //private Transform GetMainHandWeaponLocation => pe.slotInfo[(int)EquipmentSlotLocations.MainHand].location;
        // private Transform GetOffHandWeaponLocation => pe.slotInfo[(int)EquipmentSlotLocations.OffHand].location;

        //public enum WeaponType { Unarmed, Sword, Axe, Mace, Fist, Spear, Dagger, Shield, Staff, Bow, Wand, Gun, Tome, None } // declares the possible weapon types
        //[SyncVar(hook = nameof(OnHolsterChanged))] public HOLSTER_STATE CURRENT_HOLSTER_STATE = HOLSTER_STATE.SHEATHED;

        //public static int partyId = -1; // initialize to -1 to indicate that it is not set yet
        //public Player creator;

        public static battlescripts singleton;






        // public string mainHandidleAni;
        // public string offHandidleAni;






















        [Header("Crouching")]
        private FieldInfo moveDirField;
        private FieldInfo desiredDirField;
        private FieldInfo inputDirField;
        private FieldInfo waterColliderField;


        [Header("Swimming")]
        private float swimSpeed = 5f;  // Adjust accordingly
        private float horizontalSpeed = 3f;
        private float swimSurfaceOffset = 1.7f;
        [SerializeField] private GameObject playerObject;
        [SerializeField] private Breath breath;
        private bool isSwimming;
        public bool inWater => waterCollider != null;
        Collider waterCollider;





        [Header("[-=-[ Enable AutoRun ]-=-")]
        private bool autorunKeyPressed = false;
        public bool enableAutoRun;
        public KeyCode autorunButton;
        public bool running = false;
        [Tooltip("Option to automatically run forward while both mouse buttons are pressed. This can be useful for long stretches of walking.")]
        public bool runWhileBothMouseButtonsPressed = true;
        public bool isInTube = false; // Add this line

        /// <summary>
        /// camera operator
        /// </summary>



        public battlescripts bs;
        
        public float XSensitivity = 2;
        public float YSensitivity = 2;
        public float MinimumX = -90;
        public float MaximumX = 90;
        [Tooltip("If free look is enabled, then the camera can be rotated around the character without actually rotating the character. Disabled by default because it can make left clicks awkward.")]
        public float freeLookDragThreshold = 40; // start free look only after a certain distance. not immediately when left clicking.
        bool freeLookDragStarted;
        Vector2 freeLookDragStart;
        public int mouseFreeLookButton = 0; // left button by default
        public int mouseRotateButton = 1; // right button by default
        public Vector3 velocity { get; set; } // Change 'private set' to 'set'
        public bool mouseRotationLocksCursor = true;
        [Header("Animation")]
        public float directionDampening = 0.05f;
        public float turnDampening = 0.1f;
        Vector3 lastForward;
        [Header("State")]
        [HideInInspector] public Vector3 lastFall;
        [SyncVar] public MoveState state = MoveState.IDLE;
        MoveState lastState = MoveState.IDLE;
        Vector3 lastPosition;
        [HideInInspector] public Vector3 moveDir;
        [Header("Offsets - Standing")]
        public Vector2 thirdPersonOffset = Vector2.up;
        public Vector2 thirdPersonOffsetMultiplier = Vector2.zero;
        public LayerMask viewBlockingLayers;
        public int layerMask = 9;
        public float zoomSpeed = 0.5f;
        public float distance = 12.5f;
        public float minDistance = 3;
        public float maxDistance = 20;
        float lastClientSendTime;
        // head position is useful for raycasting etc.
        public Transform firstPersonParent;
        new Camera camera;
        public Vector3 headPosition => firstPersonParent.position;
        private EntityScript.FishEntity fish;

        //public PlayerEquipment player;

        MyEquipmentPreviewer previewer;
        private static BarberStyleDatabase cachedDatabase;
        [Header("Dash Settings")]
        public float dashSpeed = 12f;
        public float dashDuration = 0.25f;
        public float gravity = -20f;
        public bool isDashing;
        private Coroutine holsterRefreshCoroutine;

        // public string mainHandidleAni;
        // public string offHandidleAni;

        /// <summary>
        /// Start Sequences
        /// </summary> 
        /// 










        public override void OnStartLocalPlayer()
        {
            base.OnStartLocalPlayer();
            StartCoroutine(LoadWhenReady());
            Debug.Log("[Player] OnStartLocalPlayer called!");

            StartCoroutine(EnableWorldDelayed());
            CloseAll();
            if (cachedAnimators != null && cachedAnimators.Length > 0)
            {
                foreach (Animator anim in cachedAnimators)
                {
                    if (anim != null)
                        anim.SetBool("FLYING", false);
                }
            }

            // Remove the scene waiting - server already handled it

            Debug.Log("InitializeDefaultAppearances on start server");
            StartCoroutine(StaggeredInitialization());
            StartCoroutine(ApplyEnchantsAfterInitialLoad());
            
        }


        void Start()
        {

            playerIndicator = GetComponent<PlayerIndicator>();
            cachedAnimators = GetComponentsInChildren<Animator>();

            if (isLocalPlayer)
                StartCoroutine(RegisterSteamIDDelayed());
            entity = GetComponent<Entity>();
            CloseAll();


            if (capeObject != null)
                capeAnimator = capeObject.GetComponentInChildren<Animator>();


            rb = GetComponent<Rigidbody>();
            if (cachedAnimators != null)
            {
                foreach (Animator anim in cachedAnimators)
                {
                    if (anim != null)
                        anim.keepAnimatorStateOnDisable = true;
                }
            }
            StartCoroutine(DelayedAnimatorReset());
            var playerChat = GetComponent<PlayerChat>();
            if (playerChat != null)
            {
                playerChat.onSubmit.AddListener(OnChatSubmitted);
            }
            Debug.Log("start called");
            Cursor.SetCursor(defaultCursor, defualtSpot, cursorMode);
            setDefaultCursor();

            if (player.isLocalPlayer)
            {
                bs.activeAOEDecal.gameObject.SetActive(false);
            }
            OpenAll();

            // remember lastForward for animations
            lastForward = transform.forward;

            if (isLocalPlayer) // TODO use OnStartLocalPlayer instead?
            {
                // set camera parent to player
                camera.transform.SetParent(transform, false);

                // look into player forward direction, which was loaded from the db
                camera.transform.rotation = transform.rotation;

                // set camera to head position
                camera.transform.position = headPosition;
            }

            // remember original camera position
            originalCameraPosition = camera.transform.localPosition;

            // movement is synced entirely via NetworkTransform.
            // only the local player actually uses a character controller.
            controller.enabled = isLocalPlayer;
            lastPosition = transform.position;

            unlockedCostume.Callback += UnlockedCallback;
            UnlockedCallback(SyncSet<int>.Operation.OP_ADD, 1);

        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            Player player = GetComponent<Player>();

            Debug.Log("🔵 OnStartServer: About to load equipment");
            // ✅ Load costume data AFTER regular data (it will overwrite)
            Database.singleton.LoadCostumeEquipment((PlayerEquipment)player.equipment);
            Database.singleton.LoadCostumeInventory(player.inventory);
            Debug.Log("🔵 OnStartServer: Finished loading equipment");

            if (NetworkServer.active)
            {
                StartCoroutine(ApplyEnchantsAfterServerLoad());
            }

            Debug.Log("OnStartServer: Initializing appearance system...");
            Debug.Log("Appearance table created.");
            object result = slots.Count();
            Debug.Log($"[Server] Initialized appearances. Slots count: {result}");

            foreach (var slot in slots)
            {
                if (slot.amount > 0)
                    Debug.Log($"Slot item: {slot.item.name}, amount: {slot.amount}");
            }

            if (player != null)
                foreach (ItemSlot its in inventory.slots)
                    if (its.amount > 0)
                        AddCostumeHash(its.item.name.GetStableHashCode());

            foreach (ItemSlot its in player.equipment.slots)
                if (its.amount > 0)
                    AddCostumeHash(its.item.name.GetStableHashCode());

            inventory.slots.Callback += (q, w, e, r) =>
            {
                if (r.amount > 0)
                {
                    int hashCode = r.item.data.name.GetStableHashCode();
                    AddCostumeHash(hashCode);
                }
            };

            // ✅ CRITICAL: Initialize class system AFTER database loads but BEFORE LoadPlayerDataAsync
            StartCoroutine(InitializeClassSystem(player));

            StartCoroutine(LoadPlayerDataAsync(player));
        }

        // ✅ NEW METHOD: Initialize class and skills after database load
        IEnumerator InitializeClassSystem(Player player)
        {
            // Wait one frame to ensure database has finished loading
            yield return null;

            Debug.Log("🟢 InitializeClassSystem: Starting");

            battlescripts classManager = GetComponent<battlescripts>();
            if (classManager == null)
            {
                Debug.LogError("❌ PlayerClassManager component MISSING from Player prefab!");
                yield break;
            }

            Debug.Log($"🟢 Class Manager found. Current class: {classManager.currentClass}");

            // ✅ CLEAR skills loaded from database (they came from empty skillTemplates)
            player.skills.skills.Clear();
            Debug.Log("🟢 Cleared old skills from database");

            // ✅ Set or reapply class to grant skills
            if (classManager.currentClass == PlayerClass.None)
            {
                // New character - assign default class
                Debug.Log("🟢 No class set! Auto-assigning Gladiator");
                classManager.SetClass(PlayerClass.Gladiator);
            }
            else
            {
                // Existing character - reapply class to grant skills
                Debug.Log($"🟢 Reapplying saved class: {classManager.currentClass}");
                PlayerClass savedClass = classManager.currentClass;
                classManager.currentClass = PlayerClass.None; // Reset to trigger SetClass
                classManager.SetClass(savedClass);
            }

            Debug.Log($"🟢 InitializeClassSystem complete! Player has {player.skills.skills.Count} skills");
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            Debug.Log("OnStartClient called");

#pragma warning disable CS0618
            pe.slots.Callback += equipmentchanger;
#pragma warning restore CS0618

            // Refresh all equipment locations once
            for (int i = 0; i < pe.slots.Count; ++i)
            {
                ItemSlot slot = pe.slots[i];
                if (slot.amount > 0 && slot.item.dataCostume != null)
                    RefreshLocationdatacostume(i);
                else
                    pe.RefreshLocation(i);
            }

            RefreshUMAEquipmentVisuals();

            // ✅ FIX: Get DCA from THIS player, not local player
            if (player == null)
                return;

            dca = player.GetComponentInChildren<DynamicCharacterAvatar>();

            if (dca != null)
            {
                Debug.Log($"DCA found for player: {player.name}");
            }
            else
            {
                Debug.LogWarning($"DCA not found for player: {player.name}");
            }

            CloseAll();
            HandleWingEquipment();

            if (_hasMainHandWeapon || _hasOffHandWeapon)
            {
                if (cachedAnimators != null)
                {
                    foreach (Animator anim in cachedAnimators)
                    {
                        if (anim != null)
                        {
                            anim.SetBool("closeRight", _hasMainHandWeapon);
                            anim.SetBool("closeLeft", _hasOffHandWeapon);
                        }
                    }
                }
            }

            // ✅ Apply enchants after initial load safely
            StartCoroutine(ApplyEnchantsAfterInitialLoad());
        }


        void Awake()
        {
            if (pe == null)
                pe = GetComponent<PlayerEquipment>();


            if (slots.Count == 0)
            {
                var equipmentTypes = Enum.GetValues(typeof(EquipmentSlotLocations))
                                         .Cast<EquipmentSlotLocations>()
                                         .Where(e => e != EquipmentSlotLocations.None && e != EquipmentSlotLocations.Empty)
                                         .ToList();

                foreach (var _ in equipmentTypes)
                {
                    slots.Add(new ItemSlot());
                }
            }
            AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            Debug.Log("AudioListeners count: " + listeners.Length);

            foreach (AudioListener listener in listeners)
            {
                Debug.Log("AudioListener found on: " + listener.gameObject.name);
            }


            HolsterLocations.Add(twohandmainhandsheath.transform);
            HolsterLocations.Add(onehandmainhandsheath.transform);
            HolsterLocations.Add(twohandoffhandsheath.transform);
            HolsterLocations.Add(onehandoffhandsheath.transform);
            HolsterLocations.Add(staffsheath.transform);
            HolsterLocations.Add(shieldsheath.transform);




            // initialize singleton
            if (singleton == null) singleton = this;
            camera = Camera.main;
        }

        private IEnumerator DelayedAnimatorReset()
        {
            yield return null;
            yield return null;



            if (cachedAnimators != null)
            {
                foreach (Animator anim in cachedAnimators)
                {
                    if (anim != null)
                    {
                        anim.Rebind();
                        anim.Update(0f);
                    }
                }
            }

            HandleWingEquipment();
        }

        private IEnumerator StaggeredInitialization()
        {
            // Wait TWO frames for Mirror to finish syncing all nested data
            yield return null;
            yield return null;

            // Activate previewer
            var previewer = FindFirstObjectByType<MyEquipmentPreviewer>(FindObjectsInactive.Include);
            if (previewer != null)
                previewer.gameObject.SetActive(true);

            // Verify slots are populated
            yield return new WaitUntil(() =>
                player != null &&
                player.equipment != null &&
                player.equipment.slots.Count > 23
            );

            // Refresh equipment - Mirror has already synced costumeHash by now
            for (int i = 0; i < pe.slots.Count; ++i)
            {
                ItemSlot slot = pe.slots[i];
                if (slot.amount > 0 && slot.item.dataCostume != null)
                    RefreshLocationdatacostume(i);
                else
                    pe.RefreshLocation(i);
            }

            // Request appearance
            CmdRequestAppearance();

            // Wait one more frame for appearance to arrive
            yield return null;

            // Apply visuals
            RefreshUMAEquipmentVisuals();
            CURRENT_HOLSTER_STATE = HOLSTER_STATE.DRAWN;
            HandleWingEquipment();
            yield return StartCoroutine(WaitForHandsThenApplyEnchants());
            Debug.Log("✅ Initialization complete");
        }

        [Server]
        public IEnumerator LoadPlayerDataAsync(Player player)
        {
            Debug.Log("🔴 LoadPlayerDataAsync START");

            if (player == null)
            {
                Debug.LogError("LoadPlayerDataAsync: player is null");
                yield break;
            }

            PlayerInventory inventory = player.inventory;
            PlayerEquipment equipment = (PlayerEquipment)player.equipment;

            if (inventory == null || equipment == null)
            {
                Debug.LogError($"LoadPlayerDataAsync: inventory or equipment is null for player {player.name}");
                yield break;
            }

            string characterName = player.name;
            Debug.Log($"🔴 Loading costume data for {characterName}");

            // ✅ Do database queries SYNCHRONOUSLY on main thread (SQLite isn't thread-safe)
            List<character_costume> inventoryRows = Database.singleton.connection.Query<character_costume>(
                "SELECT * FROM character_costume WHERE character=? AND type='inventory'", characterName);

            Debug.Log($"🔴 Loaded {inventoryRows.Count} inventory rows");

            List<character_costume> equipmentRows = Database.singleton.connection.Query<character_costume>(
                "SELECT * FROM character_costume WHERE character=? AND type='equipment'", characterName);

            Debug.Log($"🔴 Loaded {equipmentRows.Count} equipment rows");

            // Process inventory
            foreach (character_costume row in inventoryRows)
            {
                if (row.slot < 0 || row.slot >= inventory.slots.Count)
                {
                    Debug.LogWarning($"LoadPlayerDataAsync: invalid inventory slot {row.slot}");
                    continue;
                }

                if (!ScriptableItem.All.TryGetValue(row.name.GetStableHashCode(), out ScriptableItem itemData) || itemData == null)
                {
                    Debug.LogWarning($"LoadPlayerDataAsync: item not found '{row.name}'");
                    continue;
                }

                Item item = new Item(itemData) { costumeHash = row.costumeHash };
                inventory.slots[row.slot] = new ItemSlot(item, row.amount);
            }

            // Process equipment
            foreach (character_costume row in equipmentRows)
            {
                if (row.slot < 0 || row.slot >= equipment.slots.Count)
                {
                    Debug.LogWarning($"LoadPlayerDataAsync: invalid equipment slot {row.slot}");
                    continue;
                }

                if (!ScriptableItem.All.TryGetValue(row.name.GetStableHashCode(), out ScriptableItem itemData) || itemData == null)
                {
                    Debug.LogWarning($"LoadPlayerDataAsync: equipment not found '{row.name}'");
                    continue;
                }

                Item item = new Item(itemData) { costumeHash = row.costumeHash };
                equipment.slots[row.slot] = new ItemSlot(item, row.amount);
            }

            inventory.slots.Callback += player.OnInventorySlotChanged;

            Debug.Log($"🔴 LoadPlayerDataAsync COMPLETE for {characterName}");

            // Yield one frame to prevent any potential stutter
            yield return null;
        }
        bool IsActuallyMoving()
        {
            return
                movementIntent ||
                running ||
                UnityEngine.Input.GetMouseButton(0) && UnityEngine.Input.GetMouseButton(1) ||
                player.state == "MOVING";
        }
        bool HasMovementIntent()
        {
            // Include both mouse buttons pressed OR running toggle
            return
                rawVertical != 0f ||
                rawHorizontal != 0f ||
                running ||  // <-- include running state
                (runWhileBothMouseButtonsPressed &&
                 !Utils.IsCursorOverUserInterface() &&
                 UnityEngine.Input.GetMouseButton(0) &&
                 UnityEngine.Input.GetMouseButton(1));
        }

        void Update()
        {

            // Track when both mouse buttons were used for movement
            if (UnityEngine.Input.GetMouseButton(0) && UnityEngine.Input.GetMouseButton(1))
            {
                bothButtonsMoveTimer = 0.2f;
            }
            if (bothButtonsMoveTimer > 0f)
                bothButtonsMoveTimer -= Time.deltaTime;
            // -------- SERVER --------
            if (isServer)
            {
                ServerCheckDeath();
            }

            // -------- CLIENT --------
            if (!isLocalPlayer) return;
            if (pccm == null) return;
            if (player == null) return;

            if (isSitting && !isLocallyStanding && targetChair != null)
            {
                // --- CHECK FOR MOVEMENT INPUT TO STAND UP ---
                if (HasMovementInput())
                {
                    isLocallyStanding = true;
                    hasReachedChair = false;
                    controller.enabled = true;
                    SetSitAnimation(false);

                    Rigidbody rb = GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                    }

                    CmdStandUp();
                    return;
                }

                // --- Move toward sit point (pure transform movement, no physics) ---
                float distance = Vector3.Distance(transform.position, targetChair.sitPoint.position);

                if (distance > 0.05f)
                {
                    // Rotate to face away from chair
                    Vector3 direction = transform.position - targetChair.sitPoint.position;
                    direction.y = 0;
                    if (direction.sqrMagnitude > 0.001f)
                    {
                        Quaternion targetRot = Quaternion.LookRotation(direction);
                        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 10f);
                    }

                    // Move directly toward sit point
                    transform.position = Vector3.Lerp(transform.position, targetChair.sitPoint.position, Time.deltaTime * 5f);
                }
                else if (!hasReachedChair)
                {
                    // Snap to exact position once
                    hasReachedChair = true;
                    transform.position = targetChair.sitPoint.position;

                    // Ensure sit animation is playing (in case it didn't trigger)
                    SetSitAnimation(true);
                }
            }

            // --- Chair click detection (only when NOT sitting) ---
            if (!isSitting && UnityEngine.Input.GetMouseButtonDown(0))
            {
                Ray clickRay = Camera.main.ScreenPointToRay(UnityEngine.Input.mousePosition);
                Debug.DrawRay(clickRay.origin, clickRay.direction * 100f, Color.red, 1f);
                if (Physics.Raycast(clickRay, out RaycastHit clickHit, 100f, ~0, QueryTriggerInteraction.Collide))
                {
                    NetworkChair chair = clickHit.collider.GetComponent<NetworkChair>();
                    if (chair != null)
                    {
                        CmdSit(chair);
                    }
                }
            }
            if (player != null)
            {
                // ← ADD: handle autorun toggle BEFORE the movement guard return
                if (enableAutoRun && UnityEngine.Input.GetKeyDown(autorunButton))
                {
                    running = !running;
                    if (!running) bothButtonsRunTimer = 0f;
                }

                bool isActuallyMoving = IsActuallyMoving();
                bool hasMovementIntent = HasMovementIntent();

                if (isActuallyMoving || hasMovementIntent)
                {
                    ClearAllStances();
                    return;  // keep hasActiveTarget and currentStance intact
                }

                // ✅ Only idle + target + no intent
                if (hasActiveTarget && !string.IsNullOrEmpty(currentStance))
                {
                    SetAnimatorBool(currentStance, true);
                }




                // --- Escape to clear target ---
                if (UnityEngine.Input.GetKeyDown(KeyCode.Escape))
                {
                    playerIndicator.Clear();
                    hasActiveTarget = false;
                    previousTarget = null;
                    currentStance = "";
                    CmdClearTarget();
                    monster_not_selected();
                }

                // --- Click detection ---
                // --- Click detection ---
                // Skip target selection if right mouse button is also held (both buttons = movement, not a target click)
                if (UnityEngine.Input.GetMouseButtonDown(0) && !Utils.IsCursorOverUserInterface()
    && !UnityEngine.Input.GetMouseButton(1)
    && bothButtonsMoveTimer <= 0f)
                {
                    Ray clickRay = Camera.main.ScreenPointToRay(UnityEngine.Input.mousePosition);
                    if (Physics.Raycast(clickRay, out RaycastHit clickHit, 100f))
                    {
                        bool hitValidTarget = (clickHit.collider.CompareTag("Monster") ||
                                               clickHit.collider.CompareTag("Player")) &&
                                               clickHit.collider.gameObject != this.gameObject;
                        if (hitValidTarget)
                        {
                            hasActiveTarget = true;
                        }
                        else
                        {
                            hasActiveTarget = false;
                            previousTarget = null;
                            currentStance = "";
                            monster_not_selected();
                        }
                    }
                    else
                    {
                        hasActiveTarget = false;
                        previousTarget = null;
                        currentStance = "";
                        monster_not_selected();
                    }
                }



                if (Time.time - lastMonsterCheckTime >= monsterCheckInterval)
                {
                    lastMonsterCheckTime = Time.time;

                    Entity currentTarget = player.target;

                    if (currentTarget != previousTarget)
                    {
                        previousTarget = currentTarget;

                        if (currentTarget != null &&
    (currentTarget.CompareTag("Monster") || currentTarget.CompareTag("Player")) &&
    currentTarget.gameObject != this.gameObject)  // ← ADD THIS: exclude self
                        {
                            hasActiveTarget = true;
                            monster_selected();
                        }
                        else
                        {
                            hasActiveTarget = false;
                            monster_not_selected();
                        }
                    }
                }


                // --- Fishing Reel ---
                if (player.currentBobber != null)
                {
                    if (UnityEngine.Input.GetKey(KeyCode.F) && !player.currentBobber.isReeling)
                    {
                        player.CmdStartReeling();
                    }
                    else if (UnityEngine.Input.GetKeyUp(KeyCode.F) && player.currentBobber.isReeling)
                    {
                        player.CmdStopReeling();
                    }
                }
            }

            if (isLocalPlayer)
            {
                // only if movement allowed (not typing, trading, etc.)
                if (player.IsMovementAllowed())
                {
                    if (!jumpKeyPressed)
                        jumpKeyPressed = UnityEngine.Input.GetButtonDown("Jump");
                }

                UpdateCamera();
            }

            if (enableAutoRun && UnityEngine.Input.GetKeyDown(autorunButton))
            {
                running = !running;
                if (!running) bothButtonsRunTimer = 0f; // ← ADD: kill the grace timer when manually stopping
            }

            

            // --- Ray from camera to mouse ---
            Ray ray = Camera.main.ScreenPointToRay(UnityEngine.Input.mousePosition);
            RaycastHit hit2;
            Vector3 targetPoint = Vector3.zero;
            bool hitSuccess = false;

            // --- 1. Try hitting land first (ignore self) ---
            if (Physics.Raycast(ray, out hit2, Mathf.Infinity, layerMask) &&
                hit2.collider.gameObject != this.gameObject)
            {
                targetPoint = hit2.point;
                hitSuccess = true;
            }
            else
            {
                // --- 2. Try hitting Water layer ---
                int waterLayer = LayerMask.GetMask("Water");
                if (Physics.Raycast(ray, out hit2, Mathf.Infinity, waterLayer))
                {
                    targetPoint = hit2.point;
                    hitSuccess = true;
                }
            }

            // --- 3. Apply to AOE decal ---
            if (hitSuccess && activeAOEDecal != null)
            {
                Vector3 hitDir = (targetPoint - transform.position).normalized;
                float distance = Mathf.Min(Vector3.Distance(targetPoint, transform.position), maxAbility2Distance);
                Vector3 newHitPos = transform.position + hitDir * distance;

                activeAOEDecal.transform.position = newHitPos;

                mouseHitPosition = targetPoint;
                posUp = targetPoint;
            }

            // --- Combat / Costume Updates (Z key) ---
            if (UnityEngine.Input.GetKeyDown(KeyCode.Z) && !mountControl.activeMount)
            {
                if (!isLocalPlayer) return;
                TryChangeHolsterState();
                CmdToggleCombat(!combatMode, true);
                StartCoroutine(DelayedApplyEnchantsToAllWeapons());
            }
        }
        // Add this new coroutine

        IEnumerator DelayedHolsterLogic()
        {
            yield return new WaitForSeconds(0.6f); // Wait for animation to finish
            HandleHolsterLogic(); // NOW swap the weapon visibility
        }




        void FixedUpdate()
        {
            if (isServer && !isLocalPlayer)
            {
                // Server just validates position from NetworkTransform
                return;
            }
            if (isServer)
                ServerCheckDeath();

            rawHorizontal = UnityEngine.Input.GetAxis("Horizontal");
            rawVertical = UnityEngine.Input.GetAxis("Vertical");
            Vector3 previousPos = lastPosition;

            // Consume jump input
            bool jumpPressed = jumpKeyPressed;
            jumpKeyPressed = false;

            // Steal extended keys BEFORE base PCCM FixedUpdate can consume them
            bool savedSneak = pccm.sneakKeyPressed;
            bool savedCrouch = pccm.crouchKeyPressed;
            bool savedCrawl = pccm.crawlKeyPressed;
            bool savedWalk = pccm.walkKeyPressed;
            pccm.sneakKeyPressed = false;
            pccm.crouchKeyPressed = false;
            pccm.crawlKeyPressed = false;
            pccm.walkKeyPressed = false;

            // --- Tube Autorun ---
            if (isInTube && enableAutoRun && UnityEngine.Input.GetKeyDown(autorunButton))
                running = !running;
            if (isInTube && enableAutoRun && UnityEngine.Input.GetKeyDown(autorunButton) && UnityEngine.Input.GetMouseButton(1))
                running = !running;

            // --- TUBE MOVEMENT ---
            if (isInTube && player.IsMovementAllowed() && pccm.state != MoveState.AIRBORNE)
            {
                if (!running)
                {
                    if (runWhileBothMouseButtonsPressed &&
                        !Utils.IsCursorOverUserInterface() &&
                        UnityEngine.Input.GetMouseButton(0) && UnityEngine.Input.GetMouseButton(1) &&
                        !UnityEngine.Input.GetKeyDown(autorunButton))
                    {
                        running = true;
                        bothButtonsRunTimer = 1.0f;
                    }
                }

                float moveSpeed = 7f;

                pccm.enabled = false;
                controller.enabled = false;
                rb.isKinematic = false;
                rb.useGravity = false;

                float verticalInput = running ? 1f : rawVertical;
                Vector3 moveDirection = (transform.forward * verticalInput + transform.right * rawHorizontal).normalized;

                rb.linearVelocity = moveDirection.magnitude < 0.01f ? Vector3.zero : moveDirection * moveSpeed;

                Vector3 actualVelocity = (rb.position - previousPos) / Time.fixedDeltaTime;
                lastPosition = rb.position;

                if (isLocalPlayer)
                    velocity = actualVelocity;

                if (jumpPressed)
                {
                    Debug.Log("tube jumping");
                    Vector3 tubeUp = (rb.position - tubeScript.tubeCenter.position).normalized;
                    rb.linearVelocity = tubeUp * pccm.jumpSpeed;
                    Debug.Log($"Jump direction: {tubeUp}, velocity: {rb.linearVelocity}");

                    isInTube = false;
                    pccm.enabled = true;
                    controller.enabled = true;
                    rb.useGravity = true;
                }

                if (player.IsMovementAllowed())
                    RotateWithKeys();
                if (isLocalPlayer)
                    UpdateCamera();
            }

            if (isInTube && isLocalPlayer)
            {
                StartCoroutine(SetTubeAnimatorAtEndOfFrame());
            }
            // --- NORMAL PLAYER CONTROLLER ---
            else
            {
                if (!running)
                {
                    if (runWhileBothMouseButtonsPressed &&
                        !Utils.IsCursorOverUserInterface() &&
                        UnityEngine.Input.GetMouseButton(0) && UnityEngine.Input.GetMouseButton(1))
                    {
                        running = true;
                        bothButtonsRunTimer = 1.0f;
                    }
                }

                if (bothButtonsRunTimer > 0f)
                    bothButtonsRunTimer -= Time.fixedDeltaTime;

                if (running && rawVertical < 0f)
                    running = false;

                rb.isKinematic = true;
                rb.useGravity = false;
                pccm.enabled = true;
                controller.enabled = true;

                transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            }

            // --- INPUT & DIRECTION ---
            Vector2 inputDir = player.IsMovementAllowed() ? pccm.GetInputDirection() : Vector2.zero;
            Vector3 desiredDir = pccm.GetDesiredDirectionextended(inputDir);

            // ... chat handling ...

            // Restore stolen keys so our extended state methods can read them
            pccm.sneakKeyPressed = savedSneak;
            pccm.crouchKeyPressed = savedCrouch;
            pccm.crawlKeyPressed = savedCrawl;
            pccm.walkKeyPressed = savedWalk;
            jumpKeyPressed = jumpPressed; // ← ADD THIS so UpdateSNEAKING can see it

            // --- STATE MACHINE ---
            switch (pccm.state)
            {
                case MoveState.SWIMMING: pccm.state = pccm.AdjustSwimming(inputDir, desiredDir); break;
                case MoveState.MOUNTED_SWIMMING: pccm.AdjustMountedSwimming(inputDir, desiredDir); break;
                case MoveState.IDLE: pccm.state = pccm.UpdateIDLEextended(inputDir, desiredDir); break;
                case MoveState.RUNNING: pccm.state = pccm.UpdateRUNNINGextended(inputDir, desiredDir); break;
                case MoveState.AIRBORNE: pccm.state = pccm.UpdateAIRBORNEextended(inputDir, desiredDir); break;
                case MoveState.MOUNTED_AIRBORNE: pccm.state = pccm.UpdateMOUNTED_AIRBORNEextended(inputDir, desiredDir); break;
                case MoveState.MOUNTED: pccm.state = pccm.UpdateMOUNTEDextended(inputDir, desiredDir); break;
                case MoveState.CRAWLING: pccm.state = pccm.UpdateCRAWLING(inputDir, desiredDir); break;
                case MoveState.SNEAKING: pccm.state = pccm.UpdateSNEAKING(inputDir, desiredDir); break;
                case MoveState.CROUCHING: pccm.state = pccm.UpdateCROUCHING(inputDir, desiredDir); break;
                case MoveState.WALKING: pccm.state = pccm.UpdateWALKING(inputDir, desiredDir); break;
            }

            // Clear all keys after state machine has processed them
            pccm.sneakKeyPressed = false;
            pccm.crouchKeyPressed = false;
            pccm.crawlKeyPressed = false;
            pccm.walkKeyPressed = false;
            jumpKeyPressed = false;
        }


        IEnumerator EnableWorldDelayed()
        {
            yield return new WaitForEndOfFrame();

            if (LoginWorldBootstrap.Instance != null)
                LoginWorldBootstrap.Instance.EnableWorld();
            yield return new WaitForSeconds(0.5f); // give loading screen time to fully hide
            if (player.portraitCam != null)
            {
                player.portraitCam.enabled = false;
                player.portraitCam.enabled = true;
            }
        }



        void LateUpdate()
        {

            if (capeObject != null && pccm != null)
            {
                bool capeActive = pccm.state == MoveState.RUNNING ||
                                  pccm.state == MoveState.AIRBORNE ||
                                  pccm.state == MoveState.SNEAKING ||
                                  pccm.state == MoveState.WALKING;

                Vector3 capeTarget = capeActive ? new Vector3(75f, 0f, 0f) : new Vector3(120f, 0f, 0f);
                capeCurrentOffset = Vector3.Lerp(capeCurrentOffset, capeTarget, Time.deltaTime * 8f);
                capeObject.transform.localRotation = Quaternion.Euler(capeCurrentOffset);
            }
            HandleStances();
            if (wingObject != null)
                jet = wingObject.GetComponentInChildren<JetpacksNWings>();

            // Only initialize cape once
            if (!capeInitialized && capeObject != null)
            {
                InitializeCapeAnimator();
                capeInitialized = true;
            }

            // Only initialize wing animator once
            if (!wingInitialized && wingObject != null)
            {
                InitializeWingAnimator();
                wingInitialized = true;
            }

            // ✅ Always check wing equipment state every frame
            UpdateWingState();

            // ✅✅ NEW: Always update FLYING animation based on wing state
            if (cachedAnimators != null)
            {
                bool isMounted = mountControl.IsMounted();
                foreach (Animator anim in cachedAnimators)
                {
                    if (anim != null)
                    {
                        anim.SetBool("MOUNTED", isMounted);
                        anim.SetBool("CHARGING", charging);
                    }
                }
            }



            // Player input for movement states
            // OUTSIDE IsMovementAllowed - sneak and jump can always be pressed
            HandleStances();

            // ← COMPLETELY OUTSIDE everything, before any if checks
            if (!pccm.sneakKeyPressed)
                pccm.sneakKeyPressed = UnityEngine.Input.GetKeyDown(pccm.sneakKey);
            if (!jumpKeyPressed)
                jumpKeyPressed = UnityEngine.Input.GetButtonDown("Jump");

            // ... rest of LateUpdate unchanged
            if (player.IsMovementAllowed())
            {
                
                if (!pccm.crawlKeyPressed) pccm.crawlKeyPressed = UnityEngine.Input.GetKeyDown(pccm.crawlKey);
                if (!pccm.crouchKeyPressed) pccm.crouchKeyPressed = UnityEngine.Input.GetKeyDown(pccm.crouchKey);
                if (!pccm.walkKeyPressed) pccm.walkKeyPressed = UnityEngine.Input.GetKeyDown(pccm.walkKey);
                Debug.Log($"[LateUpdate] sneakKeyPressed before capture={pccm.sneakKeyPressed}, GetKeyDown={UnityEngine.Input.GetKeyDown(pccm.sneakKey)}");
                if (!pccm.sneakKeyPressed)
                    pccm.sneakKeyPressed = UnityEngine.Input.GetKeyDown(pccm.sneakKey);
            }
            //UpdateAnimations();


        }
        void HandleStances()
        {
            if (!isLocalPlayer && !isPreviewMode) return;
            if (string.IsNullOrEmpty(currentStance)) return;

            // In preview mode just always apply the stance, skip all movement/target checks
            if (isPreviewMode)
            {
                SetAnimatorBool(currentStance, true);
                return;
            }

            bool actuallyMoving = velocity.magnitude > 0.01f;
            bool intendsToMove = HasMovementIntent();
            if (actuallyMoving || intendsToMove)
            {
                ClearAllStances();
                stanceCooldownTimer = Time.time + 0.05f;
                return;
            }
            if (Time.time < stanceCooldownTimer) return;
            if (hasActiveTarget && player.target != null)
            {
                SetAnimatorBool(currentStance, true);
            }
            else if (player.target == null)
            {
                hasActiveTarget = false;
                currentStance = "";
                ClearAllStances();
            }
        }
        ///
        /// Player Classes
        /// 


        // Cache for performance
        private PlayerClassData _cachedClassData;
        public PlayerClassData ClassData
        {
            get
            {
                if (currentClass == PlayerClass.None)
                    return null;

                return GetClassData(currentClass);
            }
        }


        /// <summary>
        /// CLASS WEAPON RESTRICTIONS
        /// </summary>
        /// <param name="newClass"></param>







        // Optional: hard block attack usage

        // ========================================================================
        // CLASS SELECTION
        // ========================================================================

        [Server]
        public void SetClass(PlayerClass newClass)
        {
            if (currentClass == newClass) return;

            PlayerClassData classData = GetClassData(newClass);
            if (classData == null)
            {
                Debug.LogError($"❌ Class data not found for {newClass}");
                return;
            }

            Debug.Log($"✅ Setting class to {classData.className} for {player.name}");

            currentClass = newClass;

            // Apply class bonuses
            ApplyClassStats(classData);

            // Grant starting skills for level 1 characters
            if (player.level.current == 1)
            {
                Debug.Log($"✅ Granting {classData.startingSkills.Count} starting skills");
                GrantStartingSkills(classData);
            }

            // Unequip invalid weapons for new class
            UnequipInvalidItems();

            Debug.Log($"✅ {player.name} is now a {classData.className}! Total skills: {player.skills.skills.Count}");
        }

        [Server]
        void ApplyClassStats(PlayerClassData classData)
        {
            int currentLevel = player.level.current;

            // Calculate new max health/mana
            int newMaxHealth = classData.GetHealthAtLevel(currentLevel);
            int newMaxMana = classData.GetManaAtLevel(currentLevel);

            // Restore to full health/mana
            player.health.current = player.health.max;
            player.mana.current = player.mana.max;

            Debug.Log($"Applied {classData.className} stats - HP: {player.health.max}, MP: {player.mana.max}");
        }

        [Server]
        void GrantStartingSkills(PlayerClassData classData)
        {
            // Clear existing skills first (optional - only if you want a fresh start)
            // player.skills.skills.Clear();

            foreach (ScriptableSkill skillData in classData.startingSkills)
            {
                if (skillData != null)
                {
                    // Check if player already has this skill
                    bool alreadyHasSkill = false;
                    foreach (Skill existingSkill in player.skills.skills)
                    {
                        if (existingSkill.name == skillData.name)
                        {
                            alreadyHasSkill = true;
                            break;
                        }
                    }

                    if (!alreadyHasSkill)
                    {
                        // Create new skill at level 1 (learned)
                        Skill newSkill = new Skill(skillData);
                        newSkill.level = 1; // ✅ Important: Set to level 1 so it's "learned"
                        player.skills.skills.Add(newSkill);
                        Debug.Log($"Granted starting skill: {skillData.name}");
                    }
                }
            }
        }

        // ======================================================================
        // EQUIPMENT VALIDATION
        // ======================================================================

        /// <summary>
        /// Check if player can equip a weapon based on class restrictions.
        /// </summary>
        /// 




        public bool CanEquipItem(ScriptableItem item)
        {
            if (item == null) return false;

            // ✅ Read weapon/armor type fresh from the ScriptableObject
            if (item is WeaponItem weapon)
                return ClassData.CanUseWeapon(weapon.weaponType);
            else if (item is EquipmentItem armor)
                return ClassData.CanEquipArmor(armor);

            return true;
        }


        /// <summary>
        /// Unequip items that are no longer valid for the current class.
        /// Called when class changes.
        /// </summary>
        [Server]
        void UnequipInvalidItems()
        {
            if (ClassData == null) return;

            for (int i = 0; i < player.equipment.slots.Count; i++)
            {
                ItemSlot slot = player.equipment.slots[i];
                if (slot.amount <= 0) continue;

                if (slot.item.data is WeaponItem weapon)
                {
                    if (!ClassData.CanUseWeapon(weapon.weaponType))
                    {
                        if (player.inventory.Add(slot.item, slot.amount))
                        {
                            slot.amount = 0;
                            player.equipment.slots[i] = slot;
                            TargetShowInvalidEquipmentMessage(player.connectionToClient, weapon.name);
                        }
                    }
                }
                else if (slot.item.data is EquipmentItem armor)
                {
                    if (!ClassData.CanEquipArmor(armor))
                    {
                        if (player.inventory.Add(slot.item, slot.amount))
                        {
                            slot.amount = 0;
                            player.equipment.slots[i] = slot;
                            TargetShowInvalidEquipmentMessage(player.connectionToClient, armor.name);
                        }
                    }
                }
            }
        }

        [TargetRpc]
        void TargetShowInvalidEquipmentMessage(NetworkConnection target, string itemName)
        {
            Debug.Log($"{itemName} was unequipped - your class cannot use this weapon!");
            // You can show a UI popup here if you have one
        }

        // ======================================================================
        // SKILL VALIDATION
        // ======================================================================

        public bool CanLearnSkill(ScriptableSkill skill)
        {
            if (skill == null) return false;
            if (currentClass == PlayerClass.None) return true; // No restrictions

            PlayerClassData classData = ClassData;
            if (classData == null) return true;

            int playerLevel = player.level.current;
            return classData.CanLearnSkill(skill, playerLevel);
        }

        /// <summary>
        /// Get list of skills available to learn at current level.
        /// </summary>
        public List<ScriptableSkill> GetAvailableSkills()
        {
            if (ClassData == null) return new List<ScriptableSkill>();
            return ClassData.GetSkillsAtLevel(player.level.current);
        }

        // ======================================================================
        // HELPERS
        // ======================================================================

        public PlayerClassData GetClassData(PlayerClass classType)
        {
            return availableClasses.FirstOrDefault(c => c.classType == classType);
        }

        void OnClassChanged(PlayerClass oldClass, PlayerClass newClass)
        {
            Debug.Log($"Class changed from {oldClass} to {newClass}");

            if (ClassData != null)
            {
                // Change animator if class has custom animations
                if (ClassData.classAnimator != null)
                {
                    Animator anim = GetComponent<Animator>();
                    if (anim != null)
                        anim.runtimeAnimatorController = ClassData.classAnimator;
                }

                // Swap model if class has custom model
                if (ClassData.classSpecificModel != null)
                {
                    // TODO: Implement model swapping
                }
            }

            // Notify UI to update
            if (isLocalPlayer)
            {
                // Update UI panels, skill trees, etc.
            }
        }

        // ======================================================================
        // LEVEL UP HANDLING
        // ======================================================================

        public void OnLevelUp(int newLevel)
        {
            if (ClassData == null) return;

            // Recalculate stats for new level
            ApplyClassStats(ClassData);

            // ✅ Grant new skills unlocked at this level
            GrantSkillsAtLevel(newLevel);

            Debug.Log($"Level {newLevel}: Health max = {player.health.max}, Mana max = {player.mana.max}");
        }

        // ✅ NEW: Grant skills that unlock at a specific level
        [Server]
        void GrantSkillsAtLevel(int level)
        {
            foreach (var entry in ClassData.classSkills)
            {
                // Check if this skill unlocks at this exact level
                if (entry.requiredLevel == level && entry.skill != null)
                {
                    // Check if player already has this skill
                    bool alreadyHasSkill = false;
                    foreach (Skill existingSkill in player.skills.skills)
                    {
                        if (existingSkill.name == entry.skill.name)
                        {
                            alreadyHasSkill = true;
                            break;
                        }
                    }

                    if (!alreadyHasSkill)
                    {
                        // Add skill at level 0 (available but not learned)
                        Skill newSkill = new Skill(entry.skill);
                        newSkill.level = 0; // ✅ Level 0 = available to learn
                        player.skills.skills.Add(newSkill);

                        TargetNotifyNewSkillAvailable(player.connectionToClient, entry.skill.name);
                    }
                }
            }
        }

        [TargetRpc]
        void TargetNotifyNewSkillAvailable(NetworkConnection target, string skillName)
        {
            Debug.Log($"New skill available to learn: {skillName}");
            // You can show a UI notification here
        }

        // ============================================================================
        // STEP 4: Integration with existing Skills system
        // ============================================================================

        // Add this to your existing PlayerSkills class or call from it





        /// <summary>
        /// Barber
        /// </summary>


        private BarberStyleDatabase GetStyleDatabase()
        {
            if (cachedDatabase != null) return cachedDatabase;
            cachedDatabase = BarberStyleDatabaseProvider.Instance;
            return cachedDatabase;
        }

        ///
        /// sitting stuff chair parade
        /// ///
        /// [SyncVar(hook = nameof(OnSittingChanged))]
        private bool isSitting = false;
        private NetworkChair targetChair;
        public float interactRange = 100f;
        private bool isLocallyStanding = false;
        private bool hasReachedChair = false; // Track if we've reached the chair

        private bool HasMovementInput()
        {
            return UnityEngine.Input.GetKey(KeyCode.W) ||
                   UnityEngine.Input.GetKey(KeyCode.A) ||
                   UnityEngine.Input.GetKey(KeyCode.S) ||
                   UnityEngine.Input.GetKey(KeyCode.D) ||
                   UnityEngine.Input.GetKeyDown(KeyCode.Space) ||
                   (UnityEngine.Input.GetMouseButton(0) && UnityEngine.Input.GetMouseButton(1)); // ← BOTH required
        }

        private void SetSitAnimation(bool sitting)
        {
            foreach (var anim in cachedAnimators)
            {
                anim.SetBool("chairsit", sitting);

            }
        }

        [Command]
        public void CmdSit(NetworkChair chair)
        {
            if (chair == null) return;
            isSitting = true;
            RpcSetChair(chair);
        }

        [ClientRpc]
        private void RpcSetChair(NetworkChair chair)
        {
            targetChair = chair;
            hasReachedChair = false; // Reset flag
        }

        [Command]
        public void CmdStandUp()
        {
            isSitting = false;
            RpcClearChair();
        }

        [ClientRpc]
        private void RpcClearChair()
        {
            targetChair = null;
            hasReachedChair = false;
        }

        // SyncVar hook to handle state changes from server
        private void OnSittingChanged(bool oldValue, bool newValue)
        {
            if (newValue) // Sitting down
            {
                isLocallyStanding = false;
                hasReachedChair = false;
                controller.enabled = false;
                Rigidbody rb = GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true; // Changed to true to prevent falling
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                SetSitAnimation(true);
            }
            else // Standing up
            {
                isLocallyStanding = false;
                hasReachedChair = false;
                SetSitAnimation(false);

                Rigidbody rb = GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = false;
                }

                // Re-enable controller AFTER ensuring position is correct
                controller.enabled = true;
            }
        }

        /// <summary>
        /// TheTube
        /// </summary>
        [ClientCallback]
        IEnumerator SetTubeAnimatorAtEndOfFrame()
        {
            yield return new WaitForEndOfFrame();

            bool isMoving = rb.linearVelocity.sqrMagnitude > 0.01f;
            Vector3 localVel = transform.InverseTransformDirection(rb.linearVelocity);

            // ✅ Use cachedAnimators instead
            foreach (Animator anim in cachedAnimators)
            {
                if (anim == null) continue;

                if (isMoving)
                    anim.Play("Grounded", 0);

                anim.SetFloat("DirX", localVel.x);
                anim.SetFloat("DirZ", localVel.z);
                anim.SetBool("MOVING", isMoving);
            }

            Debug.Log($"Tube anim set on {cachedAnimators.Length} animators - DirX={localVel.x:F2}, DirZ={localVel.z:F2}, MOVING={isMoving}");
        }


        Vector3 ApplyGravity(Vector3 currentVelocity, bool isGrounded, Vector3 gravityDirection, float gravityStrength)
        {
            if (!isGrounded)
            {
                // Add gravity force along custom gravity vector
                return currentVelocity + gravityDirection * gravityStrength * Time.fixedDeltaTime;
            }
            // If grounded, no gravity force applied (stick force handled elsewhere)
            return currentVelocity;
        }
        void AlignToTube(Rigidbody rb, Transform tubeCenter)
        {
            // Vector from tube center to player
            Vector3 upDirection = (rb.position - tubeCenter.position).normalized;

            // Smoothly rotate the player so their local up matches tube's surface normal
            Quaternion targetRotation = Quaternion.FromToRotation(rb.transform.up, upDirection) * rb.transform.rotation;
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, Time.fixedDeltaTime * 5f));
        }

        public thetube tubeScript
        {
            get
            {
                if (_tubeScript == null)
                {
                    GameObject cylinder = GameObject.Find("cylinder");
                    if (cylinder != null)
                        _tubeScript = cylinder.GetComponent<thetube>();
                }
                return _tubeScript;
            }
        }


        ///
        ///WORLDMAP
        ///
        [Command]
        public void CmdRequestMarkers()
        {
            if (ServerEntityTracker.singleton != null)
            {
                List<MarkerData> markers = ServerEntityTracker.singleton.GetMarkersForPlayer(this.GetComponent<Player>());
                Debug.Log($"Server sending {markers.Count} markers, first position: {(markers.Count > 0 ? markers[0].position.ToString() : "none")}");
                TargetReceiveMarkers(markers);
            }
        }

        [TargetRpc]
        void TargetReceiveMarkers(List<MarkerData> markers)
        {
            if (UIWorldMap.localInstance == null) return;

            // Remove any markers with 0,0,0 to prevent all markers snapping to origin
            markers.RemoveAll(m => m.position == Vector3.zero);

            UIWorldMap.localInstance.UpdateMarkers(markers);
        }





        /// <summary>
        /// Skillbar
        /// </summary>

        private UISkillbar _skillbar;
        public UISkillbar skillbar
        {
            get
            {
                if (_skillbar == null)
                    _skillbar = FindFirstObjectByType<UISkillbar>();
                return _skillbar;
            }
        }
        IEnumerator LoadWhenReady()
        {
            // ✅ Wait until at least one skill has been synced from the server
            yield return new WaitUntil(() => skills.skills.Count > 0);

            // small extra buffer to make sure all skills are synced, not just the first
            yield return new WaitForSeconds(0.2f);

            player.skillbar.Load();
        }

        /// <summary>
        /// chat
        /// </summary>
        /// 

        [Command]
        void CmdPlayEmote(string command)
        {
            RpcPlayEmote(command);
        }

        private static readonly Dictionary<string, string> emoteMap = new Dictionary<string, string>()
{
    { "/sleep", "sleep" },
    { "/sit", "sit" },
    { "/clap", "clap" },
    { "/yell", "yell" },
    { "/headspin", "headspin" },
    { "/cheer", "cheer" },
    { "/salute", "salute" },
    { "/wave", "wave" },
    { "/cry", "cry" },
    { "/point", "point" },
    { "/bow", "bow" },
    { "/kneel", "kneel" },
    { "/breakdance", "breakdance" },
    { "/dance", "dance" },
    { "/taunt", "taunt" },
    { "/flex", "flex" },
    { "/roar", "roar" }
};

        [ClientRpc]
        void RpcPlayEmote(string command)
        {
            Debug.Log($"RpcPlayEmote received command: '{command}'");

            var anim = GetComponent<Animator>();
            if (anim == null)
            {
                Debug.LogWarning("Animator not found on player");
                return;
            }

            string cmd = command.Trim().ToLower();

            foreach (var pair in emoteMap)
            {
                if (cmd.StartsWith(pair.Key))
                {
                    Debug.Log($"Triggering animation: {pair.Value}");
                    anim.SetTrigger(pair.Value);
                    return;
                }
            }
            Debug.LogWarning("Unknown emote command: " + command);
        }

        bool HandleEmoteCommand(string text)
        {
            string cmd = text.Trim().ToLower();

            foreach (var pair in emoteMap)
            {
                if (cmd.StartsWith(pair.Key))
                {
                    CmdPlayEmote(text);
                    return true;
                }
            }
            return false;
        }
        void OnChatSubmitted(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            // Use your existing handler to check and send emote commands
            if (HandleEmoteCommand(text))
            {
                // Handled as emote, so don't treat as normal chat
                return;
            }

            // Otherwise, handle normal chat message here...
        }

        private UIChat _chat;
        public UIChat chat
        {
            get
            {
                if (_chat == null)
                    _chat = FindFirstObjectByType<UIChat>();
                return _chat;
            }
        }


        /// <summary>
        /// previewer
        /// </summary>
        /// 
        private IEnumerator ActivatePreviewerWithDelay(float delaySeconds)
        {
            yield return new WaitForSeconds(delaySeconds);

            MyEquipmentPreviewer previewer = GameObject.FindObjectOfType<MyEquipmentPreviewer>(true);
            if (previewer != null)
            {
                previewer.gameObject.SetActive(true);
                Debug.Log("EquipmentViewer GameObject activated after delay");
            }
            else
            {
                Debug.LogError("EquipmentPreviewer component not found.");
            }
        }
        public void CtrlClickPreview(EquipmentItem itemData)
        {
            if (previewer == null)
                previewer = FindFirstObjectByType<MyEquipmentPreviewer>();

            previewer.PreviewEquipmentItem(itemData);
        }

        /// <summary>
        /// STEAM
        /// </summary>
        IEnumerator RegisterSteamIDDelayed()
        {
            Debug.Log("[CLIENT] Waiting for Steamworks initialization...");

            float timeout = 10f; // 10 second timeout
            float elapsed = 0f;

            // Wait until Heathen's Steamworks is initialized
            while (!Heathen.SteamworksIntegration.API.App.Initialized && elapsed < timeout)
            {
                yield return new WaitForSeconds(0.1f);
                elapsed += 0.1f;
            }

            // Check if we timed out
            if (!Heathen.SteamworksIntegration.API.App.Initialized)
            {
                Debug.LogError("[CLIENT] Steamworks failed to initialize within timeout period!");
                yield break;
            }

            Debug.Log("[CLIENT] Steamworks initialized, retrieving Steam ID...");

            // Now safe to read SteamID using Heathen's API
            try
            {
                CSteamID steamID = Heathen.SteamworksIntegration.API.User.Client.Id;
                ulong steamIdLong = steamID.m_SteamID;

                if (steamIdLong != 0)
                {
                    player.CmdRegisterID(steamIdLong);
                    Debug.Log($"[CLIENT] Successfully sent SteamID to server: {steamIdLong}");
                }
                else
                {
                    Debug.LogError("[CLIENT] Steam ID is 0, cannot send to server!");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[CLIENT] Error retrieving Steam ID: {ex.Message}");
            }
        }



        /// <summary>
        /// battlestances
        /// </summary>

        // KEEP ONLY THESE CACHE VARIABLES



        #region Constants & Cache

        public const int PRIMARY_WEAPON_SLOT = 22;
        public const int SECONDARY_WEAPON_SLOT = 23;

        private Entity lastSelectedMonster = null;
        private WeaponItem cachedMainWeapon = null;
        private WeaponItem cachedOffWeapon = null;

        private static readonly string[] allStanceParams = {
        "stance_mainhand", "stance_offhand", "stance_dualwield", "stance_staff",
        "stance_2hsword", "stance_2hmace", "stance_2haxe", "stance_polearm",
        "stance_bow", "stance_rifle", "stance_pistol", "stance_dualwield_gun",
        "stance_shield", "stance_unarmed", "stance_sentry_shield"
    };
        #endregion

        #region Public State
        public bool combatMode = false;
        public string mainHandAni;
        public string offHandAni;
        #endregion

        #region Helper Methods - Animator Control
        private void SetAnimatorBool(string paramName, bool value)
        {
            // Never let stance params fire while charging
            if (charging && paramName != "CHARGING" && paramName != "MOUNTED")
                return;

            foreach (Animator anim in cachedAnimators)
                if (anim != null)
                    anim.SetBool(paramName, value);
        }

        private void SetAnimatorTrigger(string triggerName)
        {
            foreach (Animator anim in cachedAnimators)
                if (anim != null)
                    anim.SetTrigger(triggerName);
        }

        private void SetHandStates(bool closeRight, bool closeLeft)
        {
            bool weaponsDrawn = CURRENT_HOLSTER_STATE == HOLSTER_STATE.DRAWN;

            foreach (Animator anim in cachedAnimators)
            {
                if (anim == null) continue;
                anim.SetBool("closeRight", closeRight);
                anim.SetBool("closeLeft", closeLeft);

                // ✅ Trigger open = false if weapon is drawn in that hand
                anim.SetBool("righttriggeropen", weaponsDrawn && _hasMainHandWeapon ? false : !closeRight);
                anim.SetBool("lefttriggeropen", weaponsDrawn && _hasOffHandWeapon ? false : !closeLeft);
            }
        }

        private void HideAllSheaths()
        {
            if (onehandmainhandsheath != null) onehandmainhandsheath.SetActive(false);
            if (onehandoffhandsheath != null) onehandoffhandsheath.SetActive(false);
            if (twohandmainhandsheath != null) twohandmainhandsheath.SetActive(false);
            if (twohandoffhandsheath != null) twohandoffhandsheath.SetActive(false);
            if (staffsheath != null) staffsheath.SetActive(false);
            if (shieldsheath != null) shieldsheath.SetActive(false);
        }
        #endregion

        #region Equipment Helpers
        private bool HasWeaponInSlot(int slotIndex) =>
            player.equipment.slots.Count > slotIndex && player.equipment.slots[slotIndex].amount > 0;

        public WeaponItem GetWeaponInSlot(int slotIndex)
        {
            if (!HasWeaponInSlot(slotIndex)) return null;
            return player.equipment.slots[slotIndex].item.data as WeaponItem;
        }

        public ScriptableItem.HandsRequired GetHands()
        {
            int index = GetEquippedWeaponIndex();
            return pe.slots[index].item.data.hands;
        }
        #endregion

        #region Combat Toggle - Unified
        [Server]
        public void ServerToggleCombat(bool combatActive, bool playAni) =>
            RpcToggleCombat(combatActive, playAni);

        [Command]
        public void CmdToggleCombat(bool combatActive, bool playAni) =>
            RpcToggleCombat(combatActive, playAni);

        [ClientRpc]
        public void RpcToggleCombat(bool combatActive, bool playAni)
        {
            combatMode = combatActive;
            ApplyCombatState(combatActive);
            if (playAni) PlayAnimation();
            StartCoroutine(DelayedToggle(combatActive));
        }

        private void ApplyCombatState(bool combatActive)
        {
            if (combatActive)
            {
                bool hasMainHand = HasWeaponInSlot(PRIMARY_WEAPON_SLOT);
                bool hasOffHand = HasWeaponInSlot(SECONDARY_WEAPON_SLOT);
                SetHandStates(hasMainHand, hasOffHand);
            }
            else
            {
                SetHandStates(false, false);
            }
        }

        IEnumerator DelayedToggle(bool combatActive)
        {
            yield return new WaitForSeconds(0.6f);
            if (this != null)
                combatMode = (CURRENT_HOLSTER_STATE == HOLSTER_STATE.DRAWN);
        }
        #endregion

        #region Animation System
        public void PlayAnimation()
        {
            if (!ValidateAnimationComponents()) return;

            (mainHandAni, offHandAni) = DetermineAnimations();

            // Combine animations for dual-wielding
            string combinedAni = CombineAnimations(mainHandAni, offHandAni);
            if (!string.IsNullOrEmpty(combinedAni))
            {
                mainHandAni = combinedAni;
                offHandAni = "";
            }

            Debug.Log($"Final animation: {mainHandAni}");
            ApplyAnimationTriggers(mainHandAni, offHandAni);
        }

        private bool ValidateAnimationComponents()
        {
            if (this == null || player == null || player.equipment == null) return false;
            if (player.equipment.slots == null || player.equipment.slots.Count < 24) return false;

            foreach (Animator anim in cachedAnimators)
                if (anim != null) return true;

            return false;
        }

        private (string mainHand, string offHand) DetermineAnimations()
        {
            string main = "";
            string off = "";

            WeaponItem mainWeapon = GetWeaponInSlot(PRIMARY_WEAPON_SLOT);
            WeaponItem offWeapon = GetWeaponInSlot(SECONDARY_WEAPON_SLOT);

            if (mainWeapon != null)
            {
                bool isTwoHanded = mainWeapon.hands == ScriptableItem.HandsRequired.TWO_HANDED;
                main = isTwoHanded ? "2MainHand" : "1MainHand";
            }

            if (offWeapon != null)
            {
                bool isTwoHanded = offWeapon.hands == ScriptableItem.HandsRequired.TWO_HANDED;

                if (offWeapon.weaponType == ScriptableItem.WeaponType.Shield)
                    off = "Shield";
                else
                    off = isTwoHanded ? "2OffHand" : "1OffHand";
            }

            return (main, off);
        }

        private string CombineAnimations(string main, string off)
        {
            if (string.IsNullOrEmpty(main) || string.IsNullOrEmpty(off))
                return null;

            return (main, off) switch
            {
                ("1MainHand", "1OffHand") => "MixHilts",
                ("2MainHand", "2OffHand") => "MixBackBack",
                ("1MainHand", "2OffHand") => "MixHiltBack",
                ("2MainHand", "1OffHand") => "MixBackHilt",
                ("1MainHand", "Shield") => "MixHiltShield",
                ("2MainHand", "Shield") => "MixBackShield",
                ("1MainHandGun", "1OffHandGun") => "MixHilts",
                ("2MainHandGun", "2OffHandGun") => "MixBackBack",
                ("1MainHandGun", "2OffHandGun") => "MixHiltBack",
                ("2MainHandGun", "1OffHandGun") => "MixBackHilt",
                ("1MainHandGun", "Shield") => "MixHiltShield",
                ("2MainHandGun", "Shield") => "MixBackShield",
                _ => null
            };
        }

        private void ApplyAnimationTriggers(string main, string off)
        {
            if (!string.IsNullOrEmpty(main)) SetAnimatorTrigger(main);
            if (!string.IsNullOrEmpty(off)) SetAnimatorTrigger(off);
        }
        #endregion

        #region Stance System
        public void monster_selected()
        {
            Debug.Log($"monster_selected - player null: {player == null}, isLocalPlayer: {player == Player.localPlayer}, target: {player?.target?.name ?? "NULL"}");
            if (player == null || player != Player.localPlayer) return;

            string state = Player.localPlayer.state;
            Debug.Log($"monster_selected - state: {state}, currentStance before: '{currentStance}', hasActiveTarget: {hasActiveTarget}");
            if (state == "DEAD" || state == "MOUNTED") return;

            if (player.target == null)
            {
                ClearAllStances();
                SetHandStates(false, false);
                return;
            }

            WeaponItem mainWeapon = GetWeaponInSlot(PRIMARY_WEAPON_SLOT);
            WeaponItem offWeapon = GetWeaponInSlot(SECONDARY_WEAPON_SLOT);
            Debug.Log($"monster_selected - mainWeapon: {mainWeapon?.name ?? "NULL"}, offWeapon: {offWeapon?.name ?? "NULL"}");

            cachedMainWeapon = mainWeapon;
            cachedOffWeapon = offWeapon;
            lastSelectedMonster = player.target;
            ApplyStance(mainWeapon, offWeapon);
        }
        [Command]
        public void CmdClearTarget()
        {
            player.target = null;
        }
        public void ApplyStance(WeaponItem mainWeapon, WeaponItem offWeapon)
        {
            Debug.Log("ApplyStance called with target: " + (player.target != null ? player.target.name : "NULL") + "\n" + System.Environment.StackTrace);

            if (!isPreviewMode && (player == null || player.target == null))
            {
                ClearAllStances();
                currentStance = "";
                return;
            }

            ClearAllStances();
            bool hasMainHand = mainWeapon != null;
            bool hasOffHand = offWeapon != null;
            string stance = DetermineStance(hasMainHand, hasOffHand, mainWeapon, offWeapon);
            currentStance = stance;
            if (!string.IsNullOrEmpty(stance))
            {
                SetAnimatorBool(stance, true);
                SetHandStates(true, true);
            }
            else
            {
                SetHandStates(false, false);
            }
        }
        private bool HasShieldInOffhand()
        {
            if (player.equipment.slots.Count <= SECONDARY_WEAPON_SLOT) return false;
            if (player.equipment.slots[SECONDARY_WEAPON_SLOT].amount == 0) return false;
            ScriptableItem data = player.equipment.slots[SECONDARY_WEAPON_SLOT].item.data;
            return data != null && data.weaponType == ScriptableItem.WeaponType.Shield;
        }
        private string DetermineStance(bool hasMainHand, bool hasOffHand, WeaponItem mainWeapon, WeaponItem offWeapon)
        {
            // Shield check (covers both the slot-data path AND WeaponItem path)
            if (HasShieldInOffhand())
            {
                battlescripts bs = player.GetComponent<battlescripts>();
                bool isSentry = bs != null && bs.currentClass == PlayerClass.Sentry;
                return isSentry ? "stance_sentry_shield" : "stance_shield";
            }

            // Unarmed
            if (!hasMainHand && !hasOffHand) return "stance_unarmed";

            // Bow (two-handed ranged)
            if (IsWeaponType(mainWeapon, ScriptableItem.WeaponType.Bow) ||
                IsWeaponType(offWeapon, ScriptableItem.WeaponType.Bow))
                return "stance_bow";

            // Dual wield guns
            if (hasMainHand && hasOffHand &&
                IsWeaponType(mainWeapon, ScriptableItem.WeaponType.Gun) &&
                IsWeaponType(offWeapon, ScriptableItem.WeaponType.Gun))
                return "stance_dualwield_gun";

            // Dual wield melee
            if (hasMainHand && hasOffHand &&
                IsOneHanded(mainWeapon) && IsOneHanded(offWeapon) &&
                !IsWeaponType(mainWeapon, ScriptableItem.WeaponType.Gun))
                return "stance_dualwield";

            // Two-handed weapons
            string twoHandedStance = GetTwoHandedStance(mainWeapon);
            if (!string.IsNullOrEmpty(twoHandedStance)) return twoHandedStance;

            twoHandedStance = GetTwoHandedStance(offWeapon);
            if (!string.IsNullOrEmpty(twoHandedStance)) return twoHandedStance;

            // Single pistol
            if ((hasMainHand && IsOneHandedGun(mainWeapon)) ||
                (hasOffHand && IsOneHandedGun(offWeapon)))
                return "stance_pistol";

            // Single weapon
            if (hasMainHand && !hasOffHand) return "stance_mainhand";
            if (hasOffHand && !hasMainHand) return "stance_offhand";

            return "stance_unarmed";
        }

        private string GetTwoHandedStance(WeaponItem weapon)
        {
            if (weapon == null || weapon.hands != ScriptableItem.HandsRequired.TWO_HANDED)
                return null;

            return weapon.weaponType switch
            {
                ScriptableItem.WeaponType.Sword => "stance_2hsword",
                ScriptableItem.WeaponType.Mace => "stance_2hmace",
                ScriptableItem.WeaponType.Axe => "stance_2haxe",
                ScriptableItem.WeaponType.Staff => "stance_staff",
                ScriptableItem.WeaponType.Polearm => "stance_polearm",
                ScriptableItem.WeaponType.Gun => "stance_rifle",
                _ => null
            };
        }

        private bool IsWeaponType(WeaponItem weapon, ScriptableItem.WeaponType type) =>
            weapon != null && weapon.weaponType == type;

        private bool IsOneHanded(WeaponItem weapon) =>
            weapon != null && weapon.hands == ScriptableItem.HandsRequired.ONE_HANDED;

        private bool IsOneHandedGun(WeaponItem weapon) =>
            weapon != null &&
            weapon.weaponType == ScriptableItem.WeaponType.Gun &&
            weapon.hands == ScriptableItem.HandsRequired.ONE_HANDED;

        public void monster_not_selected()
        {
            ClearAllStances();
            SetHandStates(false, false);
            SetAnimatorBool("MOVING", true); // ← force transition back to idle
            currentStance = "";
            lastSelectedMonster = null;
            cachedMainWeapon = null;
            cachedOffWeapon = null;
        }

        private void ClearAllStances()
        {
            foreach (Animator anim in cachedAnimators)
            {
                if (anim == null) continue;
                foreach (string stance in allStanceParams)
                    anim.SetBool(stance, false);
            }
        }
        #endregion

        #region Hand Control
        public void CloseAll()
        {
            if (cachedAnimators == null) return;
            ClearAllStances();
            SetHandStates(true, true);
            HideAllSheaths();
        }

        public void OpenAll()
        {
            SetAnimatorBool("OpenLeft", true);
            SetAnimatorBool("OpenRight", true);
        }

        public void CloseLeft()
        {
            foreach (var anim in cachedAnimators)
            {
                if (anim == null) continue;
                anim.SetBool("closeLeft", true);
                anim.SetBool("lefttriggeropen", false);
            }
        }

        public void CloseRight()
        {
            foreach (var anim in cachedAnimators)
            {
                if (anim == null) continue;
                anim.SetBool("closeRight", true);
                anim.SetBool("righttriggeropen", false);
            }
        }

        public void OpenLeft() => SetAnimatorBool("OpenLeft", true);

        public void OpenRight() => SetAnimatorBool("OpenRight", true);

        void ResetAllAnimators()
        {
            ClearAllStances();
            SetHandStates(false, false);
            HideAllSheaths();
        }
        #endregion

        #region Monster Category (Legacy - could be removed if unused)
        public void MonsterSelected(Entity monster)
        {
            string category = GetMonsterCategory(monster);
            HandleMonsterBasedOnCategory(category);
        }

        private string GetMonsterCategory(Entity monster)
        {
            if (monster.goon) return "goon";
            if (monster.boss) return "boss";
            return "goon";
        }

        private void HandleMonsterBasedOnCategory(string category)
        {
            switch (category)
            {
                case "Boss":
                    Debug.Log("Handling Boss Monster");
                    break;
                case "Elite":
                    Debug.Log("Handling Elite Monster");
                    break;
                case "Normal":
                    break;
                default:
                    Debug.LogWarning("Unknown monster category");
                    break;
            }
        }
        #endregion




        /// <summary>
        /// FISHING
        /// </summary>

        void UpdateReeling()
        {
            // Hold mouse to reel
            bool holding = UnityEngine.Input.GetMouseButton(0);

            if (holding)
            {
                tension += tensionIncreaseRate * Time.deltaTime;

                if (fish)
                {
                    fish.transform.position = Vector3.MoveTowards(
                        fish.transform.position,
                        transform.position,
                        reelSpeed * Time.deltaTime
                    );
                }
            }
            else
            {
                tension -= tensionDecreaseRate * Time.deltaTime;
            }

            tension = Mathf.Clamp(tension, 0, tensionMax);

            if (tension >= tensionMax)
            {
                Debug.Log("❌ Line broke!");
                reeling = false;
                fish = null;
            }

            // Catch if close enough
            if (fish && Vector3.Distance(fish.transform.position, transform.position) < 1.5f)
            {
                Debug.Log("🎉 Caught Fish!");
                NetworkServer.Destroy(fish.gameObject);
                reeling = false;
            }
        }

        public void SetBobber(BobberAttractor b)
        {
            bobber = b;
        }


        /// <summary>
        /// Costumes
        /// </summary>
        /// 
        // ✅ FIXED equipmentchanger - paste this into battlescripts.cs to replace the existing one

        public void equipmentchanger(SyncList<ItemSlot>.Operation op, int index, ItemSlot oldSlot, ItemSlot newSlot)
        {
            if (player == null)
                return;

            // Animator logic - only for local player
            if (player == Player.localPlayer && index != 22 && index != 23)
            {
                if (cachedAnimators != null)
                {
                    foreach (Animator anim in cachedAnimators)
                    {
                        if (anim != null)
                            anim.keepAnimatorStateOnDisable = true;
                    }
                }
                StartCoroutine(DelayedAnimatorReset());
            }

            ScriptableItem oldItem = oldSlot.amount > 0 ? oldSlot.item.data : null;
            ScriptableItem newItem = newSlot.amount > 0 ? newSlot.item.data : null;
            ScriptableItem oldCostume = oldSlot.amount > 0 ? oldSlot.item.dataCostume : null;
            ScriptableItem newCostume = newSlot.amount > 0 ? newSlot.item.dataCostume : null;
            WeaponEnchantEffect.EnchantType oldEnchant = oldSlot.amount > 0 ? oldSlot.item.enchant : WeaponEnchantEffect.EnchantType.NONE;
            WeaponEnchantEffect.EnchantType newEnchant = newSlot.amount > 0 ? newSlot.item.enchant : WeaponEnchantEffect.EnchantType.NONE;

            Debug.Log($"[equipmentchanger] Player: {player.name}, Slot {index}: oldItem={oldItem?.name ?? "null"}, newItem={newItem?.name ?? "null"}");
            Debug.Log($"[equipmentchanger] oldEnchant={oldEnchant}, newEnchant={newEnchant}");

            // Only refresh if anything actually changed
            // Only refresh if anything actually changed
            if (oldItem != newItem || oldCostume != newCostume || oldEnchant != newEnchant)
            {
                try
                {
                    if (index != 22 && index != 23)
                    {
                        Debug.Log($"🚀 Refreshing UMA visuals for non-weapon slot {index}");
                        RefreshUMAEquipmentVisuals();   // <-- put this back
                        StartCoroutine(DelayedEquipmentRefresh());
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"❌ Exception in equipmentchanger: {ex.Message}\n{ex.StackTrace}");
                }
            }


            // Refresh the specific slot that changed
            ItemSlot slot = pe.slots[index];
            if (slot.amount > 0 && slot.item.dataCostume != null)
                RefreshLocationdatacostume(index);
            else
                pe.RefreshLocation(index);

            // Refresh holster visuals when weapon slots change
            if (index == 22 || index == 23)
            {
                if (holsterRefreshCoroutine != null)
                    StopCoroutine(holsterRefreshCoroutine);
                holsterRefreshCoroutine = StartCoroutine(DelayedHolsterRefresh());
            }

            // Handle enchant changes for weapon slots
            if (index == 22 || index == 23)
            {
                string handName = index == 22 ? "mainhand" : "offhand";
                if (oldEnchant != newEnchant)
                {
                    Debug.Log($"🔮 Enchant changed on {handName}: {oldEnchant} → {newEnchant}");
                    if (newEnchant == WeaponEnchantEffect.EnchantType.NONE)
                    {
                        Debug.Log($"🔮 Removing enchant from {handName}");
                        StartCoroutine(RemoveEnchantFromHandWhenReady(handName));
                    }
                    else
                    {
                        Debug.Log($"🔮 Applying enchant {newEnchant} to {handName}");
                        StartCoroutine(ApplyEnchantWithRetry(index, handName, newEnchant));
                    }
                }
            }
        }
        IEnumerator DelayedHolsterRefresh()
        {
            if (!isLocalPlayer)
            {
                Debug.Log("⚠️ DelayedHolsterRefresh skipped - not local player");
                yield break;
            }

            yield return new WaitForSeconds(0.3f);
            Debug.Log($"🔄 DelayedHolsterRefresh: Current holster state = {CURRENT_HOLSTER_STATE}");

            // Store the current holster state before we start
            bool weaponIsDrawn = CURRENT_HOLSTER_STATE == HOLSTER_STATE.DRAWN;

            // ✅ DESTROY old hand weapons
            if (GetMainHandWeaponLocation != null)
            {
                int childCount = GetMainHandWeaponLocation.childCount;
                for (int i = childCount - 1; i >= 0; i--)
                {
                    Transform child = GetMainHandWeaponLocation.GetChild(i);
                    Debug.Log($"🗑️ Destroying old main hand weapon: {child.name}");
                    Destroy(child.gameObject);
                }
            }

            if (GetOffHandWeaponLocation != null)
            {
                int childCount = GetOffHandWeaponLocation.childCount;
                for (int i = childCount - 1; i >= 0; i--)
                {
                    Transform child = GetOffHandWeaponLocation.GetChild(i);
                    Debug.Log($"🗑️ Destroying old off hand weapon: {child.name}");
                    Destroy(child.gameObject);
                }
            }

            // ✅ DESTROY old holster models
            if (HolsterLocations != null)
            {
                foreach (Transform holsterLocation in HolsterLocations)
                {
                    if (holsterLocation != null)
                    {
                        int childCount = holsterLocation.childCount;
                        for (int i = childCount - 1; i >= 0; i--)
                        {
                            Transform child = holsterLocation.GetChild(i);
                            Debug.Log($"🗑️ Destroying old holster model: {child.name}");
                            Destroy(child.gameObject);
                        }
                    }
                }
            }

            yield return new WaitForEndOfFrame();
            yield return null;

            if (pe == null || pe.slots == null)
            {
                Debug.LogError("❌ DelayedHolsterRefresh: pe or pe.slots is null!");
                yield break;
            }

            Debug.Log($"🔄 Refreshing weapon slots. Total slots: {pe.slots.Count}");

            // Force refresh of weapon locations to spawn new weapons
            for (int i = 0; i < pe.slots.Count; ++i)
            {
                if (i != 22 && i != 23) continue;

                try
                {
                    ItemSlot slot = pe.slots[i];
                    Debug.Log($"🔄 Refreshing weapon slot {i}: amount={slot.amount}, hasCostume={slot.item.dataCostume != null}");

                    if (slot.amount > 0 && slot.item.dataCostume != null)
                    {
                        RefreshLocationdatacostume(i);
                    }
                    else
                    {
                        pe.RefreshLocation(i);
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"❌ Error refreshing weapon slot {i}: {ex.Message}\n{ex.StackTrace}");
                }
            }

            // ✅ FIX: Immediately hide hand weapons if sheathed to prevent flash
            yield return null; // Wait one frame for weapons to spawn

            if (!weaponIsDrawn) // If weapons should be sheathed
            {
                if (GetMainHandWeaponLocation != null && GetMainHandWeaponLocation.childCount > 0)
                {
                    GetMainHandWeaponLocation.GetChild(0).gameObject.SetActive(false);
                    Debug.Log("⚡ Immediately hid main hand weapon (sheathed)");
                }
                if (GetOffHandWeaponLocation != null && GetOffHandWeaponLocation.childCount > 0)
                {
                    GetOffHandWeaponLocation.GetChild(0).gameObject.SetActive(false);
                    Debug.Log("⚡ Immediately hid off hand weapon (sheathed)");
                }
            }

            // Wait for models to fully spawn
            yield return new WaitForSeconds(0.2f);

            // Now update visibility based on holster state
            try
            {
                HandleHolsterLogic();
                Debug.Log($"✅ DelayedHolsterRefresh complete: weapons {(weaponIsDrawn ? "drawn" : "sheathed")}");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ Error in HandleHolsterLogic: {ex.Message}\n{ex.StackTrace}");
            }

            // ✅ Reapply enchants
            yield return new WaitForSeconds(0.1f);

            if (pe != null && pe.slots != null)
            {
                Debug.Log("🔮 Reapplying enchants after holster refresh...");

                if (pe.slots.Count > 22)
                {
                    ItemSlot mainHandSlot = pe.slots[22];
                    if (mainHandSlot.amount > 0 && mainHandSlot.item.enchant != WeaponEnchantEffect.EnchantType.NONE)
                    {
                        Debug.Log($"🔮 Reapplying main hand enchant: {mainHandSlot.item.enchant}");
                        StartCoroutine(ApplyEnchantWithRetry(22, "mainhand", mainHandSlot.item.enchant));
                    }
                }

                if (pe.slots.Count > 23)
                {
                    ItemSlot offHandSlot = pe.slots[23];
                    if (offHandSlot.amount > 0 && offHandSlot.item.enchant != WeaponEnchantEffect.EnchantType.NONE)
                    {
                        Debug.Log($"🔮 Reapplying off hand enchant: {offHandSlot.item.enchant}");
                        StartCoroutine(ApplyEnchantWithRetry(23, "offhand", offHandSlot.item.enchant));
                    }
                }
            }
        }


        private IEnumerator RemoveEnchantFromHandWhenReady(string handName)
        {
            int maxFrames = 60;
            int frames = 0;

            Transform hand = null;
            Transform weaponMesh = null;

            while (frames < maxFrames)
            {
                hand = FindInChildren(transform, handName);
                if (hand != null)
                    weaponMesh = GetWeaponMesh(hand);

                if (weaponMesh != null)
                    break;

                frames++;
                yield return null;
            }

            if (weaponMesh == null)
                yield break;

            RemoveOldEnchants(weaponMesh);
            Debug.Log($"🧹 Removed enchant visuals from {handName}");
        }


        private IEnumerator DelayedEquipmentRefresh()
        {
            Debug.Log("🔄 DelayedEquipmentRefresh START");

            yield return new WaitForSeconds(0.5f);

            int maxWait = 100;
            int waited = 0;

            while (waited < maxWait)
            {
                Transform mainHand = FindInChildren(transform, "mainhand");
                Transform offHand = FindInChildren(transform, "offhand");

                if (mainHand != null && offHand != null)
                {
                    Transform mainMesh = GetWeaponMesh(mainHand);
                    Transform offMesh = GetWeaponMesh(offHand);

                    Debug.Log($"🔍 Waited {waited} frames: mainMesh={mainMesh?.name ?? "null"}, offMesh={offMesh?.name ?? "null"}");

                    if (mainMesh != null || offMesh != null)
                    {
                        Debug.Log("✅ [DelayedEquipmentRefresh] Weapon meshes ready, applying enchants");
                        ApplyWeaponEnchantVisuals();

                        yield return new WaitForEndOfFrame();
                        StartCoroutine(DelayedApplyEnchantsToAllWeapons());
                        yield break;
                    }
                }

                waited++;
                yield return new WaitForSeconds(0.05f);
            }

            Debug.LogWarning("⚠️ [DelayedEquipmentRefresh] Timeout after 100 frames");
        }
        // Refresh base items/costumes if changed
        private void RefreshItemsIfChanged(ItemSlot oldSlot, ItemSlot newSlot)
        {
            ScriptableItem oldItem = oldSlot.amount > 0 ? oldSlot.item.data : null;
            ScriptableItem newItem = newSlot.amount > 0 ? newSlot.item.data : null;
            ScriptableItem oldCostume = oldSlot.amount > 0 ? oldSlot.item.dataCostume : null;
            ScriptableItem newCostume = newSlot.amount > 0 ? newSlot.item.dataCostume : null;

            if (oldItem != newItem || oldCostume != newCostume)
            {
                Debug.Log($"[equipmentchanger] oldItem: {(oldItem?.name ?? "null")}, newItem: {(newItem?.name ?? "null")}");
                Debug.Log($"[equipmentchanger] oldCostume: {(oldCostume?.name ?? "null")}, newCostume: {(newCostume?.name ?? "null")}");

                for (int i = 0; i < pe.slots.Count; ++i)
                {
                    ItemSlot slot = pe.slots[i];
                    if (slot.amount > 0 && slot.item.dataCostume != null)
                        RefreshLocationdatacostume(i);
                    else
                        pe.RefreshLocation(i);
                }

                RefreshUMAEquipmentVisuals();
                StartCoroutine(WaitForHandsThenApplyEnchants());
            }
        }
        void UnlockedCallback(SyncHashSet<int>.Operation op, int q)
        {
            sortedCostume = unlockedCostume.ToList();
        }
        [Command]
        public void CmdCustomizeEquip(int index, int costumeIndex)
        {
            Player player = this.player;
            if (player == null) return;

            if (index < 0 || index >= player.inventory.slots.Count) return;
            ItemSlot slot = player.inventory.slots[index];
            if (slot.amount == 0 || slot.item.data == null) return;

            int costumeHash = player.bs.sortedCostume[costumeIndex];
            if (!player.bs.unlockedCostume.Contains(costumeHash)) return;

            ScriptableItem costumeItem = ScriptableItem.All[costumeHash];

            // === MUTATE ONLY THIS INVENTORY ITEM ===
            slot.item.costumeHash = costumeHash;
            slot.item.costumeCategoryOverride = costumeItem is EquipmentItem eq ? eq.category : "";
            player.inventory.slots[index] = slot;

            // === MUTATE EQUIPPED ITEM IF IT REFERENCES THE SAME INSTANCE ===
            for (int i = 0; i < player.equipment.slots.Count; i++)
            {
                ItemSlot equipSlot = player.equipment.slots[i];

                if (object.ReferenceEquals(equipSlot.item, slot.item))
                {
                    equipSlot.item.costumeHash = costumeHash;
                    equipSlot.item.costumeCategoryOverride = costumeItem is EquipmentItem eq2 ? eq2.category : "";
                    player.equipment.slots[i] = equipSlot;
                    break; // only update the corresponding equipped slot
                }
            }

            long cost = costumeItem.buyPrice + slot.item.data.buyPrice;
            player.gold -= cost;

            Debug.Log($"✅ Mutated inventory item '{slot.item.name}' to costumeHash={costumeHash} | Cost: {cost}");

            Database.singleton.SaveCostumeInventory(player.inventory);
            Database.singleton.SaveCostumeEquipment((PlayerEquipment)player.equipment);
        }



        public void RemoveCostumeFromSlot(int index)
        {
            if (index >= 0 && index < player.inventory.slots.Count)
            {
                ItemSlot slot = player.inventory.slots[index];
                // Clear costume data from existing item if there's an item present
                if (slot.amount > 0)
                {
                    slot.item.costumeHash = 0;
                    slot.item.costumeCategoryOverride = "";
                    player.inventory.slots[index] = slot;
                }
            }
        }
        // drag & drop /////////////////////////////////////////////////////////////
        void OnDragAndDrop_InventorySlot_NpcCostumeSlot(int[] slotIndices)
        {
            // slotIndices[0] = slotFrom; slotIndices[1] = slotTo
            ItemSlot slot = inventory.slots[slotIndices[0]];

            if (slot.item.data is EquipmentItem eq)
            {
                UINpcCostumeDialogue.singleton.inventoryIndex = slotIndices[0];
                UINpcCostumeDialogue.singleton.costumeIndex = -1;

            }
        }

        void OnDragAndClear_NpcCostumeSlot(int slotIndex)
        {
            UINpcCostumeDialogue.singleton.inventoryIndex = -1;
        }

        public void AddCostumeHash(int h)
        {
            ScriptableItem itemData = ScriptableItem.All[h];
            if (!(itemData is EquipmentItem))
                return;

            if (!unlockedCostume.Contains(h))
                unlockedCostume.Add(h);

        }


        /// <summary>
        /// leaderboards
        /// </summary>





        [Server]
        void ServerCheckDeath()
        {
            if (player == null) return;

            bool nowDead = player.health.current <= 0;

            // Death edge
            if (nowDead && !serverDead)
            {
                serverDead = true;

                player.totalDeaths++;

                Debug.Log($"[SERVER] {player.name} died. Deaths = {player.totalDeaths}");

                MyDatabases.singleton.SavePlayerStatsSafe(player);
                LeaderboardManager.instance?.UpdateLeaderboard();
            }

            // Respawn edge
            if (!nowDead && serverDead)
            {
                serverDead = false;
            }
        }






        ////
        ///Mail
        ///



        public void OnDragAndDrop_InventorySlot_MailSlot(int[] fromTo)
        {
            UINpcMailDialogue.singleton.HandleDragAndDrop_InventorySlot_MailSlot(fromTo);
        }

        //Auction
        /// <summary>
        /// ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// </summary>
        /// <param name="inventoryIndex"></param>
        /// <param name="price"></param>
        /// 


        [Command]
        public void Cmd_AuctionUnregister(int auctionIndex)
        {
            if (auctionIndex < 0 || auctionIndex >= MyDatabases.singleton.auctions.Count)
                return;

            CharacterAuction auction = MyDatabases.singleton.auctions[auctionIndex];

            // Only the seller can unregister their auction
            if (auction.seller == name)
            {
                // Return the item back to the seller's inventory
                inventory.Add(auction.slot.item, auction.amount);

                // Remove auction listing
                MyDatabases.singleton.auctions.RemoveAt(auctionIndex);

                Database.RemoveAuction(auction.id);
                Database.singleton.SaveInventory(inventory);
            }
        }

        void OnDragAndDrop_InventorySlot_AuctionSlot(int[] indices)
        {
            if (indices.Length < 2)
                return;

            int fromIndex = indices[0];
            int toIndex = indices[1];

            // Save the dragged inventory slot index to know what player wants to sell
            UINpcAuctionDialogue.singleton.inventoryIndex = fromIndex;

            // Update the sellSlot UI to reflect the dragged item (no need for SetItemSlot if you do direct UI updates)
            UINpcAuctionDialogue.singleton.UpdateSellSlotUI(Player.localPlayer);

            // Optional: you might want to disable dragging for that slot or mark it reserved
            // This depends on your inventory UI implementation.

            // Optional: update the original inventory slot UI to indicate "locked for auction"
        }

        void OnDragAndClear_AuctionSlot(int slotIndex)
        {
            // Optional: Cancel auction sale, or just update UI
            Debug.Log($"Cleared auction slot {slotIndex}.");
        }


        [Command]
        public void Cmd_AuctionSellItem(int inventoryIndex, long price)
        {
            if (0 <= inventoryIndex && inventoryIndex < inventory.slots.Count)
            {
                ItemSlot slot = inventory.slots[inventoryIndex];
                if (slot.amount > 0 && price > 0)
                {
                    bool success = Database.singleton.ListItem(player, inventoryIndex, price);

                    if (!success)
                    {
                        Debug.LogWarning("❌ Failed to list auction item.");
                        return;
                    }

                    int level = 0;
                    if (slot.item.data is EquipmentItem equipItem)
                        level = equipItem.minLevel;

                    CharacterAuction auction = new CharacterAuction
                    {
                        slot = slot,
                        amount = slot.amount,
                        gold = price,
                        seller = name,
                        name = slot.item.data.name,
                        itemName = slot.item.data.name,
                        itemLevel = level
                    };

                    // Add to auction
                    MyDatabases.singleton.auctions.Add(auction);

                    // ❗ Remove item BEFORE saving inventory
                    slot.amount = 0;
                    inventory.slots[inventoryIndex] = slot;

                    // Now save correct state
                    Database.singleton.SaveInventory(inventory);
                }
            }
        }

        [Command]
        public void Cmd_AuctionBuyItem(int auctionIndex)
        {
            if (0 <= auctionIndex && auctionIndex < MyDatabases.singleton.auctions.Count)
            {
                CharacterAuction auction = MyDatabases.singleton.auctions[auctionIndex];

                if (player.gold >= auction.gold)
                {
                    player.gold -= auction.gold;
                    Item item = new Item(auction.slot.item.data);
                    inventory.Add(item, auction.slot.amount);

                    if (Player.onlinePlayers.TryGetValue(auction.seller, out Player seller))
                    {
                        seller.gold += auction.gold;
                    }

                    // This removes auction from in-memory list
                    MyDatabases.singleton.auctions.RemoveAt(auctionIndex);

                    // But do you remove it from DB?
                    Database.RemoveAuction(auction.id);  // Make sure this is implemented correctly!
                    Database.singleton.SaveInventory(inventory);
                }
            }
        }




        /// <summary>
        /// // Movement//
        /// </summary>
        /// <param name="moveDirY"></param>
        /// <returns></returns>
        float ApplyGravity(float moveDirY)
        {
            // apply full gravity while falling
            if (!controller.isGrounded)
                // gravity needs to be * Time.fixedDeltaTime even though we multiply
                // the final controller.Move * Time.fixedDeltaTime too, because the
                // unit is 9.81m/s²
                return moveDirY + Physics.gravity.y * gravityMultiplier * Time.fixedDeltaTime;
            // if grounded then apply no force. the new OpenCharacterController
            // doesn't need a ground stick force. it would only make the character
            // slide on all uneven surfaces.
            return 0;
        }
        void RotateWithKeys()
        {

            horizontal2 = UnityEngine.Input.GetAxis("Horizontal2");
            transform.Rotate(Vector3.up * horizontal2 * pccm.rotationSpeed * Time.fixedDeltaTime);

        }



        void PlayLandingSound()
        {
            pccm.feetAudio.clip = pccm.landSound;
            pccm.feetAudio.Play();
            nextStep = stepCycle + .5f;
        }

        void PlayFootStepAudio()
        {
            if (!controller.isGrounded) return;

            // do we have any footstep sounds?
            if (pccm.footstepSounds.Length > 0)
            {
                // pick & play a random footstep sound from the array,
                // excluding sound at index 0

                pccm.feetAudio.PlayOneShot(pccm.feetAudio.clip);

                // move picked sound to index 0 so it's not picked next time

                pccm.footstepSounds[0] = pccm.feetAudio.clip;
            }
        }
        void ProgressStepCycle(Vector3 inputDir, float speed)
        {
            if (controller.velocity.sqrMagnitude > 0 && (inputDir.x != 0 || inputDir.y != 0))
            {
                stepCycle += (controller.velocity.magnitude + (speed * pccm.runStepLength)) * Time.fixedDeltaTime;
            }

            if (stepCycle > nextStep)
            {
                nextStep = stepCycle + pccm.runStepInterval;
                PlayFootStepAudio();
            }
        }

        float GetJumpLeg()
        {
            // always left leg for others. saves Cmd+SyncVar bandwidth and no one will notice.
            return isLocalPlayer ? jumpLeg : 1;
        }


        static float AnimationDeltaUnclamped(Vector3 lastForward, Vector3 currentForward)
        {
            Quaternion rotationDelta = Quaternion.FromToRotation(lastForward, currentForward);
            float turnAngle = rotationDelta.eulerAngles.y;
            return turnAngle >= 180 ? turnAngle - 360 : turnAngle;
        }
        /// <summary>
        ///  //CAMERAS////
        /// 
        /// </summary>
        /// 
        public void UpdateCamera()
        {
            if (!isLocalPlayer) return;

            // send only each 'sendinterval', otherwise we send at whatever
            // the player's tick rate is, which is like DDOS
            // (SendInterval doesn't seem to apply to Cmd, so we have to do
            //  it manually)
            if (Time.time - lastClientSendTime >= syncInterval)
            {
                // sync direction if changed
                // NOTE: look direction isn't needed _yet_, but it might be later.
                //       e.g. for free aiming weapons.
                if (Vector3.Distance(lookDirectionFar, syncedLookDirectionFar) > Mathf.Epsilon)
                    CmdSetLookDirection(lookDirectionFar); //, lookDirectionRaycasted);

                lastClientSendTime = Time.time;
            }

            // flag to check if cursor locking is necessary
            bool rotatingWithMouse = false;

            // only while alive and while right mouse down
            if (health.current > 0)
            {

                // calculate horizontal and vertical rotation steps
                float xExtra = UnityEngine.Input.GetAxis("Mouse X") * XSensitivity;
                float yExtra = UnityEngine.Input.GetAxis("Mouse Y") * YSensitivity;

                // calculate drag distance
                // we need this to not start free look immediately, only after a
                // little drag so it doesn't interfere with regular left clicks
                float dragDistance = 0;
                if (UnityEngine.Input.GetMouseButton(mouseFreeLookButton) && !Utils.IsCursorOverUserInterface() && UIDragAndDropable.currentlyDragged == null)
                {
                    if (!freeLookDragStarted)
                    {
                        freeLookDragStarted = true;
                        freeLookDragStart = UnityEngine.Input.mousePosition;
                    }
                    dragDistance = Vector2.Distance(freeLookDragStart, UnityEngine.Input.mousePosition);
                }
                else freeLookDragStarted = false;


                // use mouse to rotate character
                // (no free look in first person)
                // (not while drag and dropping items either)
                // (not while dragging UI windows. otherwise freelook would start
                //  when dragging a window so quickly that the cursor leaves the
                //  window for one frame)
                // (only while holding down free look button AND NOT the other one)
                // (only after dragging a minimum distance OR if cursor locked)
                //    => otherwise cursor lock resets cursor to (0,0), which would
                //       set drag distance to 0 if we started near 0. in other words
                //       it would constantly reset dragging if we started dragging
                //       near the center.
                //  holding down both buttons is used to run forward + rotation when
                //  running forward. otherwise we can't rotate the character while
                //  running forward with both mouse buttons held down)
                //Debug.LogWarning("freelookbutton: " + Input.GetMouseButton(mouseFreeLookButton));
                int notFreeLookButton = mouseFreeLookButton == 0 ? 1 : 0;


                if (UnityEngine.Input.GetMouseButton(mouseFreeLookButton) && !UnityEngine.Input.GetMouseButton(notFreeLookButton) && (dragDistance >= freeLookDragThreshold || Cursor.lockState == CursorLockMode.Locked) && !Utils.IsCursorOverUserInterface() &&
                                                                                                                                                            UIDragAndDropable.currentlyDragged == null && UIWindow.currentlyDragged == null && distance > 0)
                {
                    // we are rotating with a mouse
                    rotatingWithMouse = true;

                    // set to freelook parent already?
                    if (camera.transform.parent != freeLookParent)
                        InitializeFreeLook();

                    // rotate freelooktarget for horizontal, rotate camera for vertical
                    freeLookParent.Rotate(new Vector3(0, xExtra, 0));
                    camera.transform.Rotate(new Vector3(-yExtra, 0, 0));
                }
                // not free looking
                else
                {
                    // ONLY switch back to forced look when RMB rotation starts
                    if (UnityEngine.Input.GetMouseButton(mouseRotateButton) &&
                        !Utils.IsCursorOverUserInterface())
                    {
                        rotatingWithMouse = true;

                        if (camera.transform.parent != transform)
                            InitializeForcedLook();

                        transform.Rotate(new Vector3(0, xExtra, 0));
                        camera.transform.Rotate(new Vector3(-yExtra, 0, 0));
                    }
                }


            }

            // lock cursor, or free cursor in any case
            if (mouseRotationLocksCursor)
            {
                // are we rotating with the mouse?
                if (rotatingWithMouse)
                {
                    // if the mouse rotation just starts and the mouse moved at
                    // least a little bit, then lock it
                    // (don't lock if we just clicked on a monster to loot it)
                    // (don't check cursorMoved while locked, only when started.
                    //  otherwise it would show again if we hold still while dragging)
                    if (Cursor.lockState == CursorLockMode.None)
                        Cursor.lockState = CursorLockMode.Locked;
                }
                // otherwise unlock in any case
                else Cursor.lockState = CursorLockMode.None;
            }
        }



        Vector3 originalCameraPosition;

        [SyncVar, HideInInspector] public Vector3 syncedLookDirectionFar;

        public Vector3 lookDirectionFar
        {
            get
            {
                return isLocalPlayer ? camera.transform.forward : syncedLookDirectionFar;
            }
        }

        // the far position, directionFar projected into nirvana
        public Vector3 lookPositionFar
        {
            get
            {
                Vector3 position = isLocalPlayer ? camera.transform.position : headPosition;
                return position + lookDirectionFar * 9999f;
            }
        }

        // the raycasted position is needed for lookDirectionRaycasted calculation
        // and for firing, so we might as well reuse it here
        public Vector3 lookPositionRaycasted
        {
            get
            {
                if (isLocalPlayer)
                {
                    // raycast based on position and direction, project into nirvana if nothing hit
                    // (not * infinity because might overflow depending on position)
                    // -> without self to ignore own body parts etc.
                    return Utils.RaycastWithout(camera.transform.position, camera.transform.forward, out RaycastHit hit, Mathf.Infinity, gameObject, raycastLayers)
                        ? hit.point
                        : lookPositionFar;
                }
                else
                {
                    // the only person to need the raycast direction is the local player (right now).
                    // we use the far direction for other player's animations and we pass a the
                    // raycast direction to the server when using items. there should be no reason to
                    // sync those 12 extra bytes over the network, so let's just show an error here
                    // => can still use the below code if necessary some day
                    //return Utils.RaycastWithout(firstPersonParent.position, syncedLookDirectionRaycasted, out hit, Mathf.Infinity, gameObject, raycastLayers)
                    //       ? hit.point
                    //       : lookPositionFar;
                    Debug.LogError("PlayerLook.lookPositionRaycasted isn't synced so you can only call it on the local player right now.\n" + Environment.StackTrace);
                    return Vector3.zero;
                }
            }
        }

        [Command]
        void CmdSetLookDirection(Vector3 lookDirectionFar)//, Vector3 directionRaycasted)
        {
            //syncedLookDirectionFar = directionFar;
            //syncedLookDirectionRaycasted = directionRaycasted; <- not needed atm, see syncPositionRaycasted comment
            syncedLookDirectionFar = lookDirectionFar;
        }
        public bool IsFreeLooking()
        {
            if (!isLocalPlayer) return false;

            return camera != null && // camera isn't initialized while loading players in charselection
                   camera.transform.parent == freeLookParent;
        }

        public void InitializeFreeLook()
        {
            camera.transform.SetParent(freeLookParent, false);
            freeLookParent.localRotation = Quaternion.identity; // initial rotation := where we look at right now
        }

        public void InitializeForcedLook()
        {
            camera.transform.SetParent(transform, false);
        }


        // Update camera position after everything else was updated







        /// <summary>
        /// ENCHANTS
        /// </summary>
        /// <param name="enchantType"></param>
        /// <returns></returns>
        /// 
        // ✅ NEW: Apply enchants after UMA finishes initial build
        public IEnumerator ApplyEnchantsAfterInitialLoad()
        {
            // ✅ Wait for UMA to fully build first
            yield return new WaitForSeconds(1f);

            int maxWait = 100;
            int waited = 0;

            while (waited < maxWait)
            {
                Transform mainHand = FindInChildren(transform, "mainhand");
                Transform offHand = FindInChildren(transform, "offhand");

                if (mainHand != null && offHand != null)
                {
                    // ✅ Also verify weapon meshes/EffectTargets exist
                    Transform mainMesh = GetWeaponMesh(mainHand);
                    Transform offMesh = GetWeaponMesh(offHand);

                    // At least one weapon must be fully ready
                    if (mainMesh != null || offMesh != null)
                    {
                        Debug.Log("✅ Hands AND weapon meshes found, applying enchants");
                        ApplyWeaponEnchantVisuals();

                        // Apply enchants to sheaths
                        yield return new WaitForEndOfFrame();
                        StartCoroutine(DelayedApplyEnchantsToAllWeapons());
                        yield break;
                    }
                }

                waited++;
                yield return new WaitForSeconds(0.05f);
            }

            Debug.LogWarning("⚠️ Hands/meshes not found after waiting, skipping enchants");
        }

        private IEnumerator DelayedApplyEnchantsToAllWeapons()
        {
            yield return new WaitForEndOfFrame();

            ApplyWeaponEnchantVisuals();

            // Apply enchants to sheathed weapons only
            ApplyEnchantToSheath("mainhand", twohandmainhandsheath.transform);
            ApplyEnchantToSheath("mainhand", onehandmainhandsheath.transform);
            ApplyEnchantToSheath("offhand", twohandoffhandsheath.transform);
            ApplyEnchantToSheath("offhand", onehandoffhandsheath.transform);
            ApplyEnchantToSheath("mainhand", staffsheath.transform);
            ApplyEnchantToSheath("offhand", shieldsheath.transform);
        }

        private void ApplyEnchantToSheath(string handType, Transform sheathTransform)
        {
            if (sheathTransform == null) return;

            int slotIndex = handType == "mainhand" ? 22 : 23;
            if (slotIndex >= pe.slots.Count) return;

            ItemSlot slot = pe.slots[slotIndex];
            if (slot.amount == 0 || !(slot.item.data is WeaponItem)) return;

            Transform weaponMesh = GetWeaponMesh(sheathTransform);
            if (weaponMesh == null) return;

            RemoveOldEnchants(weaponMesh);

            if (slot.item.enchant == WeaponEnchantEffect.EnchantType.NONE) return;

            GameObject effectGO = new GameObject($"Enchant_{slot.item.enchant}");
            effectGO.transform.SetParent(weaponMesh, false);
            effectGO.transform.localPosition = Vector3.zero;
            effectGO.transform.localRotation = Quaternion.identity;

            WeaponEnchantEffect effect = effectGO.AddComponent<WeaponEnchantEffect>();
            effect.enchantType = slot.item.enchant;
            effect.effectPrefab = GetEnchantEffectPrefab(slot.item.enchant);
            effect.ApplyToSlot(slot, weaponMesh);
        }

        /// <summary>
        /// Apply enchants to mainhand and offhand weapons already in the player's equipment
        /// </summary>
        public void ApplyWeaponEnchantVisuals()
        {
            ApplyEnchantForSlot(22, "mainhand");
            ApplyEnchantForSlot(23, "offhand");
        }

        private void ApplyEnchantForSlot(int slotIndex, string handName)
        {
            Debug.Log($"🔍 ApplyEnchantForSlot called: slot={slotIndex}, hand={handName}, pe={pe != null}");

            if (slotIndex >= pe?.slots.Count)
            {
                Debug.LogWarning($"❌ Slot {slotIndex} out of range or pe is null!");
                return;
            }

            ItemSlot slot = pe.slots[slotIndex];
            Debug.Log($"🔍 Slot contents: amount={slot.amount}, isWeapon={slot.item.data is WeaponItem}, enchant={slot.item.enchant}");

            if (slot.amount == 0 || !(slot.item.data is WeaponItem)) return;

            WeaponEnchantEffect.EnchantType enchant = slot.item.enchant;
            if (enchant == WeaponEnchantEffect.EnchantType.NONE) return;

            Debug.Log($"✅ Starting enchant retry for {enchant}");
            StartCoroutine(ApplyEnchantWithRetry(slotIndex, handName, enchant));
        }

        private IEnumerator ApplyEnchantWithRetry(int slotIndex, string handName, WeaponEnchantEffect.EnchantType enchant)
        {
            int maxFrames = 60; // ~1 second
            int frameCount = 0;
            Transform hand = null;
            Transform weaponMesh = null;

            while (frameCount < maxFrames)
            {
                hand = FindInChildren(transform, handName);
                if (hand != null)
                    weaponMesh = GetWeaponMesh(hand);

                if (weaponMesh != null)
                    break;

                frameCount++;
                yield return null;
            }

            if (weaponMesh == null)
            {
                Debug.LogWarning($"Failed to find weapon mesh for slot {slotIndex} ({handName}) after {maxFrames} frames.");
                yield break;
            }

            Debug.Log($"🔍 Applying enchant to slot {slotIndex} ({handName}): {enchant}");

            RemoveOldEnchants(weaponMesh);

            GameObject effectGO = new GameObject($"Enchant_{enchant}");
            effectGO.transform.SetParent(weaponMesh, false);
            effectGO.transform.localPosition = Vector3.zero;
            effectGO.transform.localRotation = Quaternion.identity;

            WeaponEnchantEffect effect = effectGO.AddComponent<WeaponEnchantEffect>();
            effect.enchantType = enchant;
            effect.effectPrefab = GetEnchantEffectPrefab(enchant);
            effect.ApplyToSlot(pe.slots[slotIndex], weaponMesh);

            // ✅ Force all particle systems to play immediately
            foreach (ParticleSystem ps in effect.GetComponentsInChildren<ParticleSystem>(true))
                ps.Play(true);

        }



        /// <summary>
        /// Remove all previous enchant effects from a weapon mesh
        /// </summary>
        private void RemoveOldEnchants(Transform weaponMesh)
        {
            if (weaponMesh == null) return;

            foreach (WeaponEnchantEffect effect in weaponMesh.GetComponentsInChildren<WeaponEnchantEffect>())
                Destroy(effect.gameObject);
        }


        // Add this helper method

        // Add this coroutine
        private IEnumerator DelayedApplyEnchants()
        {
            yield return new WaitForEndOfFrame();
            ApplyWeaponEnchantVisuals();
        }
        void OnDragAndDrop_InventorySlot_NpcEnchantSlot(int[] slotIndices)
        {
            ItemSlot slot = inventory.slots[slotIndices[0]];

            // Only allow weapons
            if (slot.amount > 0 && slot.item.data is WeaponItem)
            {
                UINpcEnchantDialogue.singleton.inventoryIndex = slotIndices[0];
                UINpcEnchantDialogue.singleton.selectedEnchantIndex = -1;
            }
        }
        void OnDragAndClear_NpcEnchantSlot(int slotIndex)
        {
            UINpcEnchantDialogue.singleton.inventoryIndex = -1;
        }
        private GameObject GetEnchantEffectPrefab(WeaponEnchantEffect.EnchantType enchantType)
        {
            return enchantType switch
            {
                WeaponEnchantEffect.EnchantType.Fire => fireEnchantPrefab,
                WeaponEnchantEffect.EnchantType.Ice => iceEnchantPrefab,
                WeaponEnchantEffect.EnchantType.Holy => holyEnchantPrefab,
                WeaponEnchantEffect.EnchantType.Poison => poisonEnchantPrefab,
                WeaponEnchantEffect.EnchantType.Blood => bloodEnchantPrefab,
                _ => null
            };
        }

        // Equipment change handler
        [Command]
        public void CmdApplyEnchant(int inventoryIndex, WeaponEnchantEffect.EnchantType enchantType)
        {
            if (inventoryIndex < 0 || inventoryIndex >= player.inventory.slots.Count)
                return;

            ItemSlot slot = player.inventory.slots[inventoryIndex];
            if (slot.amount == 0 || !(slot.item.data is WeaponItem))
                return;

            const long cost = 100;
            if (player.gold < cost)
                return;

            player.gold -= cost;

            // ✅ Update the existing item in-place
            slot.item.enchant = enchantType;
            slot.item.summonedLevel = (int)enchantType;

            // ✅ Trigger SyncList update by reassigning the slot (Mirror needs this)
            player.inventory.slots[inventoryIndex] = slot;

            // ✅ Save inventory — no new item is created
            Database.singleton.SaveInventory(player.inventory);
        }
        [Server]
        IEnumerator ApplyEnchantsAfterServerLoad()
        {
            yield return null; // wait for SyncList to populate

            PlayerEquipment pe = (PlayerEquipment)player.equipment;

            for (int i = 0; i < pe.slots.Count; ++i)
            {
                ItemSlot slot = pe.slots[i];
                if (slot.amount == 0 || slot.item.data == null)
                    continue;

                // Get the saved enchant
                WeaponEnchantEffect.EnchantType enchant = Database.singleton.GetCostumeEnchant(
                    player.name, i, slot.item.hash, slot.amount);

                if (enchant == WeaponEnchantEffect.EnchantType.NONE)
                    continue;

                // ✅ Update existing item in-place
                slot.item.enchant = enchant;
                slot.item.summonedLevel = (int)enchant;

                // ✅ Trigger SyncList update
                pe.slots[i] = slot;

                Debug.Log($"🔹 Applied saved enchant on slot {i}: {enchant}");
            }

            yield return null;
        }






        public static WeaponEnchantEffect.EnchantType GetEnchant(Item item)
        {
            return (WeaponEnchantEffect.EnchantType)Mathf.Clamp(
                item.summonedLevel,
                0,
                System.Enum.GetValues(typeof(WeaponEnchantEffect.EnchantType)).Length - 1
            );
        }






        public IEnumerator WaitForHandsThenApplyEnchants()
        {
            Transform mainHand = null;
            Transform offHand = null;
            int maxFrames = 300; // ~5 seconds
            int frameCount = 0;

            while ((mainHand == null || offHand == null) && frameCount < maxFrames)
            {
                mainHand = FindInChildren(transform, "mainhand");
                offHand = FindInChildren(transform, "offhand");
                frameCount++;
                yield return null;
            }

            if (mainHand == null || offHand == null)
            {
                Debug.LogWarning("Hands not ready after 5 seconds, skipping enchants.");
                yield break;
            }

            Debug.Log("Hands ready, waiting for weapon meshes...");

            // ✅ Wait until weapon meshes exist
            Transform mainMesh = null;
            Transform offMesh = null;
            frameCount = 0;

            while ((mainMesh == null || offMesh == null) && frameCount < maxFrames)
            {
                mainMesh = GetWeaponMesh(mainHand);
                offMesh = GetWeaponMesh(offHand);
                frameCount++;
                yield return null;
            }

            if (mainMesh == null || offMesh == null)
            {
                Debug.LogWarning("Weapon meshes not ready after 5 seconds, skipping enchants.");
                yield break;
            }

            Debug.Log("Weapon meshes ready, applying enchants...");

            // Apply enchants now — particle effects will definitely attach
            ApplyWeaponEnchantVisuals();
        }




        // Find child transform by name (case-insensitive)
        public Transform FindInChildren(Transform parent, string name)
        {
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLower().Contains(name.ToLower()))
                    return t;

            return null;
        }

        // Find weapon mesh (CostumeModel or MeshFilter child)
        private Transform GetWeaponMesh(Transform hand)
        {
            //Debug.Log($"🔍 GetWeaponMesh searching under: {hand.name}");

            // First, look for existing EffectTarget anywhere in hierarchy
            Transform existingTarget = hand.Find("EffectTarget");
            if (existingTarget == null)
            {
                foreach (Transform t in hand.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "EffectTarget")
                    {
                        Debug.Log($"  ✅ Found existing EffectTarget at {t.name}");
                        return t;
                    }
                }
            }
            else
            {
                Debug.Log($"  ✅ Found EffectTarget directly under {hand.name}");
                return existingTarget;
            }

            // If no EffectTarget, find the weapon model (first child with MeshFilter or named model)
            Transform weaponModel = null;

            foreach (Transform t in hand.GetComponentsInChildren<Transform>(true))
            {
                //Debug.Log($"  - Checking child: {t.name}");

                // Skip the hand itself
                if (t == hand) continue;

                // Look for CostumeModel or anything with "mesh" in name
                if (t.name.ToLower().Contains("costume") || t.name.ToLower().Contains("mesh"))
                {
                    weaponModel = t;
                    Debug.Log($"  ✅ Found weapon model by name: {t.name}");
                    break;
                }

                // Or find first child with a MeshFilter
                if (weaponModel == null && t.GetComponent<MeshFilter>() != null)
                {
                    weaponModel = t;
                    Debug.Log($"  ✅ Found weapon model with MeshFilter: {t.name}");
                    break;
                }
            }

            // If we found a weapon model, create EffectTarget under it
            if (weaponModel != null)
            {
                GameObject newTarget = new GameObject("EffectTarget");
                newTarget.transform.SetParent(weaponModel, false);
                newTarget.transform.localPosition = Vector3.zero;
                newTarget.transform.localRotation = Quaternion.identity;
                newTarget.transform.localScale = Vector3.one;
                Debug.Log($"  ✅ Created new EffectTarget under {weaponModel.name}");
                return newTarget.transform;
            }

            Debug.LogWarning($"⚠️ No weapon model found under {hand.name}");
            return null;
        }
        private Transform GetWeaponMeshWithRetry(Transform hand, int maxFrames = 50)
        {
            for (int i = 0; i < maxFrames; i++)
            {
                Transform mesh = GetWeaponMesh(hand);
                if (mesh != null)
                    return mesh;
                // Wait a frame
                System.Threading.Thread.Sleep(16); // ~1 frame at 60fps
            }
            return null;
        }


        private bool HasValidMeshInHierarchy(Transform root)
        {
            // Check root
            MeshFilter mf = root.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
                return true;

            // Check children
            foreach (Transform child in root)
            {
                MeshFilter childMf = child.GetComponent<MeshFilter>();
                if (childMf != null && childMf.sharedMesh != null)
                    return true;
            }

            return false;
        }

        // Remove all old enchant effects

        // Create a new WeaponEnchantEffect on a weapon mesh




        // Clean up all enchant effects on both hands














        public interface IToolTipProvider
        {
            string ToolTip(int skillLevel, bool showRequirements = false);
        }

        public string ToolTip(int skillLevel, bool showRequirements = false)
        {
            StringBuilder tip = new StringBuilder();
            tip.Replace("{DAMAGE}", damage.Get(skillLevel).ToString());
            tip.Replace("{STUNCHANCE}", stunChance.Get(skillLevel).ToString());
            tip.Replace("{STUNTIME}", stunTime.Get(skillLevel).ToString());
            return tip.ToString();
        }










        //SKILLS////////////////////////////////////////////////////////////////


        ///charge attack
        [ClientRpc]
        public void RpcChargeAttack(uint targetNetId)
        {
            Entity target = null;
            if (NetworkClient.spawned.TryGetValue(targetNetId, out NetworkIdentity netId))
            {
                target = netId.GetComponent<Entity>();
            }
            if (target == null)
            {
                Debug.LogWarning("[RpcChargeAttack] Target not found on client.");
                return;
            }
            Player player = GetComponent<Player>();
            if (player == null) return;

            // ✅ Set immediately — don't wait for the coroutine
            charging = true;
            ClearAllStances();

            chargeattackfromscratch chargeSkill = null;
            foreach (var skill in player.skills.skills)
            {
                if (skill.data is chargeattackfromscratch cs)
                {
                    chargeSkill = cs;
                    break;
                }
            }
            if (chargeSkill != null)
            {
                StartCoroutine(chargeSkill.ChargeToTarget(player, target));
            }
            else
            {
                Debug.LogWarning("[RpcChargeAttack] chargeattackfromscratch skill not found on player.");
            }
        }











        //SELECTION
        //###################################################################################################################################################################




        //###################################################################################################################################################################

        //ARENA stuff

        // copy party to all members & save in dictionary

        //[Header("Components")]

        //public int instanceId;
        //static int nextPartyId = 1;
        //static Dictionary<int, SoloParty> parties = new Dictionary<int, SoloParty>();


        // Updated teleport code using your existing UILoadingScreen

        [Command]
        public void CmdPortPlayerToRaceStart()
        {
            Player player = GetComponent<Player>();
            if (player == null) return;

            NetworkManagerMMO manager = (NetworkManagerMMO)NetworkManager.singleton;
            if (manager == null) return;

            // Get race-specific start position
            Transform spawnPoint = GetRaceStartPosition(player.className);
            if (spawnPoint == null)
            {
                Debug.LogWarning($"No race-specific spawn found for {player.className}, using default");
                spawnPoint = manager.GetStartPositionFor(player.className);
            }

            if (spawnPoint != null)
            {
                // ✅ FIX: Get player's race BEFORE teleporting
                string playerRace = GetPlayerRaceFromClassName(player.className);

                // Start the loading process on the server
                StartCoroutine(TeleportWithLoadingScreen(player, spawnPoint, playerRace));
            }
        }
        private IEnumerator TeleportWithLoadingScreen(Player player, Transform destination, string playerRace)
        {
            Debug.Log($"[Teleport] Starting teleport with loading screen for {player.name}, race: {playerRace}");

            // ✅ FIX: Show loading screen with race-specific theme
            player.GetComponent<PlayerAdditiveSceneController>()?.RpcShowLoadingScreenWithRace(playerRace);

            yield return new WaitForSeconds(0.2f); // Give UI time to show

            // Step 2: Get all additive scenes at destination
            AdditiveSceneManager sceneManager = AdditiveSceneManager.singleton;
            if (sceneManager == null)
            {
                Debug.LogError("[Teleport] No AdditiveSceneManager found!");
                player.GetComponent<PlayerAdditiveSceneController>()?.RpcHideLoadingScreen();
                yield break;
            }

            Vector3 destinationPos = destination.position;
            List<string> scenesAtDestination = sceneManager.getAllSceneNamesAtPosition(destinationPos);

            Debug.Log($"[Teleport] Need to load {scenesAtDestination.Count} scenes at destination");

            // Step 3: Update progress - Starting
            player.GetComponent<PlayerAdditiveSceneController>()?.RpcUpdateLoadingProgress(0.1f);

            // Step 4: Load all additive scenes at destination
            int sceneIndex = 0;
            foreach (string sceneName in scenesAtDestination)
            {
                sceneIndex++;
                float loadProgress = 0.1f + (0.3f * sceneIndex / scenesAtDestination.Count);
                player.GetComponent<PlayerAdditiveSceneController>()?.RpcUpdateLoadingProgress(loadProgress);

                if (!sceneManager.getSceneLoaded(sceneName))
                {
                    Debug.Log($"[Teleport] Loading scene: {sceneName}");
                    sceneManager.LoadAdditiveSceneAsync(sceneName, player);
                }
                else
                {
                    Debug.Log($"[Teleport] Scene already loaded: {sceneName}");
                    // Still need to send client messages
                    SceneMessage message = new SceneMessage { sceneName = sceneName, sceneOperation = SceneOperation.LoadAdditive };
                    player.netIdentity.connectionToClient.Send(message);
                    player.GetComponent<PlayerAdditiveSceneController>().RpcClientLoadAdditiveScene(sceneName);
                }

                yield return new WaitForSeconds(0.1f);
            }

            // Step 5: Update progress - Waiting for scenes
            player.GetComponent<PlayerAdditiveSceneController>()?.RpcUpdateLoadingProgress(0.4f);

            // Step 6: Wait for ALL scenes to be fully initialized
            float maxWaitTime = 15f;
            float waitStartTime = Time.time;
            bool allScenesReady = false;
            int lastReadyCount = 0;

            while (!allScenesReady && (Time.time - waitStartTime) < maxWaitTime)
            {
                allScenesReady = true;
                int readyCount = 0;

                foreach (string sceneName in scenesAtDestination)
                {
                    if (sceneManager.IsSceneFullyInitialized(sceneName))
                    {
                        readyCount++;
                    }
                    else
                    {
                        allScenesReady = false;
                    }
                }

                // Update progress (40% to 80%)
                if (scenesAtDestination.Count > 0)
                {
                    float sceneProgress = (float)readyCount / scenesAtDestination.Count;
                    float progress = 0.4f + (sceneProgress * 0.4f);

                    if (readyCount != lastReadyCount)
                    {
                        player.GetComponent<PlayerAdditiveSceneController>()?.RpcUpdateLoadingProgress(progress);
                        lastReadyCount = readyCount;
                    }
                }

                if (!allScenesReady)
                {
                    yield return new WaitForSeconds(0.1f);
                }
            }

            if (!allScenesReady)
            {
                Debug.LogWarning($"[Teleport] Timeout waiting for scenes to initialize after {maxWaitTime}s");
            }
            else
            {
                Debug.Log($"[Teleport] All scenes ready, took {Time.time - waitStartTime:F2}s");
            }

            // Step 7: Update progress - Physics
            player.GetComponent<PlayerAdditiveSceneController>()?.RpcUpdateLoadingProgress(0.8f);

            // Step 8: Additional safety wait for physics
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            // Step 9: Update progress - Teleporting
            player.GetComponent<PlayerAdditiveSceneController>()?.RpcUpdateLoadingProgress(0.9f);

            // Step 10: Now it's safe to teleport the player
            Debug.Log($"[Teleport] Teleporting player to {destinationPos}");
            player.movement.Warp(destinationPos);

            // Restore health if respawning from death
            if (player.health.current == 0)
            {
                player.health.current = player.health.max;
                player.mana.current = player.mana.max;
            }

            // Step 11: Update progress - Complete
            player.GetComponent<PlayerAdditiveSceneController>()?.RpcUpdateLoadingProgress(1.0f);

            // Step 12: Wait a moment for player to settle
            yield return new WaitForSeconds(0.5f);

            // Step 13: Hide loading screen on client
            player.GetComponent<PlayerAdditiveSceneController>()?.RpcFinishLoadingScreen();

            Debug.Log($"[Teleport] Teleport complete for {player.name}");
        }
        [Command(requiresAuthority = false)]
        public void CmdPartySetup()
        {
            Debug.Log("CmdPartySetup called");

            // ===== NULL CHECK: ArenaManager =====
            if (ArenaManager.singleton == null)
            {
                Debug.LogError("CmdPartySetup: ArenaManager.singleton is null!");
                return;
            }

            // ===== NULL CHECK: instanceTemplate =====
            Instance instanceTemplate = ArenaManager.singleton.GetInstanceTemplate(ArenaManager.singleton.instanceId);
            if (instanceTemplate == null)
            {
                Debug.LogError("CmdPartySetup: instanceTemplate is null!");
                return;
            }

            Debug.Log("instanceTemplate = " + instanceTemplate);

            // ===== NULL CHECK: playersInParty =====
            Player[] playersInParty = PartySystem.GetPlayersInParty(partyId);
            if (playersInParty == null)
            {
                Debug.LogError("CmdPartySetup: playersInParty is null!");
                return;
            }

            Debug.Log("Number of players in party: " + playersInParty.Length);

            foreach (Player player in playersInParty)
            {
                if (player == null)
                {
                    Debug.LogWarning("CmdPartySetup: Skipping null player in party");
                    continue;
                }

                Debug.Log("player name = " + player.name);
                Debug.Log("player isServer: " + player.isServer + " hasAuthority: " + player.isOwned + " isClient: " + player.isClient + " isLocalPlayer: " + player.isLocalPlayer);

                // only call this for server and for local player
                if (player.isServer || player.isLocalPlayer)
                {
                    Debug.Log("player is server or local player");

                    // required level?
                    Debug.Log($"Checking level for {player.name}: {player.level.current} >= {instanceTemplate.requiredLevel}");
                    if (player.level.current >= instanceTemplate.requiredLevel)
                    {
                        Debug.Log("player met level requirement");

                        // ===== NULL CHECK: player.party =====
                        if (player.party == null)
                        {
                            Debug.LogError($"CmdPartySetup: {player.name}'s party component is null!");
                            continue;
                        }

                        // can only enter with a party
                        if (player.party.InParty() || ArenaManager.singleton.allowSolo)
                        {
                            Debug.Log("player is in a party");

                            // is there an instance for the player's party yet?
                            if (instanceTemplate.instances.TryGetValue(partyId, out Instance existingInstance))
                            {
                                // teleport player to instance entry WITH LOADING SCREEN
                                if (player.isServer)
                                {
                                    InstanceId instanceid = existingInstance.GetComponent<InstanceId>();
                                    if (instanceid == null)
                                    {
                                        Debug.LogError("CmdPartySetup: InstanceId component missing on existing instance!");
                                        continue;
                                    }

                                    Debug.Log("player has authority!!");
                                    Vector3 entry1Pos = instanceid.entry1?.position ?? Vector3.zero;
                                    Vector3 entry2Pos = instanceid.entry2?.position ?? Vector3.zero;

                                    int playerIndex = Array.IndexOf(playersInParty, player);
                                    Vector3 targetPos = (playerIndex % 2 == 0) ? entry2Pos : entry1Pos;

                                    // ===== NULL CHECK: player.movement =====
                                    if (player.movement == null)
                                    {
                                        Debug.LogError($"CmdPartySetup: {player.name}'s movement component is null!");
                                        continue;
                                    }

                                    // ✅ Use loading screen for teleport
                                    StartCoroutine(TeleportToInstanceWithLoadingScreen(player, targetPos, existingInstance.name));
                                }
                            }
                            // otherwise create a new one
                            else
                            {
                                Instance instance = Instance.CreateInstance(instanceTemplate, player.party.party.partyId);
                                Debug.Log("creating instance");

                                if (instance == null)
                                {
                                    Debug.LogError("CmdPartySetup: CreateInstance returned null!");
                                    if (player.isServer)
                                        player.chat.TargetMsgInfo("Failed to create instance. Please try again later.");
                                    continue;
                                }

                                if (NetworkServer.active)
                                    NetworkServer.Spawn(instance.gameObject);

                                Debug.Log("instance is not null");
                                Debug.Log("player isServer: " + player.isServer + " hasAuthority: " + player.isOwned + " isClient: " + player.isClient + " isLocalPlayer: " + player.isLocalPlayer + " isowned" + player.isOwned);

                                if (player.isServer)
                                {
                                    InstanceId instanceid = instance.GetComponent<InstanceId>();
                                    if (instanceid == null)
                                    {
                                        Debug.LogError("CmdPartySetup: InstanceId component missing on new instance!");
                                        continue;
                                    }

                                    Debug.Log("has authority");
                                    Vector3 entry1Pos = instanceid.entry1?.position ?? Vector3.zero;
                                    Vector3 entry2Pos = instanceid.entry2?.position ?? Vector3.zero;

                                    int playerIndex = Array.IndexOf(playersInParty, player);
                                    Vector3 targetPos = (playerIndex % 2 == 0) ? entry2Pos : entry1Pos;

                                    // ===== NULL CHECK: player.movement =====
                                    if (player.movement == null)
                                    {
                                        Debug.LogError($"CmdPartySetup: {player.name}'s movement component is null!");
                                        continue;
                                    }

                                    // ✅ Use loading screen for teleport
                                    StartCoroutine(TeleportToInstanceWithLoadingScreen(player, targetPos, instance.name));
                                }
                                else
                                {
                                    Debug.Log("player is not server!!");
                                }
                            }
                        }
                        else
                        {
                            Debug.LogWarning($"Player {player.name} is not in a party and solo is not allowed");
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"Player {player.name} doesn't meet level requirement");
                    }
                }
            }
        }

        // ✅ NEW: Teleport to instance (arena/dungeon) with loading screen
        private IEnumerator TeleportToInstanceWithLoadingScreen(Player player, Vector3 targetPos, string instanceName)
        {
            Debug.Log($"[TeleportToInstance] Starting teleport to {instanceName} for {player.name}");

            // ✅ Get player's race
            string playerRace = GetPlayerRaceFromClassName(player.className);
            Debug.Log($"[TeleportToInstance] Player race: {playerRace}");

            // ✅ Show loading screen with race AND arena flag
            PlayerAdditiveSceneController sceneController = player.GetComponent<PlayerAdditiveSceneController>();
            if (sceneController != null)
            {
                sceneController.RpcShowLoadingScreenWithRace(playerRace);
                // Also set arena flag
                sceneController.RpcSetArenaFlag(true);
            }

            yield return new WaitForSeconds(0.2f); // Give UI time to show

            // Get additive scenes at destination
            AdditiveSceneManager sceneManager = AdditiveSceneManager.singleton;
            if (sceneManager != null)
            {
                List<string> scenesAtDestination = sceneManager.getAllSceneNamesAtPosition(targetPos);
                Debug.Log($"[TeleportToInstance] Found {scenesAtDestination.Count} scenes at destination");

                if (scenesAtDestination != null && scenesAtDestination.Count > 0)
                {
                    // Update progress - Starting
                    sceneController?.RpcUpdateLoadingProgress(0.1f);

                    // Load all scenes
                    int sceneIndex = 0;
                    foreach (string sceneName in scenesAtDestination)
                    {
                        sceneIndex++;
                        float loadProgress = 0.1f + (0.3f * sceneIndex / scenesAtDestination.Count);
                        sceneController?.RpcUpdateLoadingProgress(loadProgress);

                        if (!sceneManager.getSceneLoaded(sceneName))
                        {
                            Debug.Log($"[TeleportToInstance] Loading scene: {sceneName}");
                            sceneManager.LoadAdditiveSceneAsync(sceneName, player);
                        }
                        else
                        {
                            Debug.Log($"[TeleportToInstance] Scene already loaded: {sceneName}");
                            SceneMessage message = new SceneMessage { sceneName = sceneName, sceneOperation = SceneOperation.LoadAdditive };
                            player.netIdentity.connectionToClient.Send(message);
                            sceneController?.RpcClientLoadAdditiveScene(sceneName);
                        }

                        yield return new WaitForSeconds(0.1f);
                    }

                    // Wait for scenes to initialize
                    sceneController?.RpcUpdateLoadingProgress(0.4f);

                    float maxWaitTime = 15f;
                    float waitStartTime = Time.time;
                    bool allScenesReady = false;
                    int lastReadyCount = 0;

                    while (!allScenesReady && (Time.time - waitStartTime) < maxWaitTime)
                    {
                        allScenesReady = true;
                        int readyCount = 0;

                        foreach (string sceneName in scenesAtDestination)
                        {
                            if (sceneManager.IsSceneFullyInitialized(sceneName))
                            {
                                readyCount++;
                            }
                            else
                            {
                                allScenesReady = false;
                            }
                        }

                        // Update progress (40% to 80%)
                        if (scenesAtDestination.Count > 0)
                        {
                            float sceneProgress = (float)readyCount / scenesAtDestination.Count;
                            float progress = 0.4f + (sceneProgress * 0.4f);

                            if (readyCount != lastReadyCount)
                            {
                                sceneController?.RpcUpdateLoadingProgress(progress);
                                lastReadyCount = readyCount;
                            }
                        }

                        if (!allScenesReady)
                        {
                            yield return new WaitForSeconds(0.1f);
                        }
                    }

                    if (!allScenesReady)
                    {
                        Debug.LogWarning($"[TeleportToInstance] Timeout waiting for scenes");
                    }
                    else
                    {
                        Debug.Log($"[TeleportToInstance] All scenes ready");
                    }
                }
            }

            // Physics settle
            sceneController?.RpcUpdateLoadingProgress(0.8f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            // Teleport
            sceneController?.RpcUpdateLoadingProgress(0.9f);
            Debug.Log($"[TeleportToInstance] Teleporting player to {targetPos}");
            player.movement.Warp(targetPos);

            // Complete
            sceneController?.RpcUpdateLoadingProgress(1.0f);
            yield return new WaitForSeconds(0.5f);

            // Hide loading screen
            sceneController?.RpcFinishLoadingScreen();

            Debug.Log($"[TeleportToInstance] Teleport complete for {player.name}");
        }

        // Helper method to get race from className
        private string GetPlayerRaceFromClassName(string className)
        {
            if (string.IsNullOrEmpty(className))
                return "default";

            string classNameLower = className.ToLower();

            if (classNameLower.Contains("orc"))
                return "orc";
            else if (classNameLower.Contains("glad") || classNameLower.Contains("human"))
                return "human";

            return "default";
        }



        public Transform GetRaceStartPosition(string className)
        {
            if (string.IsNullOrEmpty(className))
                return null;

            string classNameLower = className.ToLower();
            Debug.Log($"GetRaceStartPosition called with className: '{className}' (lower: '{classNameLower}')"); // ADD THIS

            // Orcs
            if (classNameLower.Contains("orc"))
            {
                Debug.Log("Detected as ORC class"); // ADD THIS
                GameObject orcStartObj = GameObject.Find("Respawn & Spawn for Orcy");
                if (orcStartObj != null)
                {
                    Debug.Log("Found OrcStart spawn point");
                    return orcStartObj.transform;
                }
                GameObject[] orcSpawns = GameObject.FindGameObjectsWithTag("Respawn & Spawn for Orcy");
                if (orcSpawns.Length > 0)
                {
                    Debug.Log("Found OrcStart spawn point by tag");
                    return orcSpawns[0].transform;
                }
            }
            else
            {
                Debug.Log("Not an orc, checking human classes"); // ADD THIS
                                                                 // Human classes
                string[] humanClasses = { "gladiator", "ranger", "wizard", "brawler", "assassin", "accuser", "redeemer", "sentry" };
                foreach (string humanClass in humanClasses)
                {
                    if (classNameLower.Contains(humanClass))
                    {
                        Debug.Log($"Matched human class: {humanClass}"); // ADD THIS
                        GameObject humanStartObj = GameObject.Find("Respawn & Spawn for Human");
                        if (humanStartObj != null)
                        {
                            Debug.Log($"Found HumanStart spawn point for {humanClass}");
                            return humanStartObj.transform;
                        }
                        GameObject[] humanSpawns = GameObject.FindGameObjectsWithTag("Respawn & Spawn for Human");
                        if (humanSpawns.Length > 0)
                        {
                            Debug.Log($"Found HumanStart spawn point by tag for {humanClass}");
                            return humanSpawns[0].transform;
                        }
                        Debug.LogError($"Matched {humanClass} but couldn't find human spawn objects!"); // ADD THIS
                    }
                }
            }

            Debug.LogWarning($"No race-specific spawn found for class: {className}, RETURNING NULL");
            return null;
        }

        [Command(requiresAuthority = false)]
        public void CmdPortPlayerToStartZone()
        {
            // Ensure this logic runs only on the server
            if (!isServer) return;

            Player player = GetComponent<Player>();

            if (player != null)
            {
                Debug.Log("Server: Player is not null");

                // ✅ FIX: Get player's race
                string playerRace = GetPlayerRaceFromClassName(player.className);

                // ✅ FIX: Show loading screen with race
                player.GetComponent<PlayerAdditiveSceneController>()?.RpcShowLoadingScreenWithRace(playerRace);

                // Teleport player to start zone
                Vector3 exitPos = new Vector3(-10388.22f, 1.499349f, 8369.19f);

                // Assuming player.movement.Warp() is a method to change player position
                player.movement.Warp(exitPos);
                Debug.Log("Server: Player warped to start zone");

                // ✅ FIX: Hide loading screen after teleport
                StartCoroutine(HideLoadingScreenAfterDelay(player, 1.5f));
            }
            else
            {
                Debug.LogError("Server: Player instance is null");
            }
        }

        private IEnumerator HideLoadingScreenAfterDelay(Player player, float delay)
        {
            yield return new WaitForSeconds(delay);
            player.GetComponent<PlayerAdditiveSceneController>()?.RpcFinishLoadingScreen();
        }

        [Command(requiresAuthority = false)]
        public void CmdLobbyEnd()
        {
            if (partyId != 0)
            {
                // Dismiss the party
                PartySystem.DismissParty(partyId, "System");
                Debug.Log("Instance " + name + " destroyed because no members of party " + partyId + " are in it anymore.");
            }
            else
            {
                Debug.LogWarning("No party to dismiss.");
            }
        }

        [Command(requiresAuthority = false)]
        public void CmdLobbyCreator()
        {
            Player player = GetComponent<Player>();
            Debug.Log("Player assigned: " + player.name);
            if (player != null)
            {
                if (!player.party.InParty() && ArenaManager.singleton.allowSolo)
                    PartySystem.FormParty(player.name, player.name);
                partyId = player.party.party.partyId;
                Debug.Log($"partyId = {partyId}");
            }
        }

        [Command(requiresAuthority = false)]
        public void CmdLobbyJoiner()
        {
            if (player != null)
            {
                PartySystem.AddToParty(partyId, player.name);
            }
        }
        [Command(requiresAuthority = false)]
        public void CmdDungeonSetup(int instanceId)
        {

            //DEL
            if (!player.party.InParty() && ArenaManager.singleton.allowSolo)
                PartySystem.FormParty(player.name, player.name);
            ArenaManager.singleton.CmdSetSelectedArena(instanceId);
            Instance instanceTemplate = ArenaManager.singleton.GetInstanceTemplate(instanceId);
            // check party again, just to be sure.
            if (player.party.InParty())
            {
                // is there an instance for the player's party yet?
                if (instanceTemplate.instances.TryGetValue(player.party.party.partyId, out Instance existingInstance))
                {
                    // teleport player to instance entry
                    if (player.isServer) player.movement.Warp(existingInstance.entry.position);
                    Debug.Log("Teleporting " + player.name + " to existing instance=" + existingInstance.name + " with partyId=" + player.party.party.partyId);
                }
                // otherwise create a new one
                else
                {
                    Instance instance = Instance.CreateInstance(instanceTemplate, player.party.party.partyId);
                    if (Application.isEditor || Application.isBatchMode)
                    {
                        NetworkServer.Spawn(instance.gameObject);
                    }
                    if (instance != null)
                    {
                        // teleport player to instance entry
                        if (player.isServer) player.movement.Warp(instance.entry.position);
                        Debug.Log("Teleporting " + player.name + " to new instance=" + instance.name + " with partyId=" + player.party.party.partyId);
                    }
                    else if (player.isServer) player.chat.TargetMsgInfo("There are already too many " + instanceTemplate.name + " instances. Please try again later.");
                }
            }
        }


        // ✅ NEW: Proper exit teleport with scene loading
        private IEnumerator TeleportToExitWithLoadingScreen(Player player, Vector3 exitPos, string playerRace)
        {
            Debug.Log($"[TeleportToExit] Starting exit teleport for {player.name}, race: {playerRace}");

            // Show loading screen with race
            PlayerAdditiveSceneController sceneController = player.GetComponent<PlayerAdditiveSceneController>();
            sceneController?.RpcShowLoadingScreenWithRace(playerRace);

            yield return new WaitForSeconds(0.2f);

            // Get additive scenes at exit position
            AdditiveSceneManager sceneManager = AdditiveSceneManager.singleton;
            if (sceneManager != null)
            {
                List<string> scenesAtDestination = sceneManager.getAllSceneNamesAtPosition(exitPos);
                Debug.Log($"[TeleportToExit] Found {scenesAtDestination.Count} scenes at exit");

                if (scenesAtDestination != null && scenesAtDestination.Count > 0)
                {
                    sceneController?.RpcUpdateLoadingProgress(0.1f);

                    // Load all scenes
                    int sceneIndex = 0;
                    foreach (string sceneName in scenesAtDestination)
                    {
                        sceneIndex++;
                        float loadProgress = 0.1f + (0.3f * sceneIndex / scenesAtDestination.Count);
                        sceneController?.RpcUpdateLoadingProgress(loadProgress);

                        if (!sceneManager.getSceneLoaded(sceneName))
                        {
                            Debug.Log($"[TeleportToExit] Loading scene: {sceneName}");
                            sceneManager.LoadAdditiveSceneAsync(sceneName, player);
                        }
                        else
                        {
                            Debug.Log($"[TeleportToExit] Scene already loaded: {sceneName}");
                            SceneMessage message = new SceneMessage { sceneName = sceneName, sceneOperation = SceneOperation.LoadAdditive };
                            player.netIdentity.connectionToClient.Send(message);
                            sceneController?.RpcClientLoadAdditiveScene(sceneName);
                        }

                        yield return new WaitForSeconds(0.1f);
                    }

                    // Wait for scenes
                    sceneController?.RpcUpdateLoadingProgress(0.4f);

                    float maxWaitTime = 15f;
                    float waitStartTime = Time.time;
                    bool allScenesReady = false;
                    int lastReadyCount = 0;

                    while (!allScenesReady && (Time.time - waitStartTime) < maxWaitTime)
                    {
                        allScenesReady = true;
                        int readyCount = 0;

                        foreach (string sceneName in scenesAtDestination)
                        {
                            if (sceneManager.IsSceneFullyInitialized(sceneName))
                                readyCount++;
                            else
                                allScenesReady = false;
                        }

                        if (scenesAtDestination.Count > 0)
                        {
                            float sceneProgress = (float)readyCount / scenesAtDestination.Count;
                            float progress = 0.4f + (sceneProgress * 0.4f);

                            if (readyCount != lastReadyCount)
                            {
                                sceneController?.RpcUpdateLoadingProgress(progress);
                                lastReadyCount = readyCount;
                            }
                        }

                        if (!allScenesReady)
                            yield return new WaitForSeconds(0.1f);
                    }
                }
            }

            // Physics
            sceneController?.RpcUpdateLoadingProgress(0.8f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            // Teleport
            sceneController?.RpcUpdateLoadingProgress(0.9f);
            Debug.Log($"[TeleportToExit] Warping player to exit: {exitPos}");
            player.movement.Warp(exitPos);

            // Complete
            sceneController?.RpcUpdateLoadingProgress(1.0f);
            yield return new WaitForSeconds(0.5f);

            sceneController?.RpcFinishLoadingScreen();
            Debug.Log($"[TeleportToExit] Exit complete for {player.name}");
        }










        //###################################################################################################################################################################
        //AOE ATTACKS 


        public bool isMouseOverUI()
        {
            return EventSystem.current.IsPointerOverGameObject();
        }




        public void setTargetCursor()
        {
            Cursor.SetCursor(targetcursor, targetSpot, cursorMode);
            isTargeting = true;
        }

        public void setAttackCursor()
        {
            Cursor.SetCursor(attackCursor, attackSpot, cursorMode);
        }
        public void setLockpickTargetCursor()
        {
            Cursor.SetCursor(targetcursor, targetSpot, cursorMode);
            isTargeting = true;

        }
        [Command]
        public void CmdSetDefaultCursor()
        {
            Cursor.SetCursor(defaultCursor, defualtSpot, cursorMode);

            isTargeting = false;
            currentItemIndex = -1;
            skillIndex = -1;
            bs.activeAOEDecal.gameObject.SetActive(false);

        }
        [Server]
        public void setDefaultCursor()
        {
            Cursor.SetCursor(defaultCursor, defualtSpot, cursorMode);

            isTargeting = false;
            currentItemIndex = -1;
            skillIndex = -1;
            bs.activeAOEDecal.gameObject.SetActive(false);
        }
        [Command]
        public void CmdSetTargeting(bool value)
        {
            isTargeting = value;
        }

        [Command]
        public void CmdSetSkillIndex(int index)
        {
            skillIndex = index;
        }

        [Command]
        public void CmdSetCurrentItemIndex(int index)
        {
            currentItemIndex = index;
        }
        private void SetCustomCursor(Texture2D curText)
        {
            Cursor.SetCursor(curText, hotSpot, cursorMode);
        }

        [Command]
        public void CmdSetVector3(Vector3 mousePos)
        {

            storedMousePosition = mousePos;
        }

        [Command]
        public void CmdSetMousePosition(Vector3 position)
        {
            mouseHitPosition = position; // Store the position on the server
        }

        //holsterstuff##############################################################################################################################################
        //from weaponitem




        //from equipment 
        public int GetEquippedWeaponIndex()
        {
            // (avoid FindIndex to minimize allocations)
            for (int i = 0; i < pe.slots.Count; ++i)
            {
                ItemSlot slot = pe.slots[i];
                if (slot.amount > 0 && slot.item.data is WeaponItem)
                    return i;
            }
            return -1;
        }

        // get currently equipped weapon category to check if skills can be casted
        // with this weapon. returns "" if none.
        public string GetEquippedWeaponCategory()
        {
            // find the weapon slot
            int index = GetEquippedWeaponIndex();
            return index != -1 ? ((WeaponItem)pe.slots[index].item.data).category : "";
        }


        public ScriptableItem.WeaponType GetEquippedWeaponType()
        {
            int index = GetEquippedWeaponIndex();
            return pe.slots[index].item.data.weaponType;

        }

        //from playerequipment



        public WeaponItem GetMainHandWeapon()
        {
            return (_hasMainHandWeapon ? pe.slots[(int)EquipmentSlotLocations.MainHand].item.data as WeaponItem : null);
        }

        public WeaponItem GetOffHandWeapon()
        {
            return (_hasOffHandWeapon ? pe.slots[(int)EquipmentSlotLocations.OffHand].item.data as WeaponItem : null);
        }

        public void HandleHolsterLogic()
        {
            // Validate HolsterLocations exists
            if (HolsterLocations == null || HolsterLocations.Count == 0)
            {
                Debug.LogError("❌ HandleHolsterLogic: HolsterLocations is null or empty!");
                return;
            }

            // Hide all holster locations first
            foreach (Transform location in HolsterLocations)
            {
                if (location != null)
                    location.gameObject.SetActive(false);
            }

            bool WeaponIsDrawn = CURRENT_HOLSTER_STATE == HOLSTER_STATE.DRAWN;
            Debug.Log($"HandleHolsterLogic: WeaponIsDrawn = {WeaponIsDrawn}");

            if (_hasMainHandWeapon)
            {
                WeaponItem mainWeapon = GetMainHandWeapon();
                if (mainWeapon != null)
                {
                    int mainHolsterIndex = GetHolsterIndex(mainWeapon, true);

                    // ✅ FIX: Validate holster index before accessing
                    if (mainHolsterIndex < 0 || mainHolsterIndex >= HolsterLocations.Count)
                    {
                        Debug.LogError($"❌ Invalid main hand holster index: {mainHolsterIndex} (HolsterLocations count: {HolsterLocations.Count})");
                    }
                    else
                    {
                        Debug.Log($"MainHand Location children: {GetMainHandWeaponLocation?.childCount ?? 0}");

                        // ✅ FIX: Show the correct holster location
                        if (HolsterLocations[mainHolsterIndex] != null)
                            HolsterLocations[mainHolsterIndex].gameObject.SetActive(!WeaponIsDrawn);

                        // ✅ FIX: Handle ALL children in main hand location
                        if (GetMainHandWeaponLocation != null && GetMainHandWeaponLocation.childCount > 0)
                        {
                            for (int i = 0; i < GetMainHandWeaponLocation.childCount; i++)
                            {
                                Transform child = GetMainHandWeaponLocation.GetChild(i);
                                if (child != null)
                                {
                                    child.gameObject.SetActive(WeaponIsDrawn);
                                    Debug.Log($"  Main hand child {i}: {child.name} - Active: {WeaponIsDrawn}");
                                }
                            }
                        }
                        else
                        {
                            Debug.LogWarning("⚠️ NO CHILD IN MAIN HAND LOCATION!");
                        }
                    }
                }
            }

            if (_hasOffHandWeapon)
            {
                EquipmentItem offWeapon = GetOffHandWeapon();
                if (offWeapon != null)
                {
                    int offHolsterIndex = GetHolsterIndex(offWeapon, false);

                    // ✅ FIX: Validate holster index before accessing
                    if (offHolsterIndex < 0 || offHolsterIndex >= HolsterLocations.Count)
                    {
                        Debug.LogError($"❌ Invalid off hand holster index: {offHolsterIndex} (HolsterLocations count: {HolsterLocations.Count})");
                    }
                    else
                    {
                        Debug.Log($"OffHand Location children: {GetOffHandWeaponLocation?.childCount ?? 0}");

                        // ✅ FIX: Show the correct holster location
                        if (HolsterLocations[offHolsterIndex] != null)
                            HolsterLocations[offHolsterIndex].gameObject.SetActive(!WeaponIsDrawn);

                        // ✅ FIX: Handle ALL children in off hand location
                        if (GetOffHandWeaponLocation != null && GetOffHandWeaponLocation.childCount > 0)
                        {
                            for (int i = 0; i < GetOffHandWeaponLocation.childCount; i++)
                            {
                                Transform child = GetOffHandWeaponLocation.GetChild(i);
                                if (child != null)
                                {
                                    child.gameObject.SetActive(WeaponIsDrawn);
                                    Debug.Log($"  Off hand child {i}: {child.name} - Active: {WeaponIsDrawn}");
                                }
                            }
                        }
                        else
                        {
                            Debug.LogWarning("⚠️ NO CHILD IN OFF HAND LOCATION!");
                        }
                    }
                }
            }
        }


        private IEnumerator ChangeWeaponRoutine()
        {
            IsSwappingWeapon = true;

            // ✅ If we're sheathed, hide hand weapons IMMEDIATELY before animation
            bool WeaponIsDrawn = CURRENT_HOLSTER_STATE == HOLSTER_STATE.DRAWN;

            if (!WeaponIsDrawn) // If sheathed
            {
                // Hide hand weapons right away
                if (GetMainHandWeaponLocation != null && GetMainHandWeaponLocation.childCount > 0)
                {
                    GetMainHandWeaponLocation.GetChild(0).gameObject.SetActive(false);
                }
                if (GetOffHandWeaponLocation != null && GetOffHandWeaponLocation.childCount > 0)
                {
                    GetOffHandWeaponLocation.GetChild(0).gameObject.SetActive(false);
                }
            }

            // 1) Run animation safely
            Animator[] animators = GetComponentsInChildren<Animator>();
            if (animators != null && animators.Length > 0)
            {
                DrawHolsterAnimationTriggers trigger = EvaluateHolsterAnimation();
                foreach (Animator anim in animators)
                {
                    anim.SetTrigger(trigger.ToString());
                }
            }

            yield return new WaitForSeconds(0.5f);

            // 2) Disable all holster locations safely
            if (HolsterLocations != null)
            {
                foreach (Transform location in HolsterLocations)
                {
                    if (location != null)
                        location.gameObject.SetActive(false);
                }
            }

            // Now just disable any remaining hand weapons (in case we're drawing)
            if (GetMainHandWeaponLocation != null && GetMainHandWeaponLocation.childCount > 0)
            {
                GetMainHandWeaponLocation.GetChild(0).gameObject.SetActive(false);
            }
            if (GetOffHandWeaponLocation != null && GetOffHandWeaponLocation.childCount > 0)
            {
                GetOffHandWeaponLocation.GetChild(0).gameObject.SetActive(false);
            }

            // 3) Enable relevant locations based on current state

            if (_hasMainHandWeapon)
            {
                WeaponItem Mainhand = GetMainHandWeapon();
                if (Mainhand != null)
                {
                    int mainHolsterIndex = GetHolsterIndex(Mainhand, true);
                    if (HolsterLocations != null && mainHolsterIndex < HolsterLocations.Count)
                    {
                        if (GetMainHandWeaponLocation != null && GetMainHandWeaponLocation.childCount > 0)
                        {
                            GetMainHandWeaponLocation.GetChild(0).gameObject.SetActive(WeaponIsDrawn);
                        }
                        HolsterLocations[mainHolsterIndex].gameObject.SetActive(!WeaponIsDrawn);
                    }
                }
            }

            if (_hasOffHandWeapon)
            {
                EquipmentItem Offhand = GetOffHandWeapon();
                if (Offhand != null)
                {
                    int offHolsterIndex = GetHolsterIndex(Offhand, false);
                    if (HolsterLocations != null && offHolsterIndex < HolsterLocations.Count)
                    {
                        if (GetOffHandWeaponLocation != null && GetOffHandWeaponLocation.childCount > 0)
                        {
                            GetOffHandWeaponLocation.GetChild(0).gameObject.SetActive(WeaponIsDrawn);
                        }
                        HolsterLocations[offHolsterIndex].gameObject.SetActive(!WeaponIsDrawn);
                    }
                }
            }

            // (rest of your sheath visual code...)

            IsSwappingWeapon = false;
        }

        public void OnHolsterChanged(HOLSTER_STATE oldState, HOLSTER_STATE newState)
        {
            if (this.gameObject.activeInHierarchy) // Ensure object is active before starting a coroutine
                StartCoroutine(ChangeWeaponRoutine());
        }

        public DrawHolsterAnimationTriggers EvaluateHolsterAnimation()
        {
            WeaponItem mainWeapon = GetMainHandWeapon();
            WeaponItem offWeapon = GetOffHandWeapon();

            // Ensure we are not calling methods on null objects
            DrawHolsterAnimationTriggers main = mainWeapon != null
                ? mainWeapon.GetEquipmentTrigger(true)
                : DrawHolsterAnimationTriggers.NONE;

            DrawHolsterAnimationTriggers off = offWeapon != null
                ? offWeapon.GetEquipmentTrigger(false)
                : DrawHolsterAnimationTriggers.NONE;

            // Case 1: Only a main hand weapon equipped.
            if (_hasMainHandWeapon && !_hasOffHandWeapon)
                return main;

            // Case 2: Dual wield (both main hand and off hand weapons equipped).
            if (_hasMainHandWeapon && _hasOffHandWeapon && mainWeapon != null && offWeapon != null)
            {
                switch (mainWeapon.hands)
                {
                    case ScriptableItem.HandsRequired.ONE_HANDED:
                        switch (offWeapon.hands)
                        {
                            case ScriptableItem.HandsRequired.ONE_HANDED:
                                return DrawHolsterAnimationTriggers.MixHilts;
                            case ScriptableItem.HandsRequired.TWO_HANDED:
                                return DrawHolsterAnimationTriggers.MixHiltBack;
                            default:
                                return DrawHolsterAnimationTriggers.MainHand1;
                        }

                    case ScriptableItem.HandsRequired.TWO_HANDED:
                        switch (offWeapon.hands)
                        {
                            case ScriptableItem.HandsRequired.ONE_HANDED:
                                return DrawHolsterAnimationTriggers.MixBackHilt;
                            case ScriptableItem.HandsRequired.TWO_HANDED:
                                return DrawHolsterAnimationTriggers.MixBackBack;
                            default:
                                return DrawHolsterAnimationTriggers.MainHand2;
                        }

                    default:
                        return mainWeapon.GetEquipmentTrigger(true);
                }
            }

            // Case 3: Only an off-hand weapon equipped.
            return off;
        }



        // simple "toggle with 'Z' button.


        // useful for example if we go into climbing, we can just force holster.
        [ClientCallback]
        public void ForceHolsterState(HOLSTER_STATE _state)
        {
            if (isLocalPlayer)
            {
                if (CURRENT_HOLSTER_STATE == HOLSTER_STATE.SHEATHED && !CanDrawWeapon()) return;

                CmdUpdateHolster(_state);
            }
        }
        public bool CanDrawWeapon()
        {
            return player.state != "DEAD" && (AllowedWeaponDrawState && !IsSwappingWeapon);
        }

        [ClientCallback]
        public void TryChangeHolsterState()
        {
            if (isLocalPlayer)
            {
                if (CURRENT_HOLSTER_STATE == HOLSTER_STATE.SHEATHED && !CanDrawWeapon()) return;

                bool isDrawn = CURRENT_HOLSTER_STATE == HOLSTER_STATE.DRAWN;

                // simply swap the state
                CmdUpdateHolster(isDrawn ? HOLSTER_STATE.SHEATHED : HOLSTER_STATE.DRAWN);
            }
        }

        // this code will override anything else, set on the server side.
        [ServerCallback]
        public void ForceHolsterFromServer(HOLSTER_STATE _state)
        {
            CURRENT_HOLSTER_STATE = _state;
        }

        [Command]
        // this will trigger the hook on all clients, no need for RPC's or anything.
        public void CmdUpdateHolster(HOLSTER_STATE _state)
        {
            // simply set the new state.
            CURRENT_HOLSTER_STATE = _state;
        }
        ///From PCCM
        ///


        public int GetHolsterIndex(EquipmentItem data, bool isMainHand)
        {
            // Dedicated server / preview safe
            if (data == null)
                return -1;

            switch (data.weaponType)
            {
                case ScriptableItem.WeaponType.Staff:
                case ScriptableItem.WeaponType.Bow:
                    return 4;

                case ScriptableItem.WeaponType.Shield:
                    return 5;

                default:
                    if (isMainHand)
                    {
                        return data.hands == ScriptableItem.HandsRequired.ONE_HANDED ? 1 : 0;
                    }
                    else
                    {
                        return data.hands == ScriptableItem.HandsRequired.ONE_HANDED ? 3 : 2;
                    }
            }
        }
















        /// <summary>
        /// refresh location logic
        /// </summary>
        /// <returns></returns>
        /// 

        //UMA SHIT###################################################################################


        //########################################################################################################################################################




        //###################################################################################################################################################################




        #region DNA Chunking - Fields
        public struct DnaChunkMessage : NetworkMessage
        {
            public int chunkIndex;
            public int totalChunks;
            public string chunkData;
        }

        private List<string> receivedChunks = new List<string>();
        public Action<string> OnFullDnaReceived;
        private const int chunkSize = 60000;
        #endregion

        #region SyncVar Hooks
        private void OnAppearanceChanged(int oldValue, int newValue)
        {
            if (dca != null)
            {
                character_appearance app = new character_appearance
                {
                    hairIndex = syncedHairIndex,
                    beardIndex = syncedBeardIndex,
                    eyebrowIndex = syncedEyebrowIndex,
                    tattooIndex = syncedTattooIndex,
                    hairColor = syncedHairColor,
                    eyeColor = syncedEyeColor,
                    skinColor = syncedSkinColor
                };
                LoadPreviewAppearances(app);
            }
        }

        private void OnAppearanceChanged(string oldValue, string newValue)
        {
            OnAppearanceChanged(0, 0);
        }
        #endregion

        #region Compression Helpers
        public static string CompressString(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            using (var msi = new MemoryStream(bytes))
            using (var mso = new MemoryStream())
            {
                using (var gs = new GZipStream(mso, CompressionMode.Compress))
                {
                    msi.CopyTo(gs);
                }
                return Convert.ToBase64String(mso.ToArray());
            }
        }

        public static string DecompressString(string compressedBase64)
        {
            byte[] compressed = Convert.FromBase64String(compressedBase64);
            using (var msi = new MemoryStream(compressed))
            using (var mso = new MemoryStream())
            {
                using (var gs = new GZipStream(msi, CompressionMode.Decompress))
                {
                    gs.CopyTo(mso);
                }
                return Encoding.UTF8.GetString(mso.ToArray());
            }
        }

        private static string[] SplitStringIntoChunks(string str, int maxChunkSize)
        {
            int totalChunks = (str.Length + maxChunkSize - 1) / maxChunkSize;
            string[] chunks = new string[totalChunks];
            for (int i = 0; i < totalChunks; i++)
            {
                int start = i * maxChunkSize;
                int length = Math.Min(maxChunkSize, str.Length - start);
                chunks[i] = str.Substring(start, length);
            }
            return chunks;
        }

        private static string JoinChunks(string[] chunks)
        {
            return string.Concat(chunks);
        }
        #endregion

        #region DNA Sending/Receiving
        public void SendDnaString(string dnaString)
        {
            if (!isLocalPlayer) return;
            StartCoroutine(SendDnaRoutine(dnaString));
        }

        private IEnumerator SendDnaRoutine(string dnaString)
        {
            string compressed = CompressString(dnaString);
            string[] chunks = SplitStringIntoChunks(compressed, chunkSize);

            for (int i = 0; i < chunks.Length; i++)
            {
                CmdSendDnaChunk(i, chunks.Length, chunks[i]);
                yield return null;
            }
        }

        [Command]
        private void CmdSendDnaChunk(int chunkIndex, int totalChunks, string chunkData)
        {
            TargetReceiveDnaChunk(connectionToClient, chunkIndex, totalChunks, chunkData);
        }

        [TargetRpc]
        private void TargetReceiveDnaChunk(NetworkConnection target, int chunkIndex, int totalChunks, string chunkData)
        {
            if (receivedChunks.Count == 0)
                receivedChunks = new List<string>(new string[totalChunks]);

            receivedChunks[chunkIndex] = chunkData;

            if (receivedChunks.FindIndex(s => s == null) == -1)
            {
                string fullCompressed = JoinChunks(receivedChunks.ToArray());
                string fullDna = DecompressString(fullCompressed);
                receivedChunks.Clear();
                OnFullDnaReceived?.Invoke(fullDna);
            }
        }
        #endregion

        #region Refresh Location Data Costume
        public void RefreshLocationdatacostume(int index)
        {
            if (pe == null || pe.slots == null || pe.slotInfo == null)
                return;

            if (index < 0 || index >= pe.slots.Count)
                return;

            Debug.Log("refreshlocationdatacostume");
            isDrawn = true;

            ItemSlot slot = pe.slots[index];
            EquipmentInfo info = pe.slotInfo[index];

            if (info.requiredCategory != "" && info.location != null)
            {
                // Clear previous children
                for (int i = info.location.childCount - 1; i >= 0; i--)
                {
                    Transform child = info.location.GetChild(i);
                    Destroy(child.gameObject);
                }

                // Get costume or base item
                ScriptableItem baseItem = null;
                if (slot.amount > 0)
                {
                    if (!ScriptableItem.All.TryGetValue(slot.item.costumeHash, out baseItem))
                    {
                        Debug.LogWarning($"Costume hash not found: {slot.item.costumeHash}");
                    }

                    if (baseItem == null)
                        baseItem = slot.item.data;
                }

                Debug.Log($"RefreshLocationdatacostume slot {index}: costumeHash={slot.item.costumeHash}, dataCostume={(baseItem?.name ?? "NULL")}");

                // Active slot
                if (slot.amount > 0 && baseItem != null)
                {
                    // Set UMA slot
                    if (baseItem is EquipmentItem equipmentItem)
                    {
                        if (equipmentItem.maleUmaRecipe != null)
                            dca.SetSlot(equipmentItem.maleUmaRecipe.name);
                        else if (equipmentItem.femaleUmaRecipe != null)
                            dca.SetSlot(equipmentItem.femaleUmaRecipe.name);
                    }
                    else if (baseItem is WeaponItem weaponItem)
                    {
                        if (weaponItem.maleUmaRecipe != null)
                            dca.SetSlot(weaponItem.maleUmaRecipe.name);
                        else if (weaponItem.femaleUmaRecipe != null)
                            dca.SetSlot(weaponItem.femaleUmaRecipe.name);
                    }
                    else
                    {
                        Debug.LogWarning($"⚠️ Unsupported dataCostume type: {baseItem?.GetType().Name}");
                    }

                    // Handle weapons for holster
                    if ((index == (int)EquipmentSlotLocations.MainHand || index == (int)EquipmentSlotLocations.OffHand)
                        && baseItem is WeaponItem itemData && HolsterLocations.Count > 0)
                    {
                        int holster = GetHolsterIndex(itemData, index == (int)EquipmentSlotLocations.MainHand);
                        Transform holsterParent = HolsterLocations[holster];

                        Transform existingWeapon = holsterParent.Find("CostumeHolster");
                        if (existingWeapon != null)
                            existingWeapon.gameObject.SetActive(true);
                        else
                        {
                            GameObject holsterObject = Instantiate(itemData.modelPrefab, holsterParent, false);
                            holsterObject.name = "CostumeHolster";
                        }
                    }

                    // Handle equipment models
                    if (baseItem is EquipmentItem equip && equip.modelPrefab != null)
                    {
                        GameObject go = Instantiate(equip.modelPrefab, info.location, false);
                        go.name = "CostumeModel";

                        SkinnedMeshRenderer equipmentSkin = go.GetComponentInChildren<SkinnedMeshRenderer>();
                        if (equipmentSkin != null && CanReplaceAllBones(equipmentSkin))
                            ReplaceAllBones(equipmentSkin);

                        Animator capeAnim = go.GetComponentInChildren<Animator>();
                        if (capeAnim != null && go.name.ToLower().Contains("cape"))
                        {
                            Transform originalParent = go.transform.parent;
                            go.transform.parent = null;

                            capeAnim.avatar = null;
                            capeAnim.applyRootMotion = false;
                            capeAnim.enabled = true;

                            RuntimeAnimatorController capeController =
                                Resources.Load<RuntimeAnimatorController>("Controllers/fattestcapecontroller");
                            if (capeController != null)
                            {
                                capeAnim.runtimeAnimatorController = capeController;
                                capeAnim.Rebind();
                                Debug.Log("Cape animator assigned: " + capeController.name);
                            }

                            capeAnim.Update(Time.deltaTime);
                            go.transform.parent = originalParent;
                        }
                    }
                }
                // Empty slot (sheathed)
                else
                {
                    if ((index == (int)EquipmentSlotLocations.MainHand || index == (int)EquipmentSlotLocations.OffHand)
                        && HolsterLocations.Count > 0)
                    {
                        if (slot.amount > 0)
                        {
                            if (!ScriptableItem.All.TryGetValue(slot.item.costumeHash, out baseItem))
                            {
                                Debug.LogWarning($"Costume hash not found during sheath: {slot.item.costumeHash}");
                            }

                            if (baseItem == null)
                                baseItem = slot.item.data;
                        }

                        WeaponItem weaponData = baseItem as WeaponItem;
                        if (weaponData == null)
                            return;

                        int holster = GetHolsterIndex(weaponData, index == (int)EquipmentSlotLocations.MainHand);
                        if (holster < 0 || holster >= HolsterLocations.Count)
                            return;

                        Transform holsterParent = HolsterLocations[holster];
                        Transform existingWeapon = holsterParent.Find("CostumeHolster");
                        if (existingWeapon != null)
                            existingWeapon.gameObject.SetActive(false);
                    }
                }
            }
        }

        bool CanReplaceAllBones(SkinnedMeshRenderer equipmentSkin)
        {
            foreach (Transform bone in equipmentSkin.bones)
                if (!skinBones.ContainsKey(bone.name))
                    return false;
            return true;
        }

        void ReplaceAllBones(SkinnedMeshRenderer equipmentSkin)
        {
            Transform[] bones = equipmentSkin.bones;

            for (int i = 0; i < bones.Length; ++i)
            {
                string boneName = bones[i].name;
                if (!skinBones.TryGetValue(boneName, out bones[i]))
                    Debug.LogWarning(equipmentSkin.name + " bone " + boneName + " not found in original player bones. Make sure to check CanReplaceAllBones before.");
            }

            equipmentSkin.bones = bones;
        }
        #endregion

        #region Default Appearance
        public character_appearance GetDefaultAppearance(Player player)
        {
            return new character_appearance
            {
                character = player.name,
                hairIndex = 0,
                beardIndex = 0,
                eyebrowIndex = 0,
                tattooIndex = 0,
                hairColor = "black",
                eyeColor = "blue",
                skinColor = "lightbrown"
            };
        }

        public Color ParseHtmlColorSafe(string html)
        {
            if (ColorUtility.TryParseHtmlString("#" + html, out var color))
                return color;
            return Color.white;
        }
        #endregion

        #region Save Appearance
        [Command(requiresAuthority = false)]
        public void CmdSaveUMAAppearanceToServer(string compressedDna, int hair, int beard, int eyebrow, int tattoo,
             string hairColorHex, string eyeColorHex, string skinColorHex)
        {
            Debug.Log("CmdSaveUMAAppearanceToServer called.");

            var player = GetComponent<Player>();
            var bs = player.GetComponent<battlescripts>();
            if (bs == null)
            {
                Debug.LogWarning("Battlescripts component missing.");
                return;
            }

            currentDnaRecipe = compressedDna;
            hairIndex = hair;
            beardIndex = beard;
            eyebrowIndex = eyebrow;
            tattooIndex = tattoo;

            var existingApp = Database.singleton.LoadCharacterAppearance(player.name);
            if (existingApp == null)
            {
                existingApp = new character_appearance();
            }
            existingApp.character = player.name;

            existingApp.hairIndex = hair;
            existingApp.beardIndex = beard;
            existingApp.eyebrowIndex = eyebrow;
            existingApp.tattooIndex = tattoo;

            if (!string.IsNullOrEmpty(hairColorHex))
                existingApp.hairColor = hairColorHex;

            if (!string.IsNullOrEmpty(eyeColorHex))
                existingApp.eyeColor = eyeColorHex;

            if (!string.IsNullOrEmpty(skinColorHex))
                existingApp.skinColor = skinColorHex;

            Debug.Log($"Saving appearance to DB: hair={existingApp.hairIndex}, beard={existingApp.beardIndex}, eyebrow={existingApp.eyebrowIndex}, tattoo={existingApp.tattooIndex}, eyes=#{existingApp.eyeColor}, skin=#{existingApp.skinColor}, hair=#{existingApp.hairColor}");

            Database.singleton.SaveCharacterAppearance(existingApp);

            bs.hairColor = existingApp.hairColor;
            bs.eyeColor = existingApp.eyeColor;
            bs.skinColor = existingApp.skinColor;

            syncedHairIndex = hair;
            syncedBeardIndex = beard;
            syncedEyebrowIndex = eyebrow;
            syncedTattooIndex = tattoo;

            if (!string.IsNullOrEmpty(hairColorHex))
                syncedHairColor = hairColorHex;
            if (!string.IsNullOrEmpty(eyeColorHex))
                syncedEyeColor = eyeColorHex;
            if (!string.IsNullOrEmpty(skinColorHex))
                syncedSkinColor = skinColorHex;
        }

        [Command(requiresAuthority = false)]
        public void CmdSetStyleIndexes(int hair, int beard, int eyebrow, int tattoo)
        {
            Debug.Log($"[SERVER] Set style indexes: Hair={hair}, Beard={beard}, Eyebrow={eyebrow}, Tattoo={tattoo}");
            hairIndex = hair;
            beardIndex = beard;
            eyebrowIndex = eyebrow;
            tattooIndex = tattoo;
        }
        #endregion

        #region Load Preview Appearances
        public void LoadPreviewAppearances(character_appearance app)
        {
            Debug.Log("LoadPreviewAppearances");

            hairIndex = app.hairIndex;
            beardIndex = app.beardIndex;
            eyebrowIndex = app.eyebrowIndex;
            tattooIndex = app.tattooIndex;

            Debug.Log($"Loading indices for {name}: Hair={hairIndex}, Beard={beardIndex}, Eyebrow={eyebrowIndex}, Tattoo={tattooIndex}");

            if (dca == null)
            {
                Debug.LogError("DCA is NULL in LoadPreviewAppearances! Cannot build preview.");
                return;
            }

            var styleDatabase = BarberStyleDatabaseProvider.Instance;
            if (styleDatabase == null)
            {
                Debug.LogError("StyleDatabase instance is null! Cannot load preview styles.");
                return;
            }

            // Hair
            if (hairIndex >= 0 && hairIndex < styleDatabase.maleHairStyles.Count)
                dca.SetSlot(styleDatabase.maleHairStyles[hairIndex]);
            else
                Debug.LogWarning($"Invalid hairIndex {hairIndex}");

            // Beard
            if (beardIndex >= 0 && beardIndex < styleDatabase.maleBeardStyles.Count)
                dca.SetSlot(styleDatabase.maleBeardStyles[beardIndex]);
            else
                Debug.LogWarning($"Invalid beardIndex {beardIndex}");

            // Eyebrows
            if (eyebrowIndex >= 0 && eyebrowIndex < styleDatabase.maleEyebrowStyles.Count)
                dca.SetSlot(styleDatabase.maleEyebrowStyles[eyebrowIndex]);
            else
                Debug.LogWarning($"Invalid eyebrowIndex {eyebrowIndex}");

            // Tattoo
            if (tattooIndex >= 0 && tattooIndex < styleDatabase.maleTattooStyles.Count)
                dca.SetSlot(styleDatabase.maleTattooStyles[tattooIndex]);
            else
                Debug.LogWarning($"Invalid tattooIndex {tattooIndex}");

            // Colors
            if (!string.IsNullOrEmpty(app.hairColor) && ColorUtility.TryParseHtmlString("#" + app.hairColor.TrimStart('#'), out Color parsedHair))
                dca.SetColor("Hair", parsedHair);

            if (!string.IsNullOrEmpty(app.skinColor) && ColorUtility.TryParseHtmlString("#" + app.skinColor.TrimStart('#'), out Color parsedSkin))
                dca.SetColor("Skin", parsedSkin);

            if (!string.IsNullOrEmpty(app.eyeColor) && ColorUtility.TryParseHtmlString("#" + app.eyeColor.TrimStart('#'), out Color parsedEye))
                dca.SetColor("Eyes", parsedEye);

            Debug.Log($"Colors applied: Hair={app.hairColor}, Skin={app.skinColor}, Eyes={app.eyeColor}");

            dca.UpdateColors(true);
            dca.BuildCharacter();

            Debug.Log("Finished LoadPreviewAppearances");
        }
        #endregion

        #region Refresh UMA Equipment
        public void RefreshUMAEquipmentVisuals()
        {
            if (dca == null)
            {
                Debug.LogError("DCA is null! Cannot refresh UMA equipment visuals.");
                return;
            }

            Debug.Log("RefreshUMAEquipmentVisuals");

            string[] equipmentSlots = new string[]
            {
            "Chest", "Legs", "Shoulders", "Gloves", "Feet", "Helmet", "Mask",
            "Chest", "Tabard", "Shirt", "Tie", "Waist", "Cigar", "Glasses"
            };

            foreach (string slotName in equipmentSlots)
                dca.ClearSlot(slotName);

            EquipmentInfo[] slotInfo = ((PlayerEquipment)player.equipment).slotInfo;
            ItemSlot[] currentSlots = player.equipment.slots.ToArray();

            for (int i = 0; i < currentSlots.Length; i++)
            {
                ItemSlot slot = currentSlots[i];

                if (slot.amount <= 0 || slot.item.hash == 0)
                    continue;

                ScriptableItem baseItem = slot.item.dataCostume ?? slot.item.data;
                if (baseItem == null)
                    continue;

                if (baseItem is EquipmentItem equipmentItem)
                {
                    for (int j = 0; j < slotInfo.Length; j++)
                    {
                        if (slotInfo[j].requiredCategory == equipmentItem.category)
                        {
                            if (equipmentItem.maleUmaRecipe != null)
                                dca.SetSlot(equipmentItem.maleUmaRecipe);
                            else if (equipmentItem.femaleUmaRecipe != null)
                                dca.SetSlot(equipmentItem.femaleUmaRecipe);
                            break;
                        }
                    }
                }
                else if (baseItem is WeaponItem weaponItem)
                {
                    if (weaponItem.maleUmaRecipe != null)
                        dca.SetSlot(weaponItem.maleUmaRecipe);
                    else if (weaponItem.femaleUmaRecipe != null)
                        dca.SetSlot(weaponItem.femaleUmaRecipe);
                }
            }

            dca.BuildCharacter(true);
        }
        #endregion

        #region Request Appearance
        public void RequestAppearance()
        {
            var app = Database.singleton.LoadCharacterAppearance(player.name);
            if (app == null)
            {
                Debug.Log("default data used");
                app = Database.GetDefaultAppearance();
            }

            Debug.Log($"RequestAppearance for {name}: HairIndex={app.hairIndex}, BeardIndex={app.beardIndex}, EyebrowIndex={app.eyebrowIndex}, " +
                      $"HairColor=#{app.hairColor}, EyeColor=#{app.eyeColor}, SkinColor=#{app.skinColor}");

            ApplyAppearance(app);
        }

        public void ApplyAppearance(character_appearance app, bool buildImmediately = true)
        {
            if (buildImmediately)
                StartCoroutine(DelayedApply(app));
            else
                LoadPreviewAppearances(app);
        }

        [Command]
        public void CmdRequestAppearance()
        {
            Debug.Log("CmdRequestAppearance called");

            var app = Database.singleton.LoadCharacterAppearance(name) ?? Database.GetDefaultAppearance();

            Debug.Log($"[SERVER] Appearance for {name}: HairIndex={app.hairIndex}");

            TargetReceiveAppearance(connectionToClient,
                app.hairIndex, app.beardIndex, app.eyebrowIndex, app.tattooIndex,
                app.hairColor, app.eyeColor, app.skinColor);
        }

        [TargetRpc]
        public void TargetReceiveAppearance(NetworkConnection conn,
            int hair, int beard, int eyebrow, int tattoo,
            string hairColor, string eyeColor, string skinColor)
        {
            character_appearance app = new character_appearance
            {
                hairIndex = hair,
                beardIndex = beard,
                eyebrowIndex = eyebrow,
                tattooIndex = tattoo,
                hairColor = hairColor,
                eyeColor = eyeColor,
                skinColor = skinColor
            };

            ApplyAppearance(app);
        }

        private IEnumerator DelayedApply(character_appearance app)
        {
            yield return new WaitForSeconds(0.1f);
            LoadPreviewAppearances(app);
        }
        #endregion












        //PARTY PARTY?###################################################################################


        //########################################################################################################################################################




        //###################################################################################################################################################################


        //CAPEs and wingsmodifier





        Vector3 capeCurrentOffset;
        private void InitializeCapeAnimator()
        {
            Transform capeModelTransform = capeObject.transform.childCount > 0
                ? capeObject.transform.GetChild(0)
                : null;

            if (capeModelTransform == null) return;

            Animator capeAnimator = capeModelTransform.GetComponent<Animator>();
            if (capeAnimator == null) return;

            // Set up animator ONCE
            capeAnimator.avatar = null;
            capeAnimator.applyRootMotion = false;
            capeAnimator.enabled = true;

            if (capeAnimator.runtimeAnimatorController == null)
            {
                RuntimeAnimatorController capeController =
                    Resources.Load<RuntimeAnimatorController>("Controllers/fattestcapecontroller");

                if (capeController != null)
                {
                    capeAnimator.runtimeAnimatorController = capeController;
                    capeAnimator.Rebind();
                }
            }
        }

        private void InitializeWingAnimator()
        {
            if (wingObject == null) return;

            Animator wingAnimator = wingObject.GetComponentInChildren<Animator>();
            if (wingAnimator == null) return;

            // Detach temporarily
            Transform originalParent = wingAnimator.transform.parent;
            Vector3 originalLocalPos = wingAnimator.transform.localPosition;
            Quaternion originalLocalRot = wingAnimator.transform.localRotation;
            wingAnimator.transform.parent = null;

            // Set up independently
            wingAnimator.avatar = null;
            wingAnimator.applyRootMotion = false;
            wingAnimator.enabled = true;

            // Set controller based on wing type if jet exists
            if (jet != null)
            {
                string controllerPath = jet.currentEquipment switch
                {
                    JetpacksNWings.EquipmentType.AngelWings => "Controllers/capewingcontroller",
                    JetpacksNWings.EquipmentType.DemonWings => "Controllers/DEMONcapewingcontroller",
                    _ => null
                };

                if (controllerPath != null)
                {
                    RuntimeAnimatorController controller = Resources.Load<RuntimeAnimatorController>(controllerPath);
                    if (controller != null)
                    {
                        wingAnimator.runtimeAnimatorController = controller;
                        wingAnimator.Rebind();
                    }
                }
            }

            // Reattach
            wingAnimator.transform.parent = originalParent;
            wingAnimator.transform.localPosition = originalLocalPos;
            wingAnimator.transform.localRotation = originalLocalRot;

            Debug.Log("✅ Wing animator initialized");
        }

        // ✅ NEW: Update wing state every frame
        private void UpdateWingState()
        {
            Player player = Player.localPlayer;
            if (player == null) return;

            // Check if wearing wings
            bool hasWingEquipped = player.equipment.slots.Count > 7 &&
                                  player.equipment.slots[7].amount > 0;

            if (hasWingEquipped && jet != null)
            {
                WearingWings = true;

                // Show/hide jetpack based on equipment type and grounded state
                if (jet.equipmentObject != null)
                {
                    bool isGrounded = pccm.controller.isGrounded;
                    bool isFlying = pccm.state == MoveState.AIRBORNE ||
                                   pccm.state == MoveState.MOUNTED_AIRBORNE;

                    // Jetpack: show when flying
                    if (jet.currentEquipment == JetpacksNWings.EquipmentType.Jetpack)
                    {
                        jet.equipmentObject.SetActive(isFlying);
                    }
                    // Wings: always show when equipped
                    else
                    {
                        jet.equipmentObject.SetActive(true);
                    }
                }
            }
            else
            {
                WearingWings = false;

                if (jet != null && jet.equipmentObject != null)
                    jet.equipmentObject.SetActive(false);
            }
        }

        private void HandleWingEquipment()
        {
            // This is now only called during initial setup
            Player player = Player.localPlayer;
            if (player == null) return;

            if (player.equipment.slots.Count > 7 && player.equipment.slots[7].amount > 0 && jet != null)
            {
                switch (jet.currentEquipment)
                {
                    case JetpacksNWings.EquipmentType.Jetpack:
                        WearingWings = true;
                        break;

                    case JetpacksNWings.EquipmentType.AngelWings:
                        RebindWeaponnWingsAnimator(wingObject, "Controllers/capewingcontroller");
                        WearingWings = true;
                        break;

                    case JetpacksNWings.EquipmentType.DemonWings:
                        RebindWeaponnWingsAnimator(wingObject, "Controllers/DEMONcapewingcontroller");
                        WearingWings = true;
                        break;

                    default:
                        WearingWings = false;
                        break;
                }
            }
            else
            {
                WearingWings = false;
            }
        }

        private void RebindWeaponnWingsAnimator(GameObject targetObject, string animatorPath)
        {
            if (targetObject == null) return;

            Animator targetAnimator = targetObject.GetComponentInChildren<Animator>();
            if (targetAnimator != null)
            {
                RuntimeAnimatorController controller = Resources.Load<RuntimeAnimatorController>(animatorPath);
                if (controller != null)
                {
                    targetAnimator.runtimeAnimatorController = controller;
                    targetAnimator.Rebind();
                    Debug.Log($"✅ Rebound wing animator to: {animatorPath}");
                }
                else
                {
                    Debug.LogError($"Animator controller not found: {animatorPath}");
                }
            }
        }


    }







    public partial class WeaponItem : EquipmentItem
    {


        private DrawHolsterAnimationTriggers StandardLogic(bool MainHand)
        {
            if (MainHand)
            {
                return hands == HandsRequired.ONE_HANDED ? DrawHolsterAnimationTriggers.MainHand1 : DrawHolsterAnimationTriggers.MainHand2;
            }
            else
            {
                return hands == HandsRequired.ONE_HANDED ? DrawHolsterAnimationTriggers.OffHand1 : DrawHolsterAnimationTriggers.OffHand2;
            }
        }

        public DrawHolsterAnimationTriggers GetEquipmentTrigger(bool MainHand)
        {
            switch (weaponType)
            {
                case WeaponType.Sword:
                    return StandardLogic(MainHand);

                case WeaponType.Axe:
                    return StandardLogic(MainHand);

                case WeaponType.Mace:
                    return StandardLogic(MainHand);

                case WeaponType.Fist:
                    return StandardLogic(MainHand);

                case WeaponType.Polearm:
                    return StandardLogic(MainHand);

                case WeaponType.Dagger:
                    return StandardLogic(MainHand);

                case WeaponType.Shield:
                    return StandardLogic(!MainHand);

                case WeaponType.Staff:
                    return StandardLogic(MainHand); // assuming there are 1h staffs?  there are wands

                case WeaponType.Scythe:
                    return StandardLogic(MainHand);

                case WeaponType.Bow:
                    return StandardLogic(!MainHand);

                case WeaponType.Wand:
                    return StandardLogic(MainHand);

                case WeaponType.Gun:
                    return StandardLogic(MainHand);
                case WeaponType.Crossbow:
                    return StandardLogic(MainHand);

                case WeaponType.Tome:
                    return StandardLogic(MainHand);

                case WeaponType.None:
                    return DrawHolsterAnimationTriggers.NONE;

                default: return DrawHolsterAnimationTriggers.NONE;
            }
        }
    }

    public enum DrawHolsterAnimationTriggers : int
    {
        Unarmed,
        MainHand1,
        MainHand2,
        OffHand1,
        OffHand2,
        Shield,
        Staff,
        Polearm,
        Scythe,
        MixHilts,
        MixBackBack,
        MixHiltBack,
        MixBackHilt,
        NONE
    }

    // tooltip



    public partial class PlayerCharacterControllerMovement
    {

        public battlescripts bs;

        public Vector3 currentTubeUp = Vector3.up;
        //special movements
        [Header("Crouching")]
        public float crouchSpeed = 5f;
        public float crouchAcceleration = 5; // set to maxint for instant speed
        public float crouchDeceleration = 10; // feels best if higher than acceleration
        public KeyCode crouchKey = KeyCode.V;
        public bool crouchKeyPressed;

        [Header("Sneaking")]
        public float sneakSpeed = 5f;
        public float sneakAcceleration = 5; // set to maxint for instant speed
        public float sneakDeceleration = 10; // feels best if higher than acceleration
        public KeyCode sneakKey = KeyCode.I;
        public bool sneakKeyPressed;


        [Header("Crawling")]
        public float crawlSpeed = 5f;
        public float crawlAcceleration = 5; // set to maxint for instant speed
        public float crawlDeceleration = 10; // feels best if higher than acceleration
        public KeyCode crawlKey = KeyCode.B;
        public bool crawlKeyPressed;

        [Header("Walking")]
        public float walkSpeed = 5;
        public float walkAcceleration = 5; // set to maxint for instant speed
        public float walkDeceleration = 10; // feels best if higher than acceleration
        public KeyCode walkKey = KeyCode.K;
        public bool walkKeyPressed;

        [Header("Climbing")]
        public float climbSpeed = 3;
        Collider ladderCollider;
        Collider wallCollider;
        private ScriptableSkill _data;
        [Header("Airborne")]
        float flyingSpeed = 120;
        [Header("AngelMount")]
        float angelflyingSpeed = 150;
        public PlayerMountControl mountcontrol;
        public bool isAngel = false;
        [Header("[-=-[ Enable Double Jump ]-=-]")]
        public bool enableDoubleJump = true;
        [SyncVar] public int doublejump = 0;
        public int doublejumplimit = 1;



        public bool IsANGELMounted()
        {
            return mountcontrol.activeMount != null && mountcontrol.activeMount.health.current > 0 && isAngel;
        }

        public bool EventANGELMounted()
        {
            return IsANGELMounted();
        }

        bool EventCrouchToggle()
        {
            return crouchKeyPressed;
        }
        bool EventSneakToggle()
        {
            // Don't consume here anymore — let ClearKeys() do it at end of tick
            return sneakKeyPressed;
        }

        bool EventCrawlToggle()
        {
            return crawlKeyPressed;
        }

        bool EventWalkToggle()
        {
            return walkKeyPressed;
        }

        bool EventLadderEnter()
        {
            return ladderCollider != null;
        }


        bool EventLadderExit()
        {
            // OnTriggerExit isn't good enough to detect ladder exits because we
            // shouldn't exit as soon as our head sticks out of the ladder collider.
            // only if we fully left it. so check this manually here:
            return ladderCollider != null &&
                   (!ladderCollider.bounds.Intersects(controllerCollider.bounds) ||
                   (UnityEngine.Input.GetAxis("Vertical") < 0 && controller.isGrounded));
        }

        bool EventWallEnter()
        {
            return wallCollider != null;
        }

        bool EventWallExit()
        {
            // OnTriggerExit isn't good enough to detect ladder exits because we
            // shouldn't exit as soon as our head sticks out of the ladder collider.
            // only if we fully left it. so check this manually here:
            return wallCollider != null &&
                   !wallCollider.bounds.Intersects(controllerCollider.bounds);
        }

        /// <summary>
        /// original movestate manipulation
        /// </summary>
        /// <param name="inputDir"></param>
        /// <param name="desiredDir"></param>
        /// <returns></returns>
        /// 




        /*
        public MoveState AdjustSwimming(Vector2 inputDir, Vector3 desiredDir)
        {
        ///collider based swimming.
            Debug.Log("adjust swimming");

            // Check if the left mouse button is being held
            bool isLMBHeld = Input.GetMouseButton(0);

            Vector3 direction = Vector3.zero;

            if (!isLMBHeld)
            {
                // Get movement direction from camera (ignoring vertical component)
                direction = Camera.main.transform.forward * inputDir.y +
                            Camera.main.transform.right * inputDir.x;
                direction.y = 0; // Prevent unintended vertical movement
            }
            else
            {
                // When LMB is held, use the desired direction (based on player input, no camera influence)
                direction = desiredDir;
            }

            // Apply horizontal movement
            moveDir.x = direction.x * swimSpeed;
            moveDir.z = direction.z * swimSpeed;

            if (inWater)
            {
                // Handle vertical movement (Jump & Crouch)
                if (waterCollider != null)
                {
                    float surface = waterCollider.bounds.max.y;
                    float surfaceDirection = surface - controller.bounds.min.y - swimSurfaceOffset;
                    float surfaceDistance = ((surface - swimSurfaceOffset) - transform.position.y);

                    // If the player is close to the surface and not jumping, move downward
                    if (surfaceDistance < 0.25f && !Input.GetButton("Jump") && !EventFalling())
                    {
                        moveDir.y = -2f;
                        return MoveState.SWIMMING; // Return the state here
                    }

                    bool onSurface = surfaceDistance < 0.3f;

                    // Handle breath system (only switch if on or off surface)
                    if (!onSurface)
                        GetComponent<Breath>().Switch(true);
                    else
                        GetComponent<Breath>().Switch(false);

                    // If no input is active
                    if (!UIUtils.AnyInputActive())
                    {
                        if (inputDir.x != 0 || inputDir.y != 0)
                        {
                            // Get direction from camera
                            direction = Camera.main.transform.forward * inputDir.y +
                                        Camera.main.transform.right * inputDir.x;

                            moveDir.y = direction.y * swimSpeed;

                            // If on the surface and not pressing jump or crouch, stay at surface
                            if (onSurface && direction.y > 0 && !Input.GetButton("Jump") && !Input.GetKey(KeyCode.LeftControl))
                                moveDir.y = 0f;
                        }
                        else
                        {
                            // If no input, make the player float lightly when off surface
                            moveDir.y = onSurface ? 0f : swimSpeed * 0.2f;
                        }

                        // Handle jump and dive movement
                        if (Input.GetButton("Jump"))
                            moveDir.y += swimSpeed;
                        else if (Input.GetKey(KeyCode.LeftControl))
                            moveDir.y += -swimSpeed;
                    }
                    else
                    {
                        moveDir.y = onSurface ? 0f : swimSpeed * 0.2f;
                    }
                }
                else
                {
                    moveDir.y = 0; // If no water collider, reset vertical movement
                }
            }

            return MoveState.SWIMMING; // Return the default state after swimming logic
        }

        private bool swimJumped = false;
        private float lastY;
        private float swimVerticalVelocity = 0f;



        public MoveState AdjustSwimming(Vector2 inputDir, Vector3 desiredDir)
        {
            if (EventDied())
            {
                // bMMORPGAddon : SwimflyBasic
                GetComponent<Breath>().Switch(false);
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                // dead no matter what, even if rescale failed
                return MoveState.DEAD;
            }
            // not under water anymore?
            else if (!EventUnderWater())
            {
                // bMMORPGAddon : SwimflyBasic
                GetComponent<Breath>().Switch(false);
                // rescale capsule if possible
                if (controller.TrySetHeight(controller.defaultHeight * 1f, true, true, false))
                {
                    return MoveState.IDLE;
                }
            }

            // QE key rotation
            if (player.IsMovementAllowed())
                RotateWithKeys();

            // move
            moveDir.x = desiredDir.x * swimSpeed;
            moveDir.z = desiredDir.z * swimSpeed;

            // gravitate toward surface
            if (waterCollider != null)
            {
                float surface = waterCollider.bounds.max.y;
                float surfaceDirection = surface - controller.bounds.min.y - swimSurfaceOffset;
                //moveDir.y = surfaceDirection * swimSpeed;
                // bMMORPGAddon : SwimflyBasic
                float surfaceDistance = ((surface - swimSurfaceOffset) - transform.position.y);
                if (surfaceDistance < 0.25f && !UnityEngine.Input.GetButton("Jump") && !EventFalling())
                {
                    moveDir.y = -2f;
                    return MoveState.SWIMMING;
                }
                bool onSurface = surfaceDistance < 0.3f;
                //print("onSurface: " + transform.position.y + " : " + (surface - swimSurfaceOffset) + " : " + ((surface - swimSurfaceOffset) - transform.position.y) + " : " + onSurface);
                if (!onSurface)
                    GetComponent<Breath>().Switch(true);
                else
                    GetComponent<Breath>().Switch(false);

                if (!UIUtils.AnyInputActive())
                {
                    if (inputDir.x != 0 || inputDir.y != 0)
                    {
                        Vector3 direction = Camera.main.transform.forward * inputDir.y +
                                            Camera.main.transform.right * inputDir.x;
                        moveDir.y = direction.y * swimSpeed;

                        // If on surface and not jumping or crouching, stay at surface (do not exit water)
                        // Check direction.y > 0 to be able dive by looking down
                        if (onSurface && direction.y > 0 && !UnityEngine.Input.GetButton("Jump") && !UnityEngine.Input.GetKey(KeyCode.LeftControl))
                            moveDir.y = 0f;
                    }
                    else
                        moveDir.y = onSurface ? 0f : swimSpeed * 0.2f;

                    if (UnityEngine.Input.GetButton("Jump"))
                        moveDir.y += swimSpeed;
                    else if (UnityEngine.Input.GetKey(KeyCode.LeftControl))
                        moveDir.y += -swimSpeed;
                }
                else
                    moveDir.y = onSurface ? 0f : swimSpeed * 0.2f;

            }
            else moveDir.y = 0;

            return MoveState.SWIMMING;
        }



        // --- Helper for checking if fully underwater ---





        public MoveState AdjustMountedSwimming(Vector2 inputDir, Vector3 desiredDir)
        {
            if (EventDied())
            {
                // bMMORPGAddon : SwimflyBasic
                GetComponent<Breath>().Switch(false);
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                // DEAD in any case, even if rescale failed
                return MoveState.DEAD;
            }
            // not under water anymore?
            else if (!EventUnderWater())
            {
                // bMMORPGAddon : SwimflyBasic
                GetComponent<Breath>().Switch(false);
                return MoveState.MOUNTED;
            }
            // dismounted while swimming?
            else if (EventDismounted())
            {
                return MoveState.SWIMMING;
            }



            // move with acceleration (feels better)
            moveDir.x = desiredDir.x * swimSpeed * 10f;
            moveDir.z = desiredDir.z * swimSpeed * 10f;

            // gravitate toward surface
            if (waterCollider != null)
            {
                float surface = waterCollider.bounds.max.y;
                float surfaceDirection = surface - controller.bounds.min.y + mountControl.seatOffsetY - swimSurfaceOffset;
                //moveDir.y = surfaceDirection * swimSpeed;
                // bMMORPGAddon : SwimflyBasic
                float surfaceDistance = ((surface - swimSurfaceOffset) - transform.position.y);
                if (surfaceDistance < 2f && !UnityEngine.Input.GetButton("Jump") && !EventFalling())
                {
                    moveDir.y = -1f;
                    return MoveState.MOUNTED_SWIMMING;
                }
                bool onSurface = surfaceDistance < 2f;
                //print("onSurface: " + transform.position.y + " : " + (surface - swimSurfaceOffset) + " : " + ((surface - swimSurfaceOffset) - transform.position.y) + " : " + onSurface);
                if (!onSurface)
                    GetComponent<Breath>().Switch(true);
                else
                    GetComponent<Breath>().Switch(false);

                if (!UIUtils.AnyInputActive())
                {
                    if (inputDir.x != 0 || inputDir.y != 0)
                    {
                        Vector3 direction = Camera.main.transform.forward * inputDir.y +
                                            Camera.main.transform.right * inputDir.x;
                        moveDir.y = direction.y * swimSpeed;

                        // If on surface and not jumping or crouching, stay at surface (do not exit water)
                        // Check direction.y > 0 to be able dive by looking down
                        if (onSurface && direction.y > 0 && !UnityEngine.Input.GetButton("Jump") && !UnityEngine.Input.GetKey(KeyCode.LeftControl))
                            moveDir.y = 0f;
                    }
                    else
                        moveDir.y = onSurface ? 0f : swimSpeed * 0.2f;

                    if (UnityEngine.Input.GetButton("Jump"))
                        moveDir.y += swimSpeed * 10;
                    else if (UnityEngine.Input.GetKey(KeyCode.LeftControl))
                        moveDir.y += -swimSpeed * 10;
                }
                else
                    moveDir.y = onSurface ? 0f : swimSpeed * 0.2f;
            }
            else moveDir.y = 0;

            return MoveState.MOUNTED_SWIMMING;
        }

        public Vector3 GetDesiredDirectionextended(Vector2 inputDir)
        {

            // The character's transform.forward is the camera's forward direction in this case.
            return transform.forward * inputDir.y + transform.right * inputDir.x;

        }




        public MoveState UpdateMOUNTEDextended(Vector2 inputDir, Vector3 desiredDir)
        {

            bs.CmdToggleCombat(false, false);
            UpdateMOUNTED(inputDir, desiredDir);
            // find mounted speed if mount is still around
            // (it might not be immediately after dismounting, in which case
            //  UpdateMOUNTED gets called one more time until the EventDismounted()
            //  check below)
            float speed = mountControl.activeMount != null
                          ? mountControl.activeMount.speed
                          : runSpeed;

            // move
            moveDir.x = desiredDir.x * speed;
            moveDir.y = ApplyGravity(moveDir.y);
            moveDir.z = desiredDir.z * speed;

            if (EventDied())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                // DEAD in any case, even if rescale failed
                return MoveState.DEAD;
            }
            else if (EventFalling())
            {
                return MoveState.MOUNTED_AIRBORNE;
            }
            else if (EventJumpRequested())
            {
                // start the jump movement into Y dir, go to jumping
                // note: no endurance>0 check because it feels odd if we can't jump
                moveDir.y = jumpSpeed;
                PlayJumpSound();
                return MoveState.MOUNTED_AIRBORNE;
            }
            else if (EventDismounted())
            {
                bs.CmdToggleCombat(true, false);
                return MoveState.IDLE;

            }
            else if (EventUnderWater())
            {
                return MoveState.MOUNTED_SWIMMING;
            }
            else if (EventMounted()) { } // don't care

            return MoveState.MOUNTED;
        }

        public MoveState UpdateMOUNTED_AIRBORNEextended(Vector2 inputDir, Vector3 desiredDir)
        {


            // find mounted speed if mount is still around
            // (it might not be immediately after dismounting, in which case
            //  UpdateMOUNTED gets called one more time until the EventDismounted()
            //  check below)
            float speed = mountControl.activeMount != null
                ? mountControl.activeMount.speed
                : runSpeed;

            // move
            moveDir.x = desiredDir.x * speed;
            // bMMORPGAddon : SwimflyBasic
            if (mountControl.activeMount != null && !mountControl.activeMount.flyingMount)
                moveDir.y = ApplyGravity(moveDir.y);
            moveDir.z = desiredDir.z * speed;

            // bMMORPGAddon : SwimflyBasic
            if (mountControl.activeMount != null && mountControl.activeMount.flyingMount)
            {
                // move
                moveDir.x = desiredDir.x * speed;
                moveDir.y = 0;
                moveDir.z = desiredDir.z * speed;

                if (!UIUtils.AnyInputActive())
                {
                    if (inputDir.x != 0 || inputDir.y != 0)
                    {
                        Vector3 direction = camera.transform.forward * inputDir.y +
                                            camera.transform.right * inputDir.x;
                        moveDir.y = direction.y * swimSpeed;
                    }

                    if (UnityEngine.Input.GetButton("Jump"))
                        moveDir.y += speed;
                    else if (UnityEngine.Input.GetKey(KeyCode.LeftControl))
                        moveDir.y += -speed;
                }
            }

            if (EventDied())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                // DEAD in any case, even if rescale failed
                return MoveState.DEAD;
            }
            else if (EventLanded())
            {
                // apply fall damage only in AIRBORNE->Landed.
                // (e.g. not if we run face forward into a wall with high velocity)
                //ApplyFallDamage();
                PlayLandingSound();
                return MoveState.MOUNTED;
            }
            else if (EventUnderWater())
            {
                return MoveState.MOUNTED_SWIMMING;
            }
            // bMMORPGAddon : SwimflyBasic
            else if (EventDismounted())
            {
                return MoveState.IDLE;
            }
            return MoveState.MOUNTED_AIRBORNE;
        }



        private bool lastGrounded = true;
        private float lastJumpTime = 0f;
        private const float jumpGroundCheckDelay = 0.1f;

        MoveState LandingState() =>
            player.isInvisible ? MoveState.SNEAKING : MoveState.IDLE;

        public MoveState UpdateAIRBORNEextended(Vector2 inputDir, Vector3 desiredDir)
        {
            controller.UpdateGrounded(controller.collisionFlags);
            bool isGrounded = controller.isGrounded;
            bool isFlying = bs.WearingWings && !isGrounded;

            foreach (Animator anim in bs.cachedAnimators)
            {
                if (!anim) continue;
                anim.SetBool("FLYING", isFlying);
                anim.SetBool("OnGround", isGrounded);
            }

            if (EventDied())
            {
                doublejump = 0;
                return MoveState.DEAD;
            }

            if (EventUnderWater())
            {
                if (controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false))
                    return MoveState.SWIMMING;
            }

            if (!bs.WearingWings && enableDoubleJump && UnityEngine.Input.GetButtonDown("Jump"))
            {
                if (isGrounded || doublejump < doublejumplimit)
                {
                    moveDir.y = jumpSpeed;
                    PlayJumpSound();
                    doublejump++;
                    lastJumpTime = Time.time;
                    return MoveState.AIRBORNE;
                }
            }

            if (bs.WearingWings)
            {
                if (player.IsMovementAllowed())
                    RotateWithKeys();

                airborneSteering = false;
                moveDir.x = desiredDir.x * flyingSpeed;
                moveDir.z = desiredDir.z * flyingSpeed;

                bool pressingJump = UnityEngine.Input.GetButton("Jump");
                bool justPressedJump = UnityEngine.Input.GetButtonDown("Jump");
                bool pressingDescend = UnityEngine.Input.GetKey(KeyCode.LeftControl);
                bool isGroundedNow = controller.isGrounded;

                if (isGroundedNow && moveDir.y > 0.5f)
                    moveDir.y = 0f;

                float targetY = 0f;
                if (pressingJump) targetY = flyingSpeed;
                else if (pressingDescend) targetY = -flyingSpeed;

                if (isGroundedNow && justPressedJump)
                    moveDir.y = flyingSpeed * 0.5f;
                else if (!isGroundedNow)
                    moveDir.y = targetY;
                else if (isGroundedNow && !pressingJump)
                    moveDir.y = -2f;

                if (moveDir.y > 0f && controller.collisionFlags.HasFlag(CollisionFlags.Above))
                    moveDir.y = 0f;
                if (moveDir.y < 0f && isGroundedNow)
                    moveDir.y = 0f;

                lastGrounded = isGroundedNow;

                if (isGroundedNow && !pressingJump && !pressingDescend)
                {
                    doublejump = 0;
                    PlayLandingSound();
                    return LandingState(); // ← sneak-aware landing
                }

                return MoveState.AIRBORNE;
            }

            // No wings landing
            if (isGrounded || IsNearGround(0.5f))
            {
                doublejump = 0;
                PlayLandingSound();
                return LandingState(); // ← sneak-aware landing
            }

            return MoveState.AIRBORNE;
        }


        // ✅ Helper method: checks if player is near the ground
        bool IsNearGround(float distance)
        {
            // make sure to set your ground layer mask in inspector or code
            int groundLayerMask = LayerMask.GetMask("Default");
            return Physics.Raycast(transform.position, Vector3.down, distance, groundLayerMask);
        }
        public MoveState UpdateIDLEextended(Vector2 inputDir, Vector3 desiredDir)
        {

            UpdateIDLE(inputDir, desiredDir);

            // move
            // (moveDir.xz can be set to 0 to have an interruption when landing)



            if (EventWalkToggle())
            {
                // rescale capsule

                return MoveState.WALKING;
            }

            else if (EventCrouchToggle())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.5f, true, true, false);
                return MoveState.CROUCHING;
            }
            else if (EventSneakToggle())
            {
                // Shrink capsule same as crouch/crawl if desired, or leave at full height
                controller.TrySetHeight(controller.defaultHeight, true, true, false);
                return MoveState.SNEAKING;
            }
            else if (EventCrawlToggle())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                return MoveState.CRAWLING;
            }
            else if (EventLadderEnter())
            {
                EnterLadder();
                return MoveState.CLIMBING;
            }
            else if (EventMounted())
            {
                return MoveState.MOUNTED;
            }
            else if (EventANGELMounted())
            {
                return MoveState.ANGELMOUNTED;
            }

            else if (EventUnderWater())
            {
                // rescale capsule
                if (controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false))
                {
                    return MoveState.SWIMMING;
                }
            }
            else if (inputDir != Vector2.zero)
            {
                return MoveState.RUNNING;
            }
            else if (EventDismounted()) { } // don't care

            return MoveState.IDLE;
        }

        public MoveState UpdateRUNNINGextended(Vector2 inputDir, Vector3 desiredDir)
        {

            UpdateRUNNING(inputDir, desiredDir);
            // QE key rotation


            // move

            if (EventWalkToggle())
            {
                // rescale capsule

                return MoveState.WALKING;
            }

            else if (EventCrouchToggle())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.5f, true, true, false);
                return MoveState.CROUCHING;
            }
            else if (EventSneakToggle())
            {
                // Shrink capsule same as crouch/crawl if desired, or leave at full height
                controller.TrySetHeight(controller.defaultHeight, true, true, false);
                return MoveState.SNEAKING;
            }
            else if (EventCrawlToggle())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                return MoveState.CRAWLING;
            }
            else if (EventLadderEnter())
            {
                EnterLadder();
                return MoveState.CLIMBING;
            }
            else if (EventMounted())
            {
                return MoveState.MOUNTED;
            }
            else if (EventANGELMounted())
            {
                return MoveState.ANGELMOUNTED;
            }

            else if (EventUnderWater())
            {
                // rescale capsule
                if (controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false))
                {
                    return MoveState.SWIMMING;
                }
            }
            // go to idle after fully decelerating (y doesn't matter)
            else if (moveDir.x == 0 && moveDir.z == 0)
            {
                return MoveState.IDLE;
            }
            else if (EventDismounted()) { } // don't care

            ProgressStepCycle(inputDir, runSpeed);
            return MoveState.RUNNING;
        }




        /// <summary>
        /// modified movestates
        /// </summary>
        /// <param name="inputDir"></param>
        /// <param name="desiredDir"></param>
        /// <returns></returns>


        void EnterLadder()
        {
            // make player look directly at ladder forward. but we also initialize
            // freelook manually already to overwrite the initial rotation, so
            // that in the end, the camera keeps looking at the same angle even
            // though we did modify transform.forward.
            // note: even though we set the rotation perfectly here, there's
            //       still one frame where it seems to interpolate between the
            //       new and the old rotation, which causes 1 odd camera frame.
            //       this could be avoided by overwriting transform.forward once
            //       more in LateUpdate.
            if (isLocalPlayer)
            {
                InitializeFreeLook();
                transform.forward = ladderCollider.transform.forward;
            }
        }

        public MoveState UpdateWALKING(Vector2 inputDir, Vector3 desiredDir)
        {

            RotateWithKeys();

            // move
            moveDir.x = desiredDir.x * walkSpeed;
            moveDir.y = ApplyGravity(moveDir.y);
            moveDir.z = desiredDir.z * walkSpeed;

            if (EventDied())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                return MoveState.DEAD;
            }
            else if (EventSneakToggle())
            {
                // Shrink capsule same as crouch/crawl if desired, or leave at full height
                controller.TrySetHeight(controller.defaultHeight, true, true, false);
                return MoveState.SNEAKING;
            }
            else if (EventWalkToggle())
            {
                if (controller.CanSetHeight(controller.defaultHeight * 1f, true))
                {
                    controller.TrySetHeight(controller.defaultHeight * 1f, true, true, false);
                    return MoveState.IDLE;
                }
            }
            else if (EventFalling())
            {
                return MoveState.AIRBORNE;
            }
            else if (EventJumpRequested())
            {
                // stop crawling when pressing jump key. this feels better than
                // jumping from the crawling state.

                // rescale capsule if possible
                if (controller.CanSetHeight(controller.defaultHeight * 1f, true))
                {
                    controller.TrySetHeight(controller.defaultHeight * 1f, true, true, false);
                    return MoveState.AIRBORNE;
                }
            }
            else if (EventMounted())
            {
                return MoveState.MOUNTED;
            }
            else if (EventANGELMounted())
            {
                return MoveState.ANGELMOUNTED;
            }

            else if (EventCrouchToggle())
            {
                // rescale capsule if possible
                if (controller.CanSetHeight(controller.defaultHeight * 0.5f, true))
                {
                    // limit speed to crouch speed so we don't decelerate from run speed
                    // to crouch speed (hence crouching too fast for a short time)
                    // -> not allowing any speed > crouchspeed also makes speedhack
                    //    protection easier later on.
                    // rescale capsule
                    controller.TrySetHeight(controller.defaultHeight * 0.5f, true, true, false);
                    return MoveState.CROUCHING;
                }
            }
            else if (EventSneakToggle())
            {
                // rescale capsule if possible
                return MoveState.SNEAKING;
            }
            else if (EventCrawlToggle())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                return MoveState.CRAWLING;
            }



            else if (EventUnderWater())
            {
                // rescale capsule
                if (controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false))
                {
                    return MoveState.SWIMMING;
                }
            }

            else if (EventLadderEnter())
            {
                EnterLadder();
                return MoveState.CLIMBING;
            }
            else if (EventDismounted()) { } // don't care

            ProgressStepCycle(inputDir, crawlSpeed);
            return MoveState.WALKING;
        }

        public MoveState UpdateSNEAKING(Vector2 inputDir, Vector3 desiredDir)
        {
            Debug.Log($"In SNEAKING. sneakKeyPressed={sneakKeyPressed}");
            // QE key rotation
            if (player.IsMovementAllowed())
                RotateWithKeys();
            // move
            // move
            float buffedSneak = sneakSpeed * (player.speed / runSpeed);

            // Allow sprinting to boost sneak speed (hold sprint key to move faster while invisible)
            bool hasSprint = player.skills.buffs.Any(b =>
    b.name == "runspeedboost" && b.BuffTimeRemaining() > 0);

            moveDir.x = desiredDir.x * buffedSneak;
            moveDir.y = ApplyGravity(moveDir.y);
            moveDir.z = desiredDir.z * buffedSneak;


            if (EventDied())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                return MoveState.DEAD;
            }
            else if (EventSneakToggle() && !player.isInvisible)
            {
                controller.TrySetHeight(controller.defaultHeight, true, true, false);
                return MoveState.IDLE;
            }
            else if (EventFalling())
            {
                return MoveState.AIRBORNE;
            }
            // In UpdateSNEAKING, change jump handling:
            else if (EventJumpRequested())
            {
                if (controller.CanSetHeight(controller.defaultHeight, true))
                {
                    controller.TrySetHeight(controller.defaultHeight, true, true, false);
                    moveDir.y = jumpSpeed; // ← this was missing
                    return MoveState.AIRBORNE;
                }
            }
            else if (EventMounted())
            {
                return MoveState.MOUNTED;
            }
            else if (EventANGELMounted())
            {
                return MoveState.ANGELMOUNTED;
            }

            else if (EventCrouchToggle())
            {
                // rescale capsule if possible
                if (controller.CanSetHeight(controller.defaultHeight * 1f, true))
                {
                    controller.TrySetHeight(controller.defaultHeight * 1f, true, true, false);
                    return MoveState.CROUCHING;
                }
            }
            else if (EventCrawlToggle())
            {
                // limit speed to crawl speed so we don't decelerate from run speed
                // to crawl speed (hence crawling too fast for a short time)
                // -> not allowing any speed > crawlspeed also makes speedhack
                //    protection easier later on.
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                return MoveState.CRAWLING;
            }

            else if (EventUnderWater())
            {
                // rescale capsule
                if (controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false))
                {
                    return MoveState.SWIMMING;
                }
            }

            else if (EventLadderEnter())
            {
                EnterLadder();
                return MoveState.CLIMBING;
            }
            else if (EventDismounted()) { } // don't care

            // and at the bottom:
            ProgressStepCycle(inputDir, buffedSneak);
            return MoveState.SNEAKING;
        }
        public MoveState UpdateCROUCHING(Vector2 inputDir, Vector3 desiredDir)
        {
            // QE key rotation
            if (player.IsMovementAllowed())
                RotateWithKeys();
            // move
            moveDir.x = desiredDir.x * crouchSpeed;
            moveDir.y = ApplyGravity(moveDir.y);
            moveDir.z = desiredDir.z * crouchSpeed;


            if (EventDied())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                return MoveState.DEAD;
            }
            else if (EventCrouchToggle())
            {
                if (controller.CanSetHeight(controller.defaultHeight * 1f, true))
                {
                    controller.TrySetHeight(controller.defaultHeight * 1f, true, true, false);
                    return MoveState.IDLE;
                }
            }
            else if (EventFalling())
            {
                return MoveState.AIRBORNE;
            }
            else if (EventJumpRequested())
            {
                // stop crouching when pressing jump key. this feels better than
                // jumping from the crouching state.

                // rescale capsule if possible
                if (controller.CanSetHeight(controller.defaultHeight * 1f, true))
                {
                    controller.TrySetHeight(controller.defaultHeight * 1f, true, true, false);
                    return MoveState.IDLE;
                }
            }
            else if (EventMounted())
            {
                return MoveState.MOUNTED;
            }
            else if (EventANGELMounted())
            {
                return MoveState.ANGELMOUNTED;
            }


            else if (EventSneakToggle())
            {

                return MoveState.SNEAKING;

            }
            else if (EventCrawlToggle())
            {
                // limit speed to crawl speed so we don't decelerate from run speed
                // to crawl speed (hence crawling too fast for a short time)
                // -> not allowing any speed > crawlspeed also makes speedhack
                //    protection easier later on.
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                return MoveState.CRAWLING;
            }

            else if (EventUnderWater())
            {
                // rescale capsule
                if (controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false))
                {
                    return MoveState.SWIMMING;
                }
            }

            else if (EventLadderEnter())
            {
                EnterLadder();
                return MoveState.CLIMBING;
            }
            else if (EventDismounted()) { } // don't care

            ProgressStepCycle(inputDir, crouchSpeed);
            return MoveState.CROUCHING;
        }

        public MoveState UpdateCRAWLING(Vector2 inputDir, Vector3 desiredDir)
        {
            // QE key rotation
            if (player.IsMovementAllowed())
                RotateWithKeys();
            // move
            moveDir.x = desiredDir.x * crawlSpeed;
            moveDir.y = ApplyGravity(moveDir.y);
            moveDir.z = desiredDir.z * crawlSpeed;

            if (EventDied())
            {
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                return MoveState.DEAD;
            }
            else if (EventCrawlToggle())
            {
                if (controller.CanSetHeight(controller.defaultHeight * 1f, true))
                {
                    controller.TrySetHeight(controller.defaultHeight * 1f, true, true, false);
                    return MoveState.IDLE;
                }
            }
            else if (EventFalling())
            {
                return MoveState.AIRBORNE;
            }
            else if (EventJumpRequested())
            {
                // stop crawling when pressing jump key. this feels better than
                // jumping from the crawling state.

                // rescale capsule if possible
                if (controller.CanSetHeight(controller.defaultHeight * 1f, true))
                {
                    controller.TrySetHeight(controller.defaultHeight * 1f, true, true, false);
                    return MoveState.IDLE;
                }
            }
            else if (EventMounted())
            {
                return MoveState.MOUNTED;
            }
            else if (EventANGELMounted())
            {
                return MoveState.ANGELMOUNTED;
            }

            else if (EventCrouchToggle())
            {
                // rescale capsule if possible
                if (controller.CanSetHeight(controller.defaultHeight * 0.5f, true))
                {
                    // limit speed to crouch speed so we don't decelerate from run speed
                    // to crouch speed (hence crouching too fast for a short time)
                    // -> not allowing any speed > crouchspeed also makes speedhack
                    //    protection easier later on.
                    // rescale capsule
                    controller.TrySetHeight(controller.defaultHeight * 0.5f, true, true, false);
                    return MoveState.CROUCHING;
                }
            }
            else if (EventSneakToggle())
            {

                return MoveState.SNEAKING;

            }


            else if (EventUnderWater())
            {
                // rescale capsule
                if (controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false))
                {
                    return MoveState.SWIMMING;
                }
            }

            else if (EventLadderEnter())
            {
                EnterLadder();
                return MoveState.CLIMBING;
            }
            else if (EventDismounted()) { } // don't care

            ProgressStepCycle(inputDir, crawlSpeed);
            return MoveState.CRAWLING;
        }

        public MoveState UpdateCLIMBING(Vector2 inputDir, Vector3 desiredDir)
        {
            if (EventDied())
            {
                // player rotation was adjusted to ladder rotation before.
                // let's reset it, but also keep look forward
                transform.rotation = Quaternion.Euler(0, transform.rotation.eulerAngles.y, 0);
                ladderCollider = null;
                // rescale capsule
                controller.TrySetHeight(controller.defaultHeight * 0.25f, true, true, false);
                return MoveState.DEAD;
            }
            // finished climbing?
            else if (EventLadderExit())
            {
                // player rotation was adjusted to ladder rotation before.
                // let's reset it, but also keep look forward
                transform.rotation = Quaternion.Euler(0, transform.rotation.eulerAngles.y, 0);
                ladderCollider = null;
                return MoveState.IDLE;
            }
            else if (EventJumpRequested())
            {
                transform.rotation = Quaternion.Euler(0, transform.rotation.eulerAngles.y, 0);
                ladderCollider = null;
                // rescale capsule if possible
                if (controller.CanSetHeight(controller.defaultHeight * 1f, true))
                {
                    controller.TrySetHeight(controller.defaultHeight * 1f, true, true, false);
                    return MoveState.AIRBORNE;
                }
                return MoveState.AIRBORNE;
            }
            else if (EventMounted())
            {
                return MoveState.MOUNTED;
            }
            else if (EventANGELMounted())
            {
                return MoveState.ANGELMOUNTED;
            }

            else if (EventDismounted()) { } // don't care
                                            // interpret forward/backward movement as upward/downward
                                            // note: NO ACCELERATION, otherwise we would climb really fast when
                                            //       sprinting towards a ladder. and the actual climb feels way too
                                            //       unresponsive when accelerating.
            moveDir.y = inputDir.y * climbSpeed;
            moveDir.x = inputDir.x * climbSpeed;
            moveDir.z = 0;
            // make the direction relative to ladder rotation. so when pressing right
            // we always climb to the right of the ladder, no matter how it's rotated
            //moveDir = ladderCollider.transform.rotation * moveDir;
            moveDir = ladderCollider.transform.rotation * moveDir;
            //transform.rotation = ladderCollider.transform.rotation;
            Debug.DrawLine(transform.position, transform.position + moveDir, Color.yellow, 0.1f, false);


            return MoveState.CLIMBING;
        }






    }




    public partial class PlayerSkills : Skills
    {

        #region Core References & Variables
        // Core components
        public Player player;
        public Animator animator;
        public CharacterController2k controller;
        public battlescripts bs;
        public PlayerCharacterControllerMovement pccm;
        public PlayerMountControl mountControl;

        // Skill systems
        public aoedamageskillstart aoestart;
        public TargetProjectileSkill rapidfire;
        public SmartProjectileSkill apacherockets;

        // State tracking
        private bool isCastingSkill = false;
        private bool isBerserkActive = false;
        private bool useLeftRocket = true;
        private int currentRocketTurret = 0;
        public string currentSkillName = "";
        [SyncVar] private string serverCurrentSkillName = "";
        [SyncVar] private bool serverUseLeftRocket = true;
        [HideInInspector] public Vector3 targetlessSkillPosition;

        // Skill parameters
        public Entity caster;
        public int skillLevel;
        public float dashSpeed = 20f;
        public float dashDuration = 1f;
        public float jumplungeDuration = 0.5f;
        public float gravity = -9.81f;
        public float berserkScaleMultiplier = 2f;
        public Vector3 targetScale = new Vector3(2, 2, 2);
        private Vector3 initialScale = new Vector3(1, 1, 1);
        private Vector3 velocity;

        // Track active coroutines for proper cleanup
        private Dictionary<string, Coroutine> activeCoroutines = new Dictionary<string, Coroutine>();

        // Equipment slot indices for weapons
        private const int PRIMARY_WEAPON_SLOT = 22;
        private const int SECONDARY_WEAPON_SLOT = 23;
        #endregion

        #region Prefabs
        [Header("Effect Prefabs")]
        public GameObject jumplungeprefab;
        public GameObject whirlwindprefab;
        public GameObject uppercutprefab;
        public GameObject deepstabprefab;
        public GameObject jabcomboprefab;
        public GameObject thedrillprefab;
        public GameObject twistingspearprefab;
        public GameObject hammerpunchprefab;
        public GameObject airstrikeprefab;
        public GameObject frontflipprefab;
        public GameObject frontflipwaveprefab;
        public GameObject swingforwardprefab;
        public GameObject firegridprefab;
        public GameObject overheadprefab;
        public GameObject onemilpunchesprefab;
        public GameObject swing2prefab;
        public GameObject critbusterprefab;
        public GameObject critvengprefab;
        public GameObject berserkprefab;
        public GameObject waveoffireprefab;
        public GameObject waveoflightprefab;
        public GameObject holybombprefab;
       
            

           
        [Header("Turret/Rocket References")]
        public Transform playerGunTurret;
        public Transform playerLeftRocket;
        public Transform playerRightRocket;
        public Transform mountGunTurret;
        public Transform mountLeftRocket;
        public Transform mountRightRocket;
        public Transform defaultEffectMount;
        public Transform rocketTurret1;
        public Transform rocketTurret2;
        #endregion

        #region Weapon Type Checking
        /// <summary>
        /// Get weapon type from a specific equipment slot
        /// </summary>
        /// 
        #region Class-Based Skill System

        /// <summary>
        /// Check if player can upgrade/learn a skill WITH class restrictions
        /// Use this instead of CanUpgrade for UI
        /// </summary>
        public bool CanUpgradeWithClassCheck(Skill skill)
        {
            // ✅ Check class restrictions first
            battlescripts classManager = player.GetComponent<battlescripts>();

            if (classManager != null && classManager.currentClass != PlayerClass.None)
            {
                if (!classManager.CanLearnSkill(skill.data))
                {
                    return false; // ❌ Not allowed by class
                }
            }

            // Then check the original requirements
            return CanUpgrade(skill); // Calls the base method
        }

        /// <summary>
        /// Upgrade skill with class check (use this from UI instead of CmdUpgrade)
        /// </summary>
        [Command]
        public void CmdUpgradeWithClassCheck(int skillIndex)
        {
            if ((player.state == "IDLE" || player.state == "MOVING" || player.state == "CASTING") &&
                0 <= skillIndex && skillIndex < player.skills.skills.Count)
            {
                Skill skill = player.skills.skills[skillIndex];

                // Use our class-aware version
                if (CanUpgradeWithClassCheck(skill))
                {
                    // Call the original upgrade command
                    CmdUpgrade(skillIndex);
                }
                else
                {
                    Debug.LogWarning($"Cannot upgrade {skill.name} - class restrictions or requirements not met");
                }
            }
        }

        /// <summary>
        /// Get skills available to learn based on class and level
        /// </summary>
        public List<Skill> GetAvailableSkillsToLearn()
        {
            List<Skill> available = new List<Skill>();
            battlescripts classManager = player.GetComponent<battlescripts>();

            if (classManager == null || classManager.ClassData == null)
                return available;

            // Get class-specific skills at current level
            List<ScriptableSkill> classSkills = classManager.ClassData.GetSkillsAtLevel(level.current);

            foreach (ScriptableSkill skillData in classSkills)
            {
                // Check if not already learned
                if (!HasLearned(skillData.name))
                {
                    Skill skill = new Skill(skillData);
                    if (CanUpgradeWithClassCheck(skill)) // Use class-aware version
                    {
                        available.Add(skill);
                    }
                }
            }

            return available;
        }

        #endregion

        private ScriptableItem.WeaponType GetWeaponTypeInSlot(int slotIndex)
        {
            if (player?.equipment?.slots == null || slotIndex < 0 || slotIndex >= player.equipment.slots.Count)
                return ScriptableItem.WeaponType.None;

            ItemSlot slot = player.equipment.slots[slotIndex];

            if (slot.amount <= 0 || !(slot.item.data is WeaponItem weaponData))
                return ScriptableItem.WeaponType.None;

            return weaponData.weaponType;
        }

        public ScriptableItem.WeaponType GetPrimaryWeaponType() => GetWeaponTypeInSlot(PRIMARY_WEAPON_SLOT);
        public ScriptableItem.WeaponType GetSecondaryWeaponType() => GetWeaponTypeInSlot(SECONDARY_WEAPON_SLOT);

        public bool HasWeaponTypeEquipped(ScriptableItem.WeaponType weaponType)
        {
            return GetPrimaryWeaponType() == weaponType || GetSecondaryWeaponType() == weaponType;
        }

        public bool HasAnyWeaponTypeEquipped(params ScriptableItem.WeaponType[] weaponTypes)
        {
            ScriptableItem.WeaponType primary = GetPrimaryWeaponType();
            ScriptableItem.WeaponType secondary = GetSecondaryWeaponType();

            foreach (var type in weaponTypes)
                if (primary == type || secondary == type)
                    return true;

            return false;
        }

       

       
        #endregion

        #region Skill Configuration
        [Serializable]
        public class SkillConfig
        {
            public string effectName;
            public GameObject effectPrefab;
            public string coroutineName;
            public bool needsRootMotion;
            public bool onlyLocalRootMotion;

            public SkillConfig(string effect = null, GameObject prefab = null, string coroutine = null,
                              bool rootMotion = false, bool localOnly = false)
            {
                effectName = effect;
                effectPrefab = prefab;
                coroutineName = coroutine;
                needsRootMotion = rootMotion;
                onlyLocalRootMotion = localOnly;
            }
        }

        private SkillConfig GetSkillConfig(string skillName)
        {
            return skillName switch
            {
                "spearthrust" => new SkillConfig(),
                "rapidfire" => new SkillConfig(),
                "rapidshot" => new SkillConfig(),
                "3shot" => new SkillConfig(),
                "4shot" => new SkillConfig(),
                "dashforward" => new SkillConfig(),
                "Invisibility" => new SkillConfig(),
                "aoedamageskill" => new SkillConfig("whirlwind", whirlwindprefab),
                "waveoffire" => new SkillConfig("waveoffire", waveoffireprefab),
                "waveoflight" => new SkillConfig("waveoflight", waveoflightprefab),
                "flyingkick" => new SkillConfig("whirlwind", whirlwindprefab, rootMotion: true, localOnly: true),
                "overheadhammerpunch" => new SkillConfig("hammerpunch", hammerpunchprefab, rootMotion: true, localOnly: true),
                "uppercut" => new SkillConfig("uppercut", uppercutprefab, rootMotion: true, localOnly: true),
                "MeteorShower" => new SkillConfig("firegrid", firegridprefab),
                "airstrike" => new SkillConfig("airstrike", airstrikeprefab),
                "swingforward" => new SkillConfig(coroutine: "swingforward", rootMotion: true, localOnly: true),
                "swing2" => new SkillConfig(coroutine: "swing2", rootMotion: true, localOnly: true),
                "helicopter" => new SkillConfig(coroutine: "helicopter", rootMotion: true, localOnly: true),
                "reckless" => new SkillConfig(coroutine: "reckless", rootMotion: true, localOnly: true),
                "deepstab" => new SkillConfig(coroutine: "deepstab", rootMotion: true, localOnly: true),
                "jabcombo" => new SkillConfig(coroutine: "jabcombo", rootMotion: true, localOnly: true),
                "thedrill" => new SkillConfig(coroutine: "thedrill", rootMotion: true, localOnly: true),
                "twistingspear" => new SkillConfig(coroutine: "twistingspear", rootMotion: true, localOnly: true),
                "1millionpunches" => new SkillConfig(coroutine: "onemillionpunch"),
                "frontflip" => new SkillConfig(coroutine: "frontflipSpawn"),
                "frontflipwaveform" => new SkillConfig(coroutine: "frontflipwaveSpawn"),
                "jumplunge" => new SkillConfig(coroutine: "jumplungeSpawn", rootMotion: true, localOnly: true),
                "overhead" => new SkillConfig(coroutine: "overheadSpawn"),
                "criticalvengeance" => new SkillConfig(coroutine: "critvengSpawn"),
                "critbuster" => new SkillConfig(coroutine: "critbustSpawn"),
                "Berserk" => new SkillConfig(coroutine: "BerserkSpawn"),
                _ => null
            };
        }
        #endregion

        #region Turret System


        public override Transform effectMount
        {
            get
            {
                if (player != null && player.mountControl.IsMounted() && player.mountControl.activeMount != null)
                {
                    MountSkills mountSkills = player.mountControl.activeMount.GetComponent<MountSkills>();
                    if (mountSkills != null)
                        return mountSkills.effectMount;
                }

                if (!string.IsNullOrEmpty(currentSkillName) && currentSkillName.ToLower().Contains("rocket"))
                    return currentRocketTurret == 0 ? rocketTurret1 : rocketTurret2;

                return defaultEffectMount;
            }
        }

        public Transform GetActiveGunTurret()
        {
            if (IsMounted())
                return mountGunTurret != null ? mountGunTurret : effectMount;
            return playerGunTurret != null ? playerGunTurret : effectMount;
        }

        public Transform GetNextRocketTurret()
        {
            Transform selected;
            if (IsMounted())
            {
                selected = useLeftRocket ?
                    (mountLeftRocket ?? effectMount) :
                    (mountRightRocket ?? effectMount);
            }
            else
            {
                selected = useLeftRocket ?
                    (playerLeftRocket ?? effectMount) :
                    (playerRightRocket ?? effectMount);
            }

            useLeftRocket = !useLeftRocket;
            return selected;
        }

        public Transform GetTurretByType(TurretType type) // Should use the global enum
        {
            bool mounted = IsMounted();
            return type switch
            {
                TurretType.Gun => mounted ? (mountGunTurret ?? effectMount) : (playerGunTurret ?? effectMount),
                TurretType.LeftRocket => mounted ? (mountLeftRocket ?? effectMount) : (playerLeftRocket ?? effectMount),
                TurretType.RightRocket => mounted ? (mountRightRocket ?? effectMount) : (playerRightRocket ?? effectMount),
                _ => effectMount
            };
        }

        public bool IsMounted()
        {
            return player != null && player.mountControl.IsMounted() && player.mountControl.activeMount != null;
        }
        #endregion

        #region Core Update & Casting
        public void Update()
        {
            if (isServer)
                CleanupBuffs();
            int skillIndex = player.skills.currentSkill;

            if (player.state == "CASTING" && !isCastingSkill)
            {
                if (skillIndex >= 0 && skillIndex < player.skills.skills.Count)
                {
                    Skill skill = player.skills.skills[skillIndex];
                    StartCastextended(skill);
                    isCastingSkill = true;
                }
            }
            else if (player.state != "CASTING" && isCastingSkill)
            {
                ResetAllAnimations();
                isCastingSkill = false;
            }

            // ✅ Safety: Force disable root motion if stuck and not casting
            if (player.state != "CASTING" && animator.applyRootMotion)
            {
                animator.applyRootMotion = false;
            }
        }

        private void ResetAllAnimations()
        {
            string[] animBools = {
            "weapontoss", "rapidfire", "swing2", "dashforward", "Invisibility",
            "aoedamageskill", "overheadhammerpunch", "flyingkick", "uppercut",
            "MeteorShower", "swingforward", "1millionpunches", "frontflip",
            "jumplunge", "overhead", "criticalvengeance", "critbuster", "Berserk",
            "3shot", "4shot", "deepstab", "thedrill", "twistingspear", "airstrike",
            "helicopter", "spearthrust", "jabcombo", "rapidshot", "reckless", "frontflipwave",
            ""
        };





            foreach (string animBool in animBools)
                animator.SetBool(animBool, false);
        }

        [Server]
        void StartCastextended(Skill skill)
        {
            serverCurrentSkillName = skill.name;

            

            // Get skill configuration
            SkillConfig config = GetSkillConfig(skill.name);
            if (config == null)
            {
                Debug.LogWarning($"No configuration found for skill: {skill.name}");
                RpcCancelSkill();
                return;
            }

            // Execute skill
            ExecuteSkill(skill.name, config);
        }

        // Add this new RPC to cancel invalid skills
        [ClientRpc]
        void RpcCancelSkill()
        {
            ResetAllAnimations();
            isCastingSkill = false;
            animator.applyRootMotion = false;
        }

        private void ExecuteSkill(string skillName, SkillConfig config)
        {
            // Apply root motion if needed
            if (config.needsRootMotion)
            {
                if (!config.onlyLocalRootMotion || isLocalPlayer)
                    animator.applyRootMotion = true;
            }

            // Spawn effect if needed
            if (!string.IsNullOrEmpty(config.effectName) && config.effectPrefab != null)
            {
                Vector3 effectPos = ((PlayerSkills)player.skills).transform.position + Vector3.up * 1.5f;
                RpcSpawnEffect(config.effectName, effectPos);
            }

            // Start coroutine if needed
            if (!string.IsNullOrEmpty(config.coroutineName))
            {
                RpcStartCoroutine(config.coroutineName);
            }

            // Execute skill-specific methods
            switch (skillName)
            {
                case "rapidfire":
                    StartSkillCoroutine("rapidfire", rapidfireAttack());
                    break;

                case "rapidshot":
                case "3shot":
                case "4shot":
                    StartSkillCoroutine("rapidshot", rapidfireAttack());
                    break;

                case "swing2":
                    applyswing2();
                    break;

                case "dashforward":
                    CmdDashForward(); // Only call the command, don't start locally
                    break;

                case "airstrike":
                    // THIS WAS EMPTY! Add your airstrike logic:
                    StartSkillCoroutine("airstrike", aoeAttack()); // Or whatever it should do
                    break;

                case "Invisibility":
                    applyinvisibility();
                    break;

                case "aoedamageskill":
                    StartSkillCoroutine("aoe", aoeAttack());
                    break;

                case "thedrill":
                    applythedrill();
                    break;
                case "helicopter":
                    applyhelicopter();
                    break;

                case "deepstab":
                    StartSkillCoroutine("deepstab", deepstab());
                    break;

                case "twistingspear": // Fixed typo from "twisitngspear"
                    StartSkillCoroutine("twistingspear", twistingspearAttack());
                    break;

                case "flyingkick":
                    StartSkillCoroutine("flyingkick", flyingkickAttack());
                    break;
                
                case "jabcombo":
                    StartSkillCoroutine("jabcombo", jabcombo());
                    break;
                case "overheadhammerpunch":
                    applyoverheadhammerpunch();
                    break;

                case "uppercut":
                    applyuppercut();
                    break;

                case "swingforward":
                    applyswingforward();
                    break;

                

                case "1millionpunches":
                    StartSkillCoroutine("onemil", onemilAttack());
                    break;

               

                case "jumplunge":
                    applyjumplunge();
                    break;

                case "overhead":
                    applyoverhead();
                    break;

                case "criticalvengeance":
                    applycritveng();
                    break;

                case "critbuster":
                    applycritbust();
                    break;

                case "Berserk":
                    applyberserk();
                    break;

                default:
                    Debug.LogWarning($"No execution handler for skill: {skillName}");
                    break;
            }
        }

        [ClientRpc]
        void RpcSpawnEffect(string effectName, Vector3 position)
        {
            GameObject prefab = effectName switch
            {
                "whirlwind" => whirlwindprefab,
                "firegrid" => firegridprefab,
                "hammerpunch" => hammerpunchprefab, // TODO: Add proper prefab
                "uppercut" => uppercutprefab,    // TODO: Add proper prefab
                "waveoffire" => waveoffireprefab,    // TODO: Add proper prefab
                "waveoflight" => waveoflightprefab,    // TODO: Add proper prefab
                _ => null
            };

            if (prefab != null)
                Instantiate(prefab, position, Quaternion.identity, player.transform);
            else
                Debug.LogError($"RpcSpawnEffect: prefab for {effectName} is null!");
        }

        [ClientRpc]
        void RpcStartCoroutine(string methodName)
        {
            StartCoroutine(methodName);
        }
        #endregion

        #region Coroutine Management
        private void StartSkillCoroutine(string key, IEnumerator routine)
        {
            StopSkillCoroutine(key);
            activeCoroutines[key] = StartCoroutine(routine);
        }

        private void StopSkillCoroutine(string key)
        {
            if (activeCoroutines.ContainsKey(key) && activeCoroutines[key] != null)
            {
                StopCoroutine(activeCoroutines[key]);
                activeCoroutines.Remove(key);
            }
        }
        #endregion

        #region Attack Coroutines
        // Generic multi-hit attack pattern
        private IEnumerator MultiHitAttack(System.Action<Entity, int> attackMethod, float[] delays)
        {
            foreach (float delay in delays)
            {
                yield return new WaitForSeconds(delay);
                attackMethod?.Invoke(caster, skillLevel);
            }
        }

        // Swing attacks
        

        IEnumerator swingAttack()
        {
            float[] delays = { 0.5f, 1f, 0.5f, 0.75f };
            yield return MultiHitAttack(aoestart.swingcast, delays);
        }
       
        IEnumerator overheadAttack()
        {
            float[] delays = { 0.25f, 0.5f, 1f };
            yield return MultiHitAttack(aoestart.overheadcast, delays);
        }

        // Rapid fire attacks
        IEnumerator rapidfireAttack()
        {
            for (int i = 0; i < 6; i++)
            {
                rapidfire.Apply(caster, skillLevel);
                yield return new WaitForSeconds(0.1f);
            }
        }

        IEnumerator apacherocketsAttack()
        {
            for (int i = 0; i < 5; i++)
            {
                apacherockets.Apply(caster, skillLevel);
                yield return new WaitForSeconds(0.1f);
            }
        }

        IEnumerator onemilAttack()
        {
            float[] delays = { 0.25f, 0.25f, 0.25f, 0.25f, 0.25f, 0.25f };
            yield return MultiHitAttack(aoestart.onemil, delays);
        }
        IEnumerator jabAttack()
        {
            float[] delays = { 0.25f, 0.25f, 0.25f, 0.25f, 0.25f, 0.25f };
            yield return MultiHitAttack(aoestart.jabattack, delays);
        }

        // AOE/Cyclone attacks
        IEnumerator aoeAttack()
        {
            for (int i = 0; i < 3; i++)
            {
                aoestart.cyclonecast(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }
        }

        IEnumerator firebomb()
        {
            for (int i = 0; i < 3; i++)
            {
                aoestart.firebomb(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }
        }
        IEnumerator waveoflight()
        {
            for (int i = 0; i < 3; i++)
            {
                aoestart.waveoflight(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }
        }

        IEnumerator flyingkickAttack()
        {
            if (isLocalPlayer)
                animator.applyRootMotion = true;
            
            for (int i = 0; i < 6; i++)
            {
                aoestart.cyclonecast(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }

            animator.applyRootMotion = false;
        }

        IEnumerator jabcombo()
        {
            if (isLocalPlayer)
                animator.applyRootMotion = true;

            for (int i = 0; i < 6; i++)
            {
                aoestart.jabcombo(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }

            animator.applyRootMotion = false;
        }
        
        IEnumerator deepstab()
        {
            if (isLocalPlayer)
                animator.applyRootMotion = true;

            for (int i = 0; i < 6; i++)
            {
                aoestart.deepstab(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }

            animator.applyRootMotion = false;
        }

        IEnumerator reckless()
        {
            if (isLocalPlayer)
                animator.applyRootMotion = true;

            for (int i = 0; i < 6; i++)
            {
                aoestart.reckless(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }

            animator.applyRootMotion = false;
        }
        IEnumerator twistingspearAttack()
        {
            if (isLocalPlayer)
                animator.applyRootMotion = true;

            for (int i = 0; i < 6; i++)
            {
                aoestart.twistingspear(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }

            animator.applyRootMotion = false;
        }


        IEnumerator thedrill()
        {
            if (isLocalPlayer)
                animator.applyRootMotion = true;
            yield return new WaitForSeconds(1.75f);
            // 🎯 Jump back (frames 105-125)
            float elapsed = 0f;
            float jumpBackSpeed = 4f;
            float jumpBackDuration = 0.2f;
            while (elapsed < jumpBackDuration && player.state == "CASTING")
            {
                controller.Move(-transform.forward * jumpBackSpeed * Time.deltaTime);
                elapsed += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.05f);
            // 🚀 Lunge forward (frames 130-150)
            elapsed = 0f;
            float lungeSpeed = 8f;
            float lungeDuration = 0.2f;
            while (elapsed < lungeDuration && player.state == "CASTING")
            {
                controller.Move(transform.forward * lungeSpeed * Time.deltaTime);
                elapsed += Time.deltaTime;
                yield return null;
            }
            for (int i = 0; i < 6; i++)
            {
                aoestart.thedrill(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }
            animator.applyRootMotion = false;
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator helicopter()
        {
            if (isLocalPlayer)
                animator.applyRootMotion = true;

            yield return new WaitForSeconds(2.11f); // ← Adjust based on your cast time

            // 🚀 Lunge forward (frames 105-150)
            float elapsed = 0f;
            float lungeSpeed = 8f;
            float lungeDuration = .45f;
            while (elapsed < lungeDuration && player.state == "CASTING")
            {
                controller.Move(transform.forward * lungeSpeed * Time.deltaTime);
                elapsed += Time.deltaTime;
                yield return null;
            }

            for (int i = 0; i < 6; i++)
            {
                aoestart.helicopter(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }

            animator.applyRootMotion = false;
            yield return new WaitForSeconds(0.5f);
        }

        #endregion

        #region Movement Skills
        // Fixed dash command:
        [Command]
        void CmdDashForward()
        {
            if (player.health.current <= 0) return;

            // Start on server
            StartCoroutine(PerformDash());

            // Tell all clients (including owner)
            RpcDashForwardAllClients();
        }

        [ClientRpc] // Changed from includeOwner = false
        void RpcDashForwardAllClients()
        {
            if (!isServer) // Don't run twice on server
                StartCoroutine(PerformDash());
        }

        IEnumerator PerformDash()
        {
            bs.isDashing = true;
            Vector3 dashDir = transform.forward;
            float dashDistance = 18f;
            float dashSpeed = 25f;
            float dashDuration = dashDistance / dashSpeed;
            float elapsed = 0f;

            while (elapsed < dashDuration)
            {
                Vector3 dashMove = dashDir * dashSpeed * Time.fixedDeltaTime;
                dashMove.y = 0f; // ✅ No arc — pure horizontal movement
                controller.Move(dashMove);
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            bs.isDashing = false;
        }

        IEnumerator jumplunge()
        {
            yield return new WaitForSeconds(1f);
            aoestart.jumplunge(caster, skillLevel);
        }

        IEnumerator jumplungetimer()
        {
            yield return new WaitForSeconds(0.5f);

            // Get target position (use skill target or targetless position)
            Vector3 targetPos;
            if (player.target != null && player.target is Entity targetEntity)
            {
                targetPos = targetEntity.transform.position;
            }
            else
            {
                targetPos = targetlessSkillPosition;
            }

            // Calculate direction and distance
            Vector3 startPos = transform.position;
            Vector3 direction = (targetPos - startPos).normalized;
            float totalDistance = Vector3.Distance(startPos, targetPos);

            // Flight parameters
            float flightSpeed = Mathf.Max(dashSpeed * 2, totalDistance / jumplungeDuration); // Scale speed to distance
            float elapsed = 0f;
            float maxFlightTime = Mathf.Max(jumplungeDuration, totalDistance / dashSpeed); // Don't take too long

            // Arc height (jump up in the middle of the flight)
            float arcHeight = 3f;

            while (elapsed < maxFlightTime)
            {
                float progress = elapsed / maxFlightTime;

                // Calculate horizontal movement
                Vector3 horizontalMove = direction * flightSpeed * Time.deltaTime;

                // Calculate vertical arc (parabola - peaks in middle)
                float arcProgress = 4f * progress * (1f - progress); // Peaks at 0.5, returns to 0
                velocity.y = arcHeight * arcProgress;

                // Move character
                controller.Move(horizontalMove + Vector3.up * velocity.y * Time.deltaTime);

                // Stop if we're close enough to target
                if (Vector3.Distance(transform.position, targetPos) < 1f)
                    break;

                elapsed += Time.deltaTime;
                yield return null;
            }

            animator.applyRootMotion = false;
        }

        IEnumerator overheadtimer()
        {
            yield return new WaitForSeconds(0.5f);
            float elapsed = 0f;

            while (elapsed < jumplungeDuration)
            {
                if (!controller.isGrounded)
                    velocity.y += gravity * Time.deltaTime;
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        IEnumerator invisibilitytimer()
        {
            yield return new WaitForSeconds(30f);
        }
        #endregion

        #region Spawn Effects
        IEnumerator swingforward()
        {
            yield return new WaitForSeconds(1.25f);
            Instantiate(swingforwardprefab, player.transform.position + Vector3.up * 0.5f,
                       Quaternion.identity, player.transform);
        }

        IEnumerator swing2()
        {
            yield return new WaitForSeconds(1.25f);
            Instantiate(swing2prefab, player.transform.position + Vector3.up * 0.5f,
                       Quaternion.identity, player.transform);
        }
        

        IEnumerator overheadhammerpunch()
        {
            if (isLocalPlayer)
                animator.applyRootMotion = true;
            pccm.gravityMultiplier = .5f;
            yield return new WaitForSeconds(1.25f); // ← Adjust based on your cast time

            // 🚀 Lunge forward (frames 105-150)
            float elapsed = 0f;
            float lungeSpeed = 8f;
            float lungeDuration = .45f;
            while (elapsed < lungeDuration && player.state == "CASTING")
            {
                controller.Move(Vector3.up * 10f * Time.deltaTime);
                elapsed += Time.deltaTime;
                yield return null;
            }

            for (int i = 0; i < 6; i++)
            {
                aoestart.overheadcast(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }

            animator.applyRootMotion = false;
            yield return new WaitForSeconds(0.5f);
            pccm.gravityMultiplier = 2f;
        }

        IEnumerator uppercut()
        {
            if (isLocalPlayer)
                animator.applyRootMotion = true;
            pccm.gravityMultiplier = .5f;
            yield return new WaitForSeconds(.05f); // ← Adjust based on your cast time

            // 🚀 Lunge forward (frames 105-150)
            float elapsed = 0f;
            float lungeSpeed = 8f;
            float lungeDuration = .45f;
            while (elapsed < lungeDuration && player.state == "CASTING")
            {
                controller.Move(Vector3.up * 8f * Time.deltaTime);
                elapsed += Time.deltaTime;
                yield return null;
            }

            for (int i = 0; i < 6; i++)
            {
                aoestart.uppercut(caster, skillLevel);
                yield return new WaitForSeconds(0.2f);
            }

            animator.applyRootMotion = false;
            yield return new WaitForSeconds(0.5f);
            pccm.gravityMultiplier = 2f;
        }

        IEnumerator onemillionpunch()
        {
            yield return new WaitForSeconds(0.25f);
            Vector3 spawnPos = player.transform.position + Vector3.up * 0.5f + player.transform.forward * 5f;
            GameObject instance = Instantiate(onemilpunchesprefab, spawnPos, player.transform.rotation, player.transform);
            Destroy(instance, 3f);
        }

        IEnumerator frontflipSpawn()
        {
            yield return new WaitForSeconds(1.25f);
            Instantiate(frontflipprefab, transform.position + Vector3.up, transform.rotation);
        }

        IEnumerator frontflipwaveSpawn()
        {
            yield return new WaitForSeconds(1.25f);
            Instantiate(frontflipwaveprefab, transform.position + Vector3.up, transform.rotation);
        }

        IEnumerator jumplungeSpawn()
        {
            yield return new WaitForSeconds(1.25f);
            Instantiate(jumplungeprefab, transform.position, transform.rotation);
        }

        IEnumerator overheadSpawn()
        {
            yield return new WaitForSeconds(1.75f);
            Vector3 spawnPos = transform.position + transform.forward * 3f;
            Instantiate(overheadprefab, spawnPos, transform.rotation);
        }

        IEnumerator critvengSpawn()
        {
            GameObject instance = Instantiate(critvengprefab, player.transform.position,
                                             player.transform.rotation, player.transform);
            Destroy(instance, 5f);
            yield return null;
        }

        IEnumerator critbustSpawn()
        {
            GameObject instance = Instantiate(critbusterprefab, player.transform.position,
                                             player.transform.rotation, player.transform);
            Destroy(instance, 5f);
            yield return null;
        }

        IEnumerator BerserkSpawn()
        {
            if (isBerserkActive)
                yield break;

            isBerserkActive = true;
            player.transform.localScale = initialScale;
            Vector3 targetScale = initialScale * berserkScaleMultiplier;

            yield return SmoothScale(player.transform, initialScale, targetScale, 1f);
            yield return new WaitForSecondsRealtime(15f);
            yield return SmoothScale(player.transform, targetScale, initialScale, 1f);

            player.transform.localScale = initialScale;
            isBerserkActive = false;
        }

        IEnumerator SmoothScale(Transform target, Vector3 from, Vector3 to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                target.localScale = Vector3.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            target.localScale = to;
        }
        #endregion

        #region Buff Duration Timers
        IEnumerator Berserk()
        {
            yield return new WaitForSeconds(15f);
            isBerserkActive = false;
        }

        IEnumerator CritBust()
        {
            yield return new WaitForSeconds(15f);
        }

        IEnumerator CritVeng()
        {
            yield return new WaitForSeconds(15f);
        }

        public void StartBerserk() => StartCoroutine(Berserk());
        public void EndBerserk() => StopSkillCoroutine("berserk");

        public void StartCritBust() => StartCoroutine(CritBust());
        public void EndCritBust() => StopSkillCoroutine("critbust");

        public void StartCritVeng() => StartCoroutine(CritVeng());
        public void EndCritVeng() => StopSkillCoroutine("critveng");
        #endregion

        #region Apply Methods
        public void applyswingforward()
        {
            StartSkillCoroutine("swing", swingAttack());
            SetRootMotion(true, true);
            StartCoroutine(DisableRootMotionAfter(4f));
        }
        

        public void applyswing2()
        {
            StartSkillCoroutine("swing2", swing2());
            SetRootMotion(true, true);
            StartCoroutine(DisableRootMotionAfter(3f));
        }
        public void applyhelicopter()
        {
            StartSkillCoroutine("helicopter", helicopter());
            SetRootMotion(true, true);
            StartCoroutine(DisableRootMotionAfter(3f));
        }

        public void applythedrill()
        {
            StartSkillCoroutine("thedrill", thedrill());
            SetRootMotion(true, true);
            StartCoroutine(DisableRootMotionAfter(3f));
        }
        public void applyoverheadhammerpunch()
        {
            StartSkillCoroutine("overheadhammerpunch", overheadhammerpunch());
            SetRootMotion(true, true);
            StartCoroutine(DisableRootMotionAfter(1.25f));
        }
        public void applyuppercut()
        {
            StartSkillCoroutine("uppercut", uppercut());
            SetRootMotion(true, true);
            StartCoroutine(DisableRootMotionAfter(.5f));
        }
        public void applyreckless()
        {
            StartSkillCoroutine("reckless", reckless());
            SetRootMotion(true, true);
            StartCoroutine(DisableRootMotionAfter(3f));
        }

        public void applydeepstab()
        {
            StartSkillCoroutine("deepstab", deepstab());
            SetRootMotion(true, true);
            StartCoroutine(DisableRootMotionAfter(3f));
        }


        public void applycritbust()
        {
            StartCoroutine(CritBust());
        }

        public void applycritveng()
        {
            StartCoroutine(CritVeng());
        }

        public void applyberserk()
        {
            StartCoroutine(Berserk());
        }

        public void applyoverhead()
        {
            StartSkillCoroutine("overhead", overheadAttack());
            StartCoroutine(overheadtimer());
        }

        public void applyinvisibility()
        {
            StartCoroutine(invisibilitytimer());
        }

        public void applyjumplunge()
        {
            SetRootMotion(true, true);
            StartSkillCoroutine("jumplunge", jumplunge());
            StartCoroutine(jumplungetimer());
        }

        // Helper methods
        private void SetRootMotion(bool enabled, bool localOnly = false)
        {
            if (!localOnly || isLocalPlayer)
                animator.applyRootMotion = enabled;
        }

        private IEnumerator DisableRootMotionAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            animator.applyRootMotion = false;
        }
        #endregion

        #region Utility
        public Vector3 GetVelocity() => velocity;
        #endregion
       

    }
    


    //MOUNTED COMBAT!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
    //!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
    //!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
    //!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!

    public partial class Player : Entity
    {
        [Header("Camera")]
        public Camera portraitCam; // must be here, at class level
        
        [SyncVar] public string characterId;
        [SyncVar] public long thismatchpks;
        [SyncVar] public long thismatchdeaths;
        [SyncVar] public int totalDeaths;
        [SyncVar] public int totalPlayerKills;
        [SyncVar] public int totalGoonKills;
        [SyncVar] public int totalBossKills;
        [SyncVar] public int rank;
        [SyncVar] public long redkill;
        [SyncVar] public long bluekill;
        [SyncVar] public long whitekill;
        [SyncVar] public long blackkill;
        [HideInInspector]
        public bool statsLoaded = false;
        public HashSet<Entity> countedKills = new HashSet<Entity>();
        static string dbPath;
        public DateTime sentAt;
        public battlescripts bs;
        public SyncList<MailMessage> mailbox = new SyncList<MailMessage>();
        [HideInInspector]
        [SyncVar]
        public BobberAttractor currentBobber;
        [SyncVar]
        public Vector3 mouseHitPosition;
        public Transform fishingRodTip;
        [SyncVar] public ulong id;

        private BoidScript fish;
        [HideInInspector] public bool reeling = false;

        [HideInInspector, SyncVar] public Vector3 lastTargetlessPosition = Vector3.zero;
        private float lastMouseSyncTime = 0f;
        private const float MOUSE_SYNC_INTERVAL = 0.05f; // Sync 20 times per second

        // Add this SyncVar near the top of your Player class with other SyncVars
        public PlayerClass currentClass;
        public List<PlayerClassData> availableClasses;
        private PlayerClassData _cachedClassData;

        public PlayerClassData ClassData
        {
            get
            {
                if (_cachedClassData == null || _cachedClassData.classType != currentClass)
                    _cachedClassData = availableClasses.FirstOrDefault(c => c.classType == currentClass);
                return _cachedClassData;
            }
        }
        

        // BETTER APPROACH: Combine the mouse position and skill usage in one Command
        [Command]
        public void CmdUseSkillWithMousePosition(int skillIndex, Vector3 mouseWorldPos)
        {
            // Save it on the server immediately
            lastTargetlessPosition = mouseWorldPos;

            Debug.Log($"[Server] Using skill {skillIndex} at mouse pos {mouseWorldPos}");

            // Call your existing skill system
            ((PlayerSkills)skills).TryUse(skillIndex);
        }

        // Keep this for backwards compatibility if needed
        [Command]
        public void CmdSetTargetlessPosition(Vector3 position)
        {
            lastTargetlessPosition = position;
            Debug.Log($"[Player] Server received mouse position: {position}");
        }

        // Add this helper method to get mouse world position
        // IMPORTANT: This should ONLY be called on the client!
        public Vector3 GetMouseWorldPosition()
        {
            // Safety check - don't run on dedicated server
            if (Camera.main == null)
            {
                Debug.LogWarning("[Player] Camera.main is null! Are you calling this on a dedicated server?");
                return transform.position + transform.forward * 1000f;
            }

            Ray ray = Camera.main.ScreenPointToRay(UnityEngine.Input.mousePosition);
            RaycastHit hit;

            // Raycast to find where mouse is pointing in world
            if (Physics.Raycast(ray, out hit, 1000f, ~0, QueryTriggerInteraction.Ignore))
            {
                Debug.Log($"[Player] Mouse raycast hit: {hit.point} on {hit.collider.name}");
                return hit.point;
            }

            // If no hit, project forward from camera
            Vector3 fallback = ray.origin + ray.direction * 1000f;
            Debug.Log($"[Player] Mouse raycast missed, using fallback: {fallback}");
            return fallback;
        }// Add these to your Player.cs class:










        // Optional: Add more stats here
        [SyncVar] public int goldEarned;
        [Command]
        public void CmdPauseNpc(NetworkIdentity npcNetId, bool pause)
        {
            if (npcNetId == null) return;

            var controller = npcNetId.GetComponent<CombatPatrolController>();
            if (controller == null) return;

            controller.SetNpcPauseServer(pause);
        }

        public void OnInventorySlotChanged(SyncList<ItemSlot>.Operation op, int index, ItemSlot oldSlot, ItemSlot newSlot)
        {
            battlescripts bs = GetComponent<battlescripts>();
            if (bs != null && newSlot.amount > 0)
                bs.AddCostumeHash(newSlot.item.data.name.GetStableHashCode());
        }

        [Command]
        public void CmdResetMyDPS()
        {
            // Server validates that the player is resetting their OWN meter
            // 'name' here refers to this player's name, which is secure
            DPSMeter.Instance?.ResetPlayerDPS(name);
            Debug.Log($"Player {name} requested DPS reset");
        }
        IEnumerator RegisterIDAndLoadStats()
        {
            while (id == 0)
                yield return null;

            while (LeaderboardManager.instance == null)
                yield return null; // wait until singleton is initialized

            LeaderboardManager.instance.EnsurePlayerHasCharacterId(this);

            MyDatabases.singleton.LoadPlayerStats(this);
            statsLoaded = true;

            Debug.Log($"[SERVER] Loaded stats for {name}, SteamID: {id}, characterId: {characterId}");
        }



        [Command]
        public void CmdRegisterID(ulong steamIdValue)
        {
            id = steamIdValue;
            Debug.Log($"[SERVER] CmdRegisterID received for {name}: {steamIdValue}");
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            StartCoroutine(RegisterIDAndLoadStats());

            if (combat != null)
            {
                combat.onKilledEnemy.AddListener(OnKilledEnemy_UpdateLeaderboard);
            }

            // Clear the kill tracking periodically to prevent memory buildup
            InvokeRepeating(nameof(ClearKillTracking), 60f, 60f);
        }
        [Server]
        void OnKilledEnemy_UpdateLeaderboard(Entity victim)
        {
            if (victim == null || victim.health.current > 0 || countedKills.Contains(victim))
                return;

            countedKills.Add(victim);

            // Stats / leaderboard
            RegisterKill(victim);

            // EXP
            GetComponent<PlayerSkills>()?.OnKilledEnemy(victim);
        }

        [Server]
        void ClearKillTracking()
        {
            // Remove any destroyed entities and clear old entries
            countedKills.RemoveWhere(e => e == null);

            // Optional: if the set gets too large, clear it entirely
            if (countedKills.Count > 1000)
            {
                countedKills.Clear();
            }
        }




        [Server]
        public void AddPlayerKill()
        {
            totalPlayerKills++;
            SavePlayerStats();
        }

        [Server]
        public void AddMonsterKill()
        {
            totalGoonKills++;
            SavePlayerStats();
        }

        [Server]
        public void AddBossKill()
        {
            totalBossKills++;
            SavePlayerStats();
        }

        [Server]
        public void AddRank()
        {
            rank++;
            SavePlayerStats();
        }

        [Server]
        public void AddGold(int amount)
        {
            goldEarned += amount;
            SavePlayerStats();
        }

        // Helper method
        [Server]
        public int CalculateRank()
        {
            // Get total kills for this player
            int myTotalKills = totalPlayerKills + totalGoonKills + totalBossKills;

            // Count how many players have MORE kills than this player
            int playersAhead = 0;

            foreach (Player other in Player.onlinePlayers.Values)
            {
                if (other != this)
                {
                    int theirKills = other.totalPlayerKills + other.totalGoonKills + other.totalBossKills;
                    if (theirKills > myTotalKills)
                    {
                        playersAhead++;
                    }
                }
            }

            // Rank is playersAhead + 1 (1st place = rank 1)
            return playersAhead + 1;
        }

        [Server]
        void SavePlayerStats()
        {
            if (!statsLoaded) return;

            // Update rank before saving
            rank = CalculateRank();

            MyDatabases.singleton.SavePlayerStatsSafe(this);
        }



        [Server]
        public void RegisterKill(Entity victim)
        {
            if (victim is Player)
                AddPlayerKill();
            else if (victim.boss)
                AddBossKill();
            else if (victim.goon)
                AddMonsterKill();
        }



        [Server]
        public void OnFishCaught(EntityScript.FishEntity fish)
        {
            if (fish == null) return;

            // Example: add fish to inventory here
            // inventory.Add(fish.item);  <-- depends on your inventory system

            Debug.Log($"Player {netId} caught fish {fish.name}!");

            // Optional: notify the client
            RpcNotifyFishCaught(fish.name);
        }

        [ClientRpc]
        void RpcNotifyFishCaught(string fishName)
        {
            Debug.Log($"🎣 You caught a {fishName}!");
            // Play sound, update UI, etc.
        }


        [Command]
        public void CmdTugBobber()
        {
            if (currentBobber != null)
            {
                // Optional: implement tug logic here, e.g., notify server or trigger a bite event

                if (fish != null)
                {
                    Debug.Log("🐟 Fish tugged!");
                    // maybe reduce fish health or trigger a tug animation
                }
            }
        }

        [Command]
        public void CmdStartReeling()
        {
            if (currentBobber != null)
            {
                Debug.Log("🟢 SERVER: Starting reel");
                currentBobber.isReeling = true;
            }
        }

        [Command]
        public void CmdStopReeling()
        {
            if (currentBobber != null)
            {
                Debug.Log("🟢 SERVER: Stopping reel");
                currentBobber.isReeling = false;
            }
        }


        public void CancelFishing()
        {
            if (currentBobber != null)
            {
                // Tell server to destroy it
                NetworkIdentity bobberId = currentBobber.netIdentity;
                if (bobberId != null)
                    CmdDestroyBobber(bobberId);

                currentBobber = null;
            }
        }

        [Command]
        void CmdDestroyBobber(NetworkIdentity bobberId)
        {
            if (bobberId != null)
                NetworkServer.Destroy(bobberId.gameObject);
        }
        [Command]
        public void CmdSetMousePosition(Vector3 pos)
        {
            mouseHitPosition = pos;
        }



        [Command]
        public void CmdSaveMailDraft(string recipient, long gold, ItemSlot[] items, string message)
        {
            Database.SaveMailMessage(new MailMessage
            {
                sender = name,
                recipient = recipient,
                gold = gold,
                items = items,
                message = message,
                isDraft = true,
                isRead = false,
                sentAt = DateTime.UtcNow.ToString("o")
            });
        }

        [Command]
        public void CmdClaimMailItems(string sentAt)
        {
            Debug.Log($"CmdClaimMailItems called for mail sent at: {sentAt}");

            // Load directly from database instead of SyncList
            MailMessage mail = Database.LoadMailBySentAt(name, sentAt);
            if (mail == null)
            {
                Debug.LogWarning("Mail not found.");
                return;
            }

            if (mail.isRead)
            {
                Debug.LogWarning("Mail already claimed/read.");
                return;
            }

            // Give gold
            gold += mail.gold;
            mail.gold = 0;

            // Give items
            foreach (var slot in mail.items)
            {
                if (slot.amount > 0 && slot.item.data != null)
                {
                    inventory.Add(slot.item, slot.amount);
                }
            }

            // Clear mail items
            for (int i = 0; i < mail.items.Length; i++)
                mail.items[i] = new ItemSlot();

            mail.isRead = true;

            // Save changes
            SavePlayerGold(this);
            Database.singleton.SaveInventory(inventory);
            Database.singleton.SaveCostumeInventory(inventory);
            Database.UpdateMailMessage(mail);

            // Update mailbox list in SyncList
            LoadMailboxFromDatabase();

            // Tell client to refresh UI
            TargetReloadMailbox(connectionToClient);
            TargetRefreshMailMessage(connectionToClient, mail);
        }


        [TargetRpc]
        public void TargetReloadMailbox(NetworkConnection target)
        {
            Debug.Log("TargetReloadMailbox called: refreshing mailbox UI.");
            UINpcMailDialogue.singleton.RefreshInbox();
        }
        [TargetRpc]
        public void TargetRefreshMailMessage(NetworkConnection target, MailMessage updatedMail)
        {
            var ui = UINpcMailDialogue.singleton;
            ui.selectedMessage = updatedMail;
            ui.PopulateReceiveView(updatedMail);
        }


        [Command]
        public void CmdClaimMail(MailMessage mail)
        {
            if (!mail.isRead)
            {
                foreach (var item in mail.items)
                {
                    inventory.Add(item.item, item.amount); // Pass both parameters
                }

                gold += mail.gold;
                mail.isRead = true;
                Database.MarkMailAsRead(mail);
            }
        }
        public void LoadMailboxFromDatabase()
        {
            var mails = Database.LoadMailForPlayer(name);
            Debug.Log($"[Mailbox] Loading {mails.Count()} mails for player {name}"); // <- ADD THIS LINE

            mailbox.Clear();
            foreach (var mail in mails)
            {
                Debug.Log($"[Mailbox] Mail from {mail.sender} subject: {mail.subject}, draft: {mail.isDraft}"); // <- Add
                mailbox.Add(mail);
            }
        }




        private static bool dbChecked = false;

        void Awake()
        {

           
                if (portraitCam != null)
                {
                    RenderTexture rt = new RenderTexture(256, 256, 16);
                    rt.Create();
                    portraitCam.targetTexture = rt;
                    portraitIcon = rt;
                }
            

            

            if (!dbChecked)
            {
                dbChecked = true;

                string dbFileName = "Database.sqlite";
#if UNITY_EDITOR
                dbPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, dbFileName);
#else
        dbPath = Path.Combine(Application.persistentDataPath, dbFileName);
#endif

                string sourcePath = Path.Combine(Application.dataPath, "Source", dbFileName);

                if (!File.Exists(dbPath))
                {
                    File.Copy(sourcePath, dbPath);
                    Debug.Log($"Copied DB to {dbPath}");
                }
                else
                {
                    Debug.Log($"DB already exists at {dbPath}");
                }
            }
        }


        public static SQLiteConnection GetConnection()
        {
            if (string.IsNullOrEmpty(dbPath))
            {
                dbPath = Path.Combine(Application.persistentDataPath, "Database.sqlite");
                Debug.Log($"DbPath initialized lazily: {dbPath}");
            }
            return new SQLiteConnection(dbPath);
        }



        [TargetRpc]
        void TargetShowError(NetworkConnection target, string message)
        {
            // You could show a UI popup or console log here
            Debug.LogError(message);

            // Example: show on a UI element
            // UIManager.singleton.ShowError(message);
        }

        // Updates gold on all clients for this player
        [ClientRpc]
        void RpcUpdateGold(long newGold)
        {
            gold = newGold;

            // Update UI here or call your UI update function
            // UIManager.singleton.UpdateGoldDisplay(newGold);
        }

        public void SavePlayerGold(Player player)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Execute("UPDATE characters SET gold = ? WHERE name = ?", player.gold, player.name);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to save player gold. DB path: {dbPath}. Exception: {ex}");
                throw;
            }
        }
        [Command]
        public void CmdMoveMailItemToInventory(int mailId, int mailSlotIndex, int inventoryIndex)
        {
            MailMessage message;
            if (Database.singleton.TryGetMailMessage(name, mailId, out message))
            {
                ItemSlot mailSlot = message.items[mailSlotIndex];

                if (mailSlot.amount > 0 && inventoryIndex >= 0 && inventoryIndex < inventory.slots.Count)
                {
                    if (inventory.slots[inventoryIndex].amount == 0)
                    {
                        inventory.slots[inventoryIndex] = mailSlot;
                        message.items[mailSlotIndex] = new ItemSlot();

                        Database.UpdateMailMessage(message);
                        Database.singleton.SaveInventory(inventory);
                        Database.singleton.SaveCostumeInventory(inventory);

                        // Update client UI
                        TargetRefreshInventory(connectionToClient);
                    }
                    else
                    {
                        TargetShowError(connectionToClient, "Inventory slot not empty!");
                    }
                }
            }
        }
        [TargetRpc]
        public void TargetRefreshInventory(NetworkConnection target)
        {
            UIInventory.singleton.RefreshInventory();
        }
        [Server]
        public void CmdSendMail(string recipient, long gold, ItemSlot[] items, string message, string subject)
        {
            if (!Database.DoesPlayerExist(recipient))
            {
                Debug.LogWarning($"Recipient {recipient} does not exist.");
                return;
            }

            if (items == null) items = new ItemSlot[0];

            // Filter out empty or invalid slots
            var validItems = items
                .Where(slot => slot.item.data != null && slot.item.hash != 0)
                .ToArray();

            // Serialize valid items
            var serializableItems = items.Select(slot => new ItemSlotData
            {
                itemName = slot.item.data.name,
                amount = slot.amount,
                costumeHash = slot.item.costumeHash
            }).ToArray();

            MailMessage mail = new MailMessage
            {
                sender = connectionToClient.identity.GetComponent<Player>().name,
                recipient = recipient,
                gold = gold,
                itemsSerialized = JsonUtility.ToJson(new MailMessage.ItemSlotWrapper { items = serializableItems }),
                message = message,
                subject = subject,
                isDraft = false,
                isRead = false,
                sentAt = DateTime.UtcNow.ToString("o")
            };

            Database.SaveMailMessage(mail);

            Debug.Log($"✅ Mail sent from {mail.sender} to {mail.recipient} with {validItems.Length} items and {gold} gold.");
        }



        [Command]
        public void CmdDeleteMail(int index)
        {
            if (0 <= index && index < mailbox.Count)
                mailbox.RemoveAt(index);
        }

        [Command]
        public void CmdMarkAsRead(int index)
        {
            if (0 <= index && index < mailbox.Count)
            {
                MailMessage msg = mailbox[index];
                msg.isRead = true;
                mailbox[index] = msg;
            }
        }

        [Server]
        string cmUpdateServer_IDLE()
        {
            if (EventDied())
            {
                // we died.
                return "DEAD";
            }
            if (EventStunned())
            {
                movement.Reset();
                return "STUNNED";
            }
            if (EventCancelAction())
            {
                // the only thing that we can cancel is the target
                target = null;
                return "IDLE";
            }
            if (EventTradeStarted())
            {
                // cancel casting (if any), set target, go to trading
                skills.CancelCast(); // just in case
                target = trading.FindPlayerFromInvitation();
                return "TRADING";
            }
            if (EventCraftingStarted())
            {
                // cancel casting (if any), go to crafting
                skills.CancelCast(); // just in case
                return "CRAFTING";
            }
            if (EventMoveStart())
            {
                // cancel casting (if any)
                skills.CancelCast();
                return "MOVING";
            }
            if (EventSkillRequest())
            {
                // don't cast while mounted
                // (no MOUNTED state because we'd need MOUNTED_STUNNED, etc. too)

                Skill skill = skills.skills[skills.currentSkill];
                if (skills.CastCheckSelf(skill) &&
                    skills.CastCheckTarget(skill) &&

                    skills.CastCheckDistance(skill, out Vector3 destination))

                {
                    //Debug.Log("MOVING->EventSkillRequest: early cast started while sliding to destination...");
                    // movement.Reset(); <- DO NOT DO THIS.
                    skills.StartCast(skill);
                    //skills.currentSkill = -1; // clear after starting the cast
                    return "CASTING";
                }

            }


            return "IDLE"; // nothing interesting happened
        }

        [Server]
        string cmUpdateServer_MOVING()
        {

            if (EventDied())
            {
                // we died.
                return "DEAD";
            }
            if (EventStunned())
            {
                movement.Reset();
                return "STUNNED";
            }
            if (EventMoveEnd())
            {
                // finished moving. do whatever we did before.
                return "IDLE";
            }
            if (EventSkillRequest())
            {
                // don't cast while mounted
                // (no MOUNTED state because we'd need MOUNTED_STUNNED, etc. too)

                Skill skill = skills.skills[skills.currentSkill];
                nextTarget = target; // return to this one after any corrections by CastCheckTarget
                if (skills.CastCheckSelf(skill) &&
                    skills.CastCheckTarget(skill) &&
                    skills.CastCheckDistance(skill, out Vector3 destination))
                {
                    // start casting and cancel movement in any case
                    // (player might move into attack range * 0.8 but as soon as we
                    //  are close enough to cast, we fully commit to the cast.)
                    movement.Reset();
                    skills.StartCast(skill);
                    //skills.currentSkill = -1; // clear after starting the cast
                    return "CASTING";
                }
                else
                {
                    // checks failed. reset the attempted current skill.
                    skills.currentSkill = -1;
                    nextTarget = null; // nevermind, clear again (otherwise it's shown in UITarget)
                    return "IDLE";
                }

            }


            return "MOVING"; // nothing interesting happened
        }

        [Server]
        string cmUpdateServer_CASTING()
        {
            if (EventDied())
            {
                // we died.
                UseNextTargetIfAny(); // if user selected a new target while casting
                return "DEAD";
            }
            if (EventStunned())
            {
                // cancel cast & movement
                // (only clear current skill if we don't continue cast after stunned)
                skills.CancelCast(!continueCastAfterStunned);
                movement.Reset();
                return "STUNNED";
            }
            // keep looking at the target for server & clients (only Y rotation)
            if (target && movement.DoCombatLookAt())
                movement.LookAtY(target.transform.position);

            // events sorted by priority (e.g. target doesn't matter if we died)
            //
            // IMPORTANT: nextTarget might have been set while casting, so make sure
            // to handle it in any case here. it should definitely be null again
            // after casting was finished.
            // => this way we can reliably display nextTarget on the client if it's
            //    != null, so that UITarget always shows nextTarget>target
            //    (this just feels better)
            if (EventDied())
            {
                // we died.
                UseNextTargetIfAny(); // if user selected a new target while casting
                return "DEAD";
            }
            if (EventStunned())
            {
                // cancel cast & movement
                // (only clear current skill if we don't continue cast after stunned)
                skills.CancelCast(!continueCastAfterStunned);
                movement.Reset();
                return "STUNNED";
            }
            if (EventMoveStart())
            {
                // we do NOT cancel the cast if the player moved, and here is why:
                // * local player might move into cast range and then try to cast.
                // * server then receives the Cmd, goes to CASTING state, then
                //   receives one of the last movement updates from the local player
                //   which would cause EventMoveStart and cancel the cast.
                // * this is the price for rubberband movement.
                // => if the player wants to cast and got close enough, then we have
                //    to fully commit to it. there is no more way out except via
                //    cancel action. any movement in here is to be rejected.
                //    (many popular MMOs have the same behaviour too)
                //

                // we do NOT reset movement either. allow sliding to final position.
                // (NavMeshAgentRubberbanding doesn't accept new ones while CASTING)
                //movement.Reset(); <- DO NOT DO THIS

                // we do NOT return "CASTING". EventMoveStart would constantly fire
                // while moving for skills that allow movement. hence we would
                // always return "CASTING" here and never get to the castfinished
                // code below.
                //return "CASTING";
            }
            if (EventCancelAction())
            {
                // cancel casting
                skills.CancelCast();
                UseNextTargetIfAny(); // if user selected a new target while casting
                return "IDLE";
            }
            if (EventTradeStarted())
            {
                // cancel casting (if any), stop moving, set target, go to trading
                skills.CancelCast();
                movement.Reset();

                // set target to trade target instead of next target (clear that)
                target = trading.FindPlayerFromInvitation();
                nextTarget = null;
                return "TRADING";
            }
            if (EventTargetDisappeared())
            {
                // cancel if the target matters for this skill
                if (skills.skills[skills.currentSkill].cancelCastIfTargetDied)
                {
                    skills.CancelCast();
                    UseNextTargetIfAny(); // if user selected a new target while casting
                    return "IDLE";
                }
            }
            if (EventTargetDied())
            {
                // cancel if the target matters for this skill
                if (skills.skills[skills.currentSkill].cancelCastIfTargetDied)
                {
                    skills.CancelCast();
                    UseNextTargetIfAny(); // if user selected a new target while casting
                    return "IDLE";
                }
            }
            if (EventSkillFinished())
            {
                // apply the skill after casting is finished
                // note: we don't check the distance again. it's more fun if players
                //       still cast the skill if the target ran a few steps away
                Skill skill = skills.skills[skills.currentSkill];

                // apply the skill on the target
                skills.FinishCast(skill);

                // clear current skill for now
                skills.currentSkill = -1;

                // use next target if the user tried to target another while casting
                UseNextTargetIfAny();

                // go back to IDLE
                return "IDLE";
            }


            return "CASTING"; // nothing interesting happened
        }



        [Server]
        protected string cmUpdateServer()
        {
            if (state == "IDLE") return cmUpdateServer_IDLE();
            if (state == "MOVING") return cmUpdateServer_MOVING();
            if (state == "CASTING") return cmUpdateServer_CASTING();
            if (state == "DEAD") return UpdateServer_DEAD();
            return "IDLE";
        }
        private void Update()
        {
            if (isServer && IsWorthUpdating())
            {
                if (target != null && target.IsHidden()) target = null;
                _state = cmUpdateServer();
            }

            if (!isServerOnly) UpdateOverlays();
        }
    }

    public partial class Npc : Entity
    {
        // Field for IsArenaMaster that will show in the Inspector
        [SerializeField]
        public NpcType npcType = NpcType.Regular;
        public NpcAuction auction;
        public NpcCostume costume;
        public NpcEnchant enchant;
        // Enum for NPC Type
        public enum NpcType
        {
            Regular,
            Barber,
            Auctioneer,
            Costume,
            Mail,
            ArenaMaster,
            Enchant,
            Leader,
            Armor,
            Weapons,
            Accessories,
            Mounts,
            Quests
        }

        // Field for NPC Type that will show in the Inspector


        // Accessor for IsArenaMaster
        void OnEnable()
        {
            // get all offers
            var originalOffers = GetComponents<NpcOffer>();
            var finalOffers = new List<NpcOffer>();

            foreach (var offer in originalOffers)
            {
                if (offer is NpcTeleport teleport)
                {
                    // replace with individual destination offers
                    finalOffers.AddRange(teleport.GetDestinationOffers());
                }
                else
                {
                    finalOffers.Add(offer);
                }
            }

            offers = finalOffers.ToArray();
        }

        // Accessor for Type

        private Animator animator;
        private NavMeshAgent agent;

        void Start()
        {
            animator = GetComponentInChildren<Animator>(); // assign animator
            agent = GetComponent<NavMeshAgent>();          // assign NavMeshAgent

        }

        void LateUpdate()
        {
            if (animator != null && agent != null)
                animator.SetBool("MOVING", agent.velocity.magnitude > 0.1f);

        }
        // Custom method for NPC-specific interaction logic

        public void Interactextended()
        {
            Debug.Log("Interact method called.");  // Check if method is called

            Player player = Player.localPlayer;
            if (player == null)
            {
                Debug.LogError("Player reference is null.");
                return;
            }

            if (player.health == null)
            {
                Debug.LogError("Player health reference is null.");
                return;
            }

            Debug.Log($"Player health: {player.health.current}, ClosestDistance: {Utils.ClosestDistance(player, this)}");
            if (player.health.current > 0 &&
                Utils.ClosestDistance(player, this) <= player.interactionRange)
            {
                Debug.Log($"NPC Type: {npcType}");  // Changed from Type to npcType

                // Check the NPC type and interact accordingly
                switch (npcType)  // Changed from Type to npcType
                {
                    case NpcType.ArenaMaster:
                        UINpcArenaDialogue.singleton.Show();
                        break;

                    case NpcType.Auctioneer:
                        UINpcAuctionDialogue.singleton.Show();
                        break;

                    case NpcType.Barber:
                        UINpcBarberDialogue.Instance.Show();
                        break;

                    case NpcType.Costume:
                        UINpcCostumeDialogue.singleton.Show();
                        break;

                    case NpcType.Enchant:
                        UINpcEnchantDialogue.singleton.Show();
                        break;

                    case NpcType.Mail:
                        UINpcMailDialogue.singleton.Show();
                        break;

                    case NpcType.Leader:
                        // Add your leader/town king dialogue here
                        Debug.Log("Interacting with town leader.");
                        UINpcDialogue.singleton.Show(); // Placeholder - replace with UINpcLeaderDialogue if you have one
                        break;

                    case NpcType.Armor:
                        // Add your armor vendor dialogue here
                        Debug.Log("Interacting with armor vendor.");
                        UINpcDialogue.singleton.Show(); // Placeholder - replace with UINpcArmorShop if you have one
                        break;

                    case NpcType.Weapons:
                        // Add your weapon vendor dialogue here
                        Debug.Log("Interacting with weapon vendor.");
                        UINpcDialogue.singleton.Show(); // Placeholder - replace with UINpcWeaponShop if you have one
                        break;

                    case NpcType.Accessories:
                        // Add your accessory vendor dialogue here
                        Debug.Log("Interacting with accessory vendor.");
                        UINpcDialogue.singleton.Show(); // Placeholder - replace with UINpcAccessoryShop if you have one
                        break;

                    case NpcType.Mounts:
                        // Add your mount vendor dialogue here
                        Debug.Log("Interacting with mount vendor.");
                        UINpcDialogue.singleton.Show(); // Placeholder - replace with UINpcMountShop if you have one
                        break;
                    case NpcType.Quests:
                        Debug.Log("Interacting with a regular NPC.");
                        UINpcDialogue.singleton.Show();
                        break;

                    case NpcType.Regular:
                        Debug.Log("Interacting with a regular NPC.");
                        UINpcDialogue.singleton.Show();
                        break;

                    default:
                        Debug.LogWarning($"Unexpected NPC type: {npcType}");
                        UINpcDialogue.singleton.Show(); // Fallback to regular dialogue
                        break;
                }
            }
            else
            {
                Debug.Log("Player is not close enough or health is zero.");
            }
        }
        void OnMouseDown()
        {
            // joined world yet? (not character selection?)
            // not over UI? (avoid targeting through windows)
            // and in a state where local player can select things?
            if (Player.localPlayer != null &&
                !Utils.IsCursorOverUserInterface() &&
                (Player.localPlayer.state == "IDLE" ||
                 Player.localPlayer.state == "MOVING" ||
                 Player.localPlayer.state == "CASTING" ||
                 Player.localPlayer.state == "STUNNED"))
            {
                // clear requested skill in any case because if we clicked
                // somewhere else then we don't care about it anymore
                Player.localPlayer.useSkillWhenCloser = -1;

                // set indicator in any case
                // (not just the first TimeLogout, because we might have clicked on the
                //  ground in the mean TimeLogout. always set it when selecting.)
                Player.localPlayer.indicator.SetViaParent(transform);

                // clicked for the first TimeLogout: SELECT
                if (Player.localPlayer.target != this)
                {
                    // target it
                    Player.localPlayer.CmdSetTarget(netIdentity);

                    // call OnSelect + hook
                    OnSelect();
                    onSelect.Invoke();
                }
                // clicked for the second TimeLogout: INTERACT
                else
                {
                    // call OnInteract + hook
                    Interactextended();
                    onInteract.Invoke();
                }
            }
        }
    }


    public partial class Mount

    {
        public Transform turret;
        public PlayerCharacterControllerMovement pccm;
        public bool flyingMount = false;
        private new void Start()
        {
            animator.SetBool("OnGround", true);
            foreach (Animator anim in GetComponentsInChildren<Animator>())
            {
                anim.SetBool("OnGround", true);
            }

        }
        public void FixedUpdate()
        {
            void RotateTurret()
            {
                Ray ray = Camera.main.ScreenPointToRay(UnityEngine.Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 100))
                {
                    Debug.DrawLine(ray.origin, hit.point);
                    Vector3 lookRotation = new Vector3(hit.point.x, turret.transform.position.y, hit.point.z);
                    turret.transform.LookAt(lookRotation);
                }
            }
        }

    }


    public partial class Monster
    {

    }

    public partial class PlayerEquipment
    {
        public GameObject cameraHome;
    }
    public partial class UIEquipment
    {
        private PlayerEquipment equipCam;
        private float currentY = 0;

        public void rotateEquipCamera(bool leftOrRight)
        {
            equipCam = Player.localPlayer.GetComponent<
        PlayerEquipment>();
            if (leftOrRight == true)
            {
                currentY += 45;
                equipCam.cameraHome.transform.rotation =
                Quaternion.Euler(0, currentY, 0);
            }
            else
            {
                currentY -= 45;
                equipCam.cameraHome.transform.rotation =
                Quaternion.Euler(0, currentY, 0);
            }
            //StartCoroutine(equipCam.renderEquip());

        }
    }




    public partial class UISkillbar : MonoBehaviour
    {
        public battlescripts bs;

        private bool needsRefresh = true;
        private Player player;
        private Vector3 lastMousePosition;

        void LateUpdate()
        {
            player = Player.localPlayer;
            if (player == null)
            {
                this.panel.SetActive(false);
                return;
            }

            bs = player.GetComponent<battlescripts>();
            int nbrSlots = player.skillbar.slots.Length;
            this.panel.SetActive(true);

            // Instantiate/destroy skillbar slots
            UIUtils.BalancePrefabs(this.slotPrefab.gameObject, nbrSlots, this.content);

            // Refresh all slots
            for (int i = 0; i < nbrSlots; ++i)
                RefreshSlot(player, i);

            needsRefresh = false;

            // ESC cancels AOE targeting
            if (bs.isTargeting && UnityEngine.Input.GetKeyDown(KeyCode.Escape))
                CancelAOE();

            // ✅ Handle AOE targeting - ONLY when actually targeting
            if (bs.isTargeting && bs.storedSkillIndex >= 0)
            {
                Skill skill = player.skills.skills[bs.storedSkillIndex];
                bool canCast = player.skills.CastCheckSelf(skill);

                if (!player.movement.CanNavigate())
                    canCast &= player.skills.CastCheckDistance(skill, out Vector3 _);

                if (!canCast)
                {
                    CancelAOE();
                    return;
                }

                Vector3 currentMousePos = UnityEngine.Input.mousePosition;
                if (currentMousePos != lastMousePosition)
                {
                    lastMousePosition = currentMousePos;
                    Vector3 targetPoint = GetAOETargetPoint();

                    // Move bobber if present
                    if (player.currentBobber != null)
                        player.currentBobber.bobberTransform.position = targetPoint;

                    // ✅ THIS WAS MISSING - Update or create AOE decal
                    UpdateAOEDecal(targetPoint, skill.castRange);
                }

                // Left-click to cast skill
                if (UnityEngine.Input.GetMouseButtonDown(0))
                {
                    clickTargeting(player);
                    ((PlayerSkills)player.skills).TryUse(bs.storedSkillIndex);
                    Debug.Log("Click targeting activated for AOE.");
                }
            }
            else
            {
                // Hide decal when not targeting
                if (bs.activeAOEDecal != null)
                    bs.activeAOEDecal.gameObject.SetActive(false);
            }
        }



        private void RefreshSlot(Player player, int i)
        {
            SkillbarEntry entry = player.skillbar.slots[i];
            UISkillbarSlot slot = this.content.GetChild(i).GetComponent<UISkillbarSlot>();
            slot.dragAndDropable.name = i.ToString();

            slot.hotkeyText.text = entry.hotKey.ToString().Replace("Alpha", "");

            int skillIndex = player.skills.GetSkillIndexByName(entry.reference);
            int inventoryIndex = player.inventory.GetItemIndexByName(entry.reference);
            int equipmentIndex = player.equipment.GetItemIndexByName(entry.reference);

            if (skillIndex != -1)
                RefreshSkillSlot(player, slot, skillIndex, entry);
            else if (inventoryIndex != -1)
                RefreshInventorySlot(player, slot, inventoryIndex, entry);
            else if (equipmentIndex != -1)
                RefreshEquipmentSlot(player, slot, equipmentIndex);
            else
                ResetSlot(slot, ref entry);
        }

        private void RefreshSkillSlot(Player player, UISkillbarSlot slot, int skillIndex, SkillbarEntry entry)
        {
            Skill skill = player.skills.skills[skillIndex];
            bool canCast = player.skills.CastCheckSelf(skill);
            bool isAOE = skill.isAOE;

            if (!player.movement.CanNavigate())
                canCast &= player.skills.CastCheckDistance(skill, out Vector3 _);

            bs.cursorSelect = bs.isTargeting;

            // Hotkey input
            if (UnityEngine.Input.GetKeyDown(entry.hotKey) && !UIUtils.AnyInputActive())
            {
                if (!isAOE && canCast)
                {


                    if (skill.name == "apacherockets")
                    {
                        Vector3 mousePos = player.GetMouseWorldPosition();
                        player.CmdUseSkillWithMousePosition(skillIndex, mousePos);
                    }
                    else
                    {
                        ((PlayerSkills)player.skills).TryUse(skillIndex);
                    }

                    Debug.Log("Skill used (non-AOE).");
                }
                else if (isAOE && canCast && !bs.cursorSelect)
                {
                    activateCircleIndicator(player, skillIndex);
                    Debug.Log("AOE skill selected, index: " + bs.storedSkillIndex);
                }
            }

            slot.button.interactable = true;
            slot.button.onClick.SetListener(() =>
            {
                if (!isAOE)
                {
                    Skill skill = player.skills.skills[skillIndex];

                    if (skill.name == "apacherockets")
                    {
                        Vector3 mousePos = player.GetMouseWorldPosition();
                        player.CmdUseSkillWithMousePosition(skillIndex, mousePos);
                    }
                    else
                    {
                        ((PlayerSkills)player.skills).TryUse(skillIndex);
                    }
                }
                else if (canCast && !bs.cursorSelect)
                {
                    activateCircleIndicator(player, skillIndex);
                    Debug.Log("Skill icon clicked: is AOE, skill index " + bs.storedSkillIndex);
                }
            });

            slot.tooltip.enabled = true;
            if (slot.tooltip.IsVisible())
                slot.tooltip.text = skill.ToolTip();
            slot.dragAndDropable.dragable = true;
            slot.image.color = Color.white;
            slot.image.sprite = skill.image;

            float cooldown = skill.CooldownRemaining();
            slot.cooldownOverlay.SetActive(cooldown > 0);
            slot.cooldownText.text = cooldown.ToString("F0");
            slot.cooldownCircle.fillAmount = skill.cooldown > 0 ? cooldown / skill.cooldown : 0;
            slot.amountOverlay.SetActive(false);
        }

        private void RefreshInventorySlot(Player player, UISkillbarSlot slot, int inventoryIndex, SkillbarEntry entry)
        {
            ItemSlot itemSlot = player.inventory.slots[inventoryIndex];

            if (UnityEngine.Input.GetKeyDown(entry.hotKey) && !UIUtils.AnyInputActive())
                player.inventory.CmdUseItem(inventoryIndex);

            slot.button.onClick.SetListener(() => player.inventory.CmdUseItem(inventoryIndex));

            slot.tooltip.enabled = true;
            if (slot.tooltip.IsVisible())
                slot.tooltip.text = itemSlot.ToolTip();
            slot.dragAndDropable.dragable = true;

            slot.image.color = Color.white;
            slot.image.sprite = itemSlot.item.image;
            slot.cooldownOverlay.SetActive(false);

            if (itemSlot.item.data is UsableItem usable)
            {
                float cooldown = player.GetItemCooldown(usable.cooldownCategory);
                slot.cooldownCircle.fillAmount = usable.cooldown > 0 ? cooldown / usable.cooldown : 0;
            }
            else slot.cooldownCircle.fillAmount = 0;

            slot.amountOverlay.SetActive(itemSlot.amount > 1);
            slot.amountText.text = itemSlot.amount.ToString();
        }

        private void RefreshEquipmentSlot(Player player, UISkillbarSlot slot, int equipmentIndex)
        {
            ItemSlot itemSlot = player.equipment.slots[equipmentIndex];

            slot.button.onClick.RemoveAllListeners();
            slot.tooltip.enabled = true;
            if (slot.tooltip.IsVisible())
                slot.tooltip.text = itemSlot.ToolTip();
            slot.dragAndDropable.dragable = true;

            slot.image.color = Color.white;
            slot.image.sprite = itemSlot.item.image;
            slot.cooldownOverlay.SetActive(false);

            if (itemSlot.item.data is UsableItem usable)
            {
                float cooldown = player.GetItemCooldown(usable.cooldownCategory);
                slot.cooldownCircle.fillAmount = usable.cooldown > 0 ? cooldown / usable.cooldown : 0;
            }
            else slot.cooldownCircle.fillAmount = 0;

            slot.amountOverlay.SetActive(itemSlot.amount > 1);
            slot.amountText.text = itemSlot.amount.ToString();
        }

        private void ResetSlot(UISkillbarSlot slot, ref SkillbarEntry entry)
        {
            entry.reference = "";
            slot.button.onClick.RemoveAllListeners();
            slot.tooltip.enabled = false;
            slot.dragAndDropable.dragable = false;
            slot.image.color = Color.clear;
            slot.image.sprite = null;
            slot.cooldownOverlay.SetActive(false);
            slot.cooldownCircle.fillAmount = 0;
            slot.amountOverlay.SetActive(false);
        }



        public void activateCircleIndicator(Player player, int skillIndex = -1)
        {
            if (!player.isLocalPlayer) return;

            bs.CmdSetTargeting(true);

            if (skillIndex >= 0)
                bs.storedSkillIndex = skillIndex;

            Vector3 targetPoint = GetAOETargetPoint();

            // Show decal on water using custom system


            // URP decal for land/water
            if (bs.activeAOEDecal == null)
            {
                bs.activeAOEDecal = Instantiate(bs.activeAOEDecal, targetPoint, Quaternion.Euler(90, 0, 0));
            }
            else
            {
                bs.activeAOEDecal.transform.position = targetPoint;
                bs.activeAOEDecal.transform.rotation = Quaternion.Euler(90, 0, 0);
            }

            bs.activeAOEDecal.size = new Vector3(1f, 1f, 1f);
            bs.activeAOEDecal.gameObject.SetActive(true);

            Debug.Log($"AOE Decal activated, skill index: {bs.storedSkillIndex}");
        }

        public void CancelAOE()
        {
            bs.setDefaultCursor();
            bs.CmdSetTargeting(false);
            bs.cursorSelect = false;



            // Hide URP decal
            if (bs.activeAOEDecal != null)
                bs.activeAOEDecal.gameObject.SetActive(false);

            Debug.Log("AOE canceled.");
        }

        private float decalHideTimer = 0f;
        private const float decalHideDelay = 0.05f; // 50ms
        private Vector3 lastValidAOEPoint;

        private void UpdateAOEDecal(Vector3 targetPoint, float castRange)
        {
            // ------------------------------
            // Anti-flicker raycast smoothing
            // ------------------------------
            bool validHit = targetPoint != Vector3.zero;

            if (validHit)
            {
                lastValidAOEPoint = targetPoint;
                decalHideTimer = 0f;
            }
            else
            {
                decalHideTimer += Time.deltaTime;
                if (decalHideTimer >= decalHideDelay)
                {
                    if (bs.activeAOEDecal != null)
                        bs.activeAOEDecal.gameObject.SetActive(false);



                    return;
                }
            }

            // ALWAYS use the last valid hit point (this stops flicker completely)
            Vector3 finalPos = lastValidAOEPoint;

            // --------------------------
            // Water decal update
            // --------------------------


            // --------------------------
            // URP decal update
            // --------------------------
            if (bs.activeAOEDecal == null)
            {
                bs.activeAOEDecal = Instantiate(bs.activeAOEDecal);
            }

            bs.activeAOEDecal.transform.position = finalPos;
            bs.activeAOEDecal.transform.rotation = Quaternion.Euler(90, 0, 0);
            bs.activeAOEDecal.size = new Vector3(2.5f, 2.5f, 25f);
            bs.activeAOEDecal.gameObject.SetActive(true);
        }

        public void clickTargeting(Player player)
        {
            Vector3 targetPoint = GetAOETargetPoint();
            if (player.currentBobber != null)
                player.currentBobber.bobberTransform.position = targetPoint;

            bs.CmdSetVector3(targetPoint);
            CancelAOE();
        }



        private Vector3 GetAOETargetPoint()
        {
            Player player = Player.localPlayer;
            if (player == null || Camera.main == null)
                return lastValidAOEPoint;

            Ray ray = Camera.main.ScreenPointToRay(UnityEngine.Input.mousePosition);
            RaycastHit hit;

            // 1) Try WATER first (big cube with trigger collider)
            int waterMask = LayerMask.GetMask("Water");
            if (Physics.Raycast(ray, out hit, 2000f, waterMask))
            {
                Vector3 p = hit.point;

                // Stick to wave height if using WavesCPU
                if (WavesCPU.Instance != null)
                    p.y = WavesCPU.Instance.GetHeight(p);
                else
                    p.y = hit.point.y; // cube surface height

                lastValidAOEPoint = p;
                return p;
            }

            // 2) Terrain fallback
            int terrainMask = LayerMask.GetMask("Default", "Ground", "Terrain");
            if (Physics.Raycast(ray, out hit, 2000f, terrainMask))
            {
                lastValidAOEPoint = hit.point;
                return hit.point;
            }

            // 3) Safety fallback
            return lastValidAOEPoint == Vector3.zero
                ? player.transform.position
                : lastValidAOEPoint;
        }



    }



    public partial struct Skill
    {
        public bool isAOE => data.isAOE;
    }

    public partial class ScriptableSkill : ScriptableObject
    {
        public enum StatusEffectType
        {
            MortalWound,
            SunderArmor,
            Expose,
            Silence,
            Disarm,
            Cripple,
            Doom,
            ExecutionMark,

            Haste,
            Speed,
            Invisibility
        }
        public bool isAOE;
    }
    public class StatusEffect
    {
        public ScriptableSkill.StatusEffectType type;
        public float duration;
        public float magnitude;  // % or flat depending on effect
        public int stacks = 1;
    }


    public class StatusEffectController : MonoBehaviour
        {
            Dictionary<ScriptableSkill.StatusEffectType, StatusEffect> effects = new();
            Entity entity;

            void Awake()
            {
                entity = GetComponent<Entity>();
            }

            public void Apply(StatusEffect effect)
            {
                if (!NetworkServer.active) return; // server only

                if (effects.TryGetValue(effect.type, out StatusEffect existing))
                {
                    existing.stacks++;
                    existing.duration = Mathf.Max(existing.duration, effect.duration);
                }
                else
                {
                    effects.Add(effect.type, effect);
                    OnApply(effect);
                }
            }

            void Update()
            {
                if (!NetworkServer.active) return; // server only

                float dt = Time.deltaTime;

                // collect expired effects first, avoid mutating during iteration
                List<ScriptableSkill.StatusEffectType> toRemove = new();

                foreach (var kvp in effects)
                {
                    kvp.Value.duration -= dt;
                    if (kvp.Value.duration <= 0)
                        toRemove.Add(kvp.Key);
                }

                foreach (var key in toRemove)
                {
                    OnRemove(effects[key]);
                    effects.Remove(key);
                }
            }

            void OnApply(StatusEffect effect)
            {
                switch (effect.type)
                {
                    case ScriptableSkill.StatusEffectType.MortalWound:
                        entity.healingReceivedMultiplier -= effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.SunderArmor:
                        entity.armorMultiplier -= effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.Expose:
                        entity.armorMultiplier -= effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.Silence:
                        entity.isSilenced = true;
                        break;
                    case ScriptableSkill.StatusEffectType.Disarm:
                        entity.isDisarmed = true;
                        break;
                    case ScriptableSkill.StatusEffectType.Cripple:
                        entity.moveSpeedMultiplier -= effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.Doom:
                        // handled externally via Has(Doom) check at death
                        break;
                    case ScriptableSkill.StatusEffectType.ExecutionMark:
                        // handled externally via Has(ExecutionMark) for execute threshold
                        break;
                    case ScriptableSkill.StatusEffectType.Haste:
                        entity.attackSpeedMultiplier += effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.Speed:
                        entity.moveSpeedMultiplier += effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.Invisibility:
                        entity.isInvisible = true;
                        break;
                }
            }

            void OnRemove(StatusEffect effect)
            {
                switch (effect.type)
                {
                    case ScriptableSkill.StatusEffectType.MortalWound:
                        entity.healingReceivedMultiplier += effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.SunderArmor:
                        entity.armorMultiplier += effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.Expose:
                        entity.armorMultiplier += effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.Silence:
                        entity.isSilenced = false;
                        break;
                    case ScriptableSkill.StatusEffectType.Disarm:
                        entity.isDisarmed = false;
                        break;
                    case ScriptableSkill.StatusEffectType.Cripple:
                        entity.moveSpeedMultiplier += effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.Doom:
                        break;
                    case ScriptableSkill.StatusEffectType.ExecutionMark:
                        break;
                    case ScriptableSkill.StatusEffectType.Haste:
                        entity.attackSpeedMultiplier -= effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.Speed:
                        entity.moveSpeedMultiplier -= effect.magnitude;
                        break;
                    case ScriptableSkill.StatusEffectType.Invisibility:
                        entity.isInvisible = false;
                        break;
                }
            }

            public bool Has(ScriptableSkill.StatusEffectType type) => effects.ContainsKey(type);

            public void Remove(ScriptableSkill.StatusEffectType type)
            {
                if (effects.TryGetValue(type, out StatusEffect effect))
                {
                    OnRemove(effect);
                    effects.Remove(type);
                }
            }
        }
    

    public partial class Mount
    {
        private void Awake()
        {
            animator.SetBool("OnGround", true);
            foreach (Animator anim in GetComponentsInChildren<Animator>())
            {
                anim.SetBool("OnGround", true);
            }
        }
        // networkbehaviour ////////////////////////////////////////////////////////
        void Update()
        {
            if (isClient) // no need for animations on the server
            {
                if (owner == null)
                    return;

                if (!pccm) { pccm = owner.GetComponent<PlayerCharacterControllerMovement>(); }

                Vector3 playerVelocity = pccm.GetVelocity(); // This gets the player's velocity
                Vector3 localVelocity = transform.InverseTransformDirection(playerVelocity); // Convert velocity to local space
                CopyOwnerPositionAndRotation2();
                // Get all Animator components (on the object and its children)
                Animator[] animators = GetComponentsInChildren<Animator>();

                foreach (Animator anim in animators)
                {
                    // Update the animation parameters for each Animator
                    anim.SetFloat("DirX", localVelocity.x, .05f, Time.deltaTime); // Smooth transition for DirX
                    anim.SetFloat("DirY", localVelocity.y, .05f, Time.deltaTime); // Smooth transition for DirY
                    anim.SetFloat("DirZ", localVelocity.z, .05f, Time.deltaTime); // Smooth transition for DirZ
                    anim.SetBool("OnGround", pccm.controller.isGrounded); // Update OnGround status
                    anim.SetBool("MountedSwim", pccm.inWater); // Update MountedSwim state


                }

            }
            void CopyOwnerPositionAndRotation2()
            {
                if (owner != null)
                {
                    transform.position = owner.transform.position;
                    transform.rotation = owner.transform.rotation;
                }
            }
        }
    }

    public partial class PlayerInventory
    {





    }
    [RequireComponent(typeof(DebuffController))]
    public abstract partial class Entity
    {

        // --- FLAGS ---
        public bool goon;
        public bool boss;

        [SyncVar] public bool isDead;
        public Entity lastAttacker;

        

        // --- MULTIPLIERS (already exist in your project, listed for clarity) ---
        [HideInInspector] public float healingReceivedMultiplier = 1f;
        [HideInInspector] public float attackSpeedMultiplier = 1f;
        [HideInInspector] public float moveSpeedMultiplier = 1f;
        [HideInInspector] public float armorMultiplier = 1f;
        [HideInInspector] public bool isSilenced = false;
        [HideInInspector] public bool isDisarmed = false;
        [SyncVar(hook = nameof(OnInvisibleChanged))]
        public bool isInvisible = false; // add [SyncVar]!
        public float damageReceivedMultiplier = 1f;


        DebuffController _debuffController;
        public DebuffController debuffController =>
            _debuffController ?? (_debuffController = GetComponent<DebuffController>());
       

        Renderer[] _renderers;
        StatusEffectController _status;
        public StatusEffectController status =>
            _status ?? (_status = GetComponent<StatusEffectController>());




        void OnInvisibleChanged(bool oldVal, bool newVal)
        {
            Debug.Log($"OnInvisibleChanged fired! {oldVal} -> {newVal}");

            _renderers = GetComponentsInChildren<SkinnedMeshRenderer>();
            Debug.Log($"Found {_renderers.Length} renderers");

            foreach (Renderer r in _renderers)
            {
                if (r == null) continue;
                r.enabled = !newVal; // just hide everything as a test
            }
        }
        void UpdateInvisibilityVisuals()
        {
            Debug.Log($"UpdateInvisibilityVisuals called! isInvisible={isInvisible}");

            if (_renderers == null)
                _renderers = GetComponentsInChildren<SkinnedMeshRenderer>();

            Debug.Log($"Renderer count: {_renderers.Length}");

            // Forget transparency for now - just hide/show to prove it works
            foreach (Renderer r in _renderers)
            {
                if (r == null) continue;
                r.enabled = !isInvisible; // invisible = hidden completely, even for local
            }
        }

        public void DealDamage(int amount, Entity attacker = null)
        {
            if (isDead) return;

            // Execution Mark bonus
            if (status.Has(ScriptableSkill.StatusEffectType.ExecutionMark) &&
                health.Percent() <= 0.30f)
            {
                amount = Mathf.RoundToInt(amount * 1.5f);
            }

            health.current -= amount;
            lastAttacker = attacker;

            if (health.current <= 0)
                Die();
        }
        public void Heal(int amount)
        {
            if (isDead) return;

            int finalAmount = Mathf.RoundToInt(amount * healingReceivedMultiplier);
            health.current += finalAmount;
        }
        void Die()
        {
            if (isDead) return;

            isDead = true;

            // Doom flavor hook
            if (status.Has(ScriptableSkill.StatusEffectType.Doom))
            {
                // explosion, soul rip, etc
            }

            // Boss phase hook
            if (boss)
            {
                // trigger phase, enrage, etc
            }
        }
        public bool CanCastSkill()
        {
            if (isDead) return false;
            if (status.Has(ScriptableSkill.StatusEffectType.Silence)) return false;
            return true;
        }
        public bool CanAttack()
        {
            if (isDead) return false;
            if (status.Has(ScriptableSkill.StatusEffectType.Disarm)) return false;
            return true;
        }
        public float GetMoveSpeed(float baseSpeed)
        {
            return baseSpeed * moveSpeedMultiplier;
        }
        public bool CanBeTargeted()
        {
            return !isInvisible && !isDead;
        }
        public void ApplyDoom()
        {
            if (boss) return; // optional immunity
            health.current = 0;
            Die();
        }
    }


    public partial class UIInventory
    {
        public static string LastClickedItemName = string.Empty;
        public void RefreshInventory()
        {
            Player player = Player.localPlayer;
            if (player == null) return;

            // instantiate/destroy slots
            UIUtils.BalancePrefabs(slotPrefab.gameObject, player.inventory.slots.Count, content);

            for (int i = 0; i < player.inventory.slots.Count; ++i)
            {
                UIInventorySlot slot = content.GetChild(i).GetComponent<UIInventorySlot>();
                slot.dragAndDropable.name = i.ToString(); // drag and drop index
                ItemSlot itemSlot = player.inventory.slots[i];

                // ... same refresh logic as in Update()
            }

            goldText.text = player.gold.ToString();

            // refresh trash UI too if needed
        }

    }



    public class DragDropInfo
    {
        public string itemName;
        public int fromIndex;
        public int toIndex;
        public int price;
    }



    // ===================================================================================
    // Player
    // ===================================================================================


    // -------------------------------------------------------------------------------

    public class Compass : MonoBehaviour
    {
        public GameObject panel;
        public RawImage compass;

        // Update is called once per frame
        void Update()
        {
            Player player = Player.localPlayer;
            if (player)
            {
                panel.SetActive(true);
                float uvx = player.movement.transform.localEulerAngles.y;
                compass.uvRect = new Rect(uvx / 360f, 0, 1, 1);
            }
            else panel.SetActive(false);
        }
    }


    public partial class ScriptableItem : ScriptableObject
    {

        public HandsRequired hands; // stores the handedness of THIS weapon
        public WeaponType weaponType; // stores the type of THIS weapon
        public enum HandsRequired { ONE_HANDED, TWO_HANDED, NONE } // declares the possible handednesses of weapons
        public enum WeaponType
        {
            None,          // ← Index 0 (default for all non-weapons)
            Unarmed,       // ← Index 1
            Sword,         // ← Index 2
            Axe,           // ← Index 3
            Mace,          // ← Index 4
            Fist,          // ← Index 5
            Dagger,        // ← Index 6
            Shield,        // ← Index 7
            Staff,         // ← Index 8
            Bow,           // ← Index 9
            Crossbow,      // ← Index 10
            Wand,          // ← Index 11
            Gun,           // ← Index 12
            Tome,          // ← Index 13
            FishingPole,   // ← Index 14
            Polearm,       // ← Index 15
            Scythe,         // ← Index 16
            Dreadblades
        }
        public enum ArmorType
        {
            None,
            Cloth,
            Leather,
            Mail,
            Plate
        }
    }






    public static partial class PartySystem
    {

        public static Player[] GetPlayersInParty(int partyId)
        {
            if (parties.TryGetValue(partyId, out Party party))
            {
                string[] memberNames = party.members;
                List<Player> players = new List<Player>();
                foreach (string memberName in memberNames)
                {
                    Player player = GetPlayerByName(memberName);
                    if (player != null)
                        players.Add(player);
                }
                return players.ToArray();
            }
            return new Player[0];
        }

        public static Player GetPlayerByName(string playerName)
        {
            Player[] players = GameObject.FindObjectsOfType<Player>();
            foreach (Player player in players)
            {
                if (player.name == playerName)
                    return player;
            }
            return null;
        }

    }

    public partial class Skills
    {
        public Transform rocketMountLeft;
        public Transform rocketMountRight;
        public void AddOrRefreshBuffWithEffects(Buff buff, Entity target)
        {
            if (buff.data is BuffSkill buffSkill)
            {
                buffSkill.OnApplyBuff(target);
            }

            AddOrRefreshBuff(buff);

            // Speed boost — uses buff struct directly (safe, buff is already in list now)
            if (buff.speedBonus > 0)
            {
                PlayerCharacterControllerMovement pccm = target.GetComponent<PlayerCharacterControllerMovement>();
                if (pccm != null) pccm.runSpeed += buff.speedBonus;
            }
        }

        public void RemoveBuffWithEffects(int index, Entity target)
        {
            Buff buff = buffs[index];
            if (buff.data is BuffSkill buffSkill)
                buffSkill.OnRemoveBuff(target);

            buffs.RemoveAt(index);
        }

    }
    // Partial class extension for UIRespawn - handles delayed respawn with scene loading
    // Place this in a separate file: UIRespawn.DelayedRespawn.cs


    public partial class Combat
    {
        [Header("heal Popup")]
        public GameObject healPopupPrefab;
        [Client]
        
        void ShowHealPopup(int amount)
        {
            if (healPopupPrefab != null)  // <-- was damagePopupPrefab
            {
                Bounds bounds = collider.bounds;
                Vector3 position = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                GameObject popup = Instantiate(healPopupPrefab, position, Quaternion.identity);
                TextMeshPro tmp = popup.GetComponentInChildren<TextMeshPro>();
                tmp.text = "+" + amount;
                tmp.color = Color.green;
            }
        }

        [ClientRpc]
        public void RpcOnReceivedHeal(int amount)
        {
            ShowHealPopup(amount);
        }

        [Server]
        public void BreakInvisibilityOnHit(Entity victim)
        {
            if (victim.isInvisible)
                victim.isInvisible = false;
        }
    }

    public partial class Health
    {
        public override int current
        {
            get => base.current;
            set
            {
                int oldValue = base.current;
                base.current = value;

                int delta = base.current - oldValue;
                if (delta >= 5 && NetworkServer.active)
                {
                    Combat combat = GetComponent<Combat>();
                    if (combat != null) combat.RpcOnReceivedHeal(delta);
                }
            }
        }
    }


    public partial class UITarget : MonoBehaviour
    {
        [Header("Debuffs")]
        public Transform debuffsPanel;
        public UIBuffSlot debuffSlotPrefab; // reuse the same prefab, just tint it red
        void LateUpdate()
        {
            Player player = Player.localPlayer;
            if (player == null) return;

            Entity target = player.nextTarget ?? player.target;
            if (target != null && target != player)
                UpdateDebuffs(target);
            else if (debuffsPanel != null)
                debuffsPanel.gameObject.SetActive(false);
        }
        void UpdateDebuffs(Entity target)
        {
            DebuffController dc = target.GetComponent<DebuffController>();
            if (dc == null)
            {
                debuffsPanel.gameObject.SetActive(false);
                return;
            }

            debuffsPanel.gameObject.SetActive(true);

            UIUtils.BalancePrefabs(debuffSlotPrefab.gameObject, dc.debuffs.Count, debuffsPanel);
            for (int i = 0; i < dc.debuffs.Count; ++i)
            {
                DebuffSlot debuff = dc.debuffs[i];
                UIBuffSlot slot = debuffsPanel.GetChild(i).GetComponent<UIBuffSlot>();

                slot.image.color = Color.red; // tint red so players know it's a debuff
                slot.image.sprite = debuff.data?.image;
                slot.slider.maxValue = debuff.data != null ? debuff.data.duration.Get(debuff.level) : 1;
                slot.slider.value = debuff.TimeRemaining();

                if (slot.tooltip.IsVisible())
                    slot.tooltip.text = debuff.data != null ? debuff.data.description : debuff.name;
            }
        }
    }
    public abstract partial class BuffSkill : BonusSkill
    {
        public bool grantsInvisibility;
        public float invisibilityDuration = 10f;
        public override void OnCastFinished(Entity caster)
        {
            Debug.Log($"OnCastFinished called! grantsInvisibility={grantsInvisibility}, isServer={NetworkServer.active}");
            base.OnCastFinished(caster);
            OnApplyBuff(caster);
        }

        Coroutine invisCoroutine;

        public void OnApplyBuff(Entity target)
        {
            if (!grantsInvisibility) return;
            if (!NetworkServer.active) return;

            if (target.isInvisible)
            {
                if (invisCoroutine != null) { target.StopCoroutine(invisCoroutine); invisCoroutine = null; }
                target.isInvisible = false;
            }
            else
            {
                target.isInvisible = true;
                if (invisibilityDuration > 0f)
                    invisCoroutine = target.StartCoroutine(RemoveInvisibility(target, invisibilityDuration));
                // if invisibilityDuration is 0, stays invisible forever until recast
            }
        }

        IEnumerator RemoveInvisibility(Entity target, float duration)
        {
            yield return new WaitForSeconds(duration);
            target.isInvisible = false;
            invisCoroutine = null;
        }

        

        public void OnRemoveBuff(Entity target)
        {
            if (!grantsInvisibility) return;
            if (!NetworkServer.active) return;
            target.isInvisible = false;
        }
    }


}
*/
