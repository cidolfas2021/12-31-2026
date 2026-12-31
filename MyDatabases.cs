
using Mirror;
using SQLite;
using System;
using System.Collections.Generic;
using UnityEngine;
using System.Data;
using System.IO.Compression;
using System.IO;
using System.Text.RegularExpressions;
using System.Text;
using System.Collections;
using System.Linq;
using Heathen.SteamworksIntegration.API;





namespace uMMORPG
{
    public partial class MyDatabases : NetworkBehaviour
    {
        public static MyDatabases singleton;

        // ❌ THIS WAS THE PROBLEM - Syncing thousands of costume items!
        // public class SyncListItemSlot : SyncList<ItemSlot> { }
        // public SyncListItemSlot slots = new SyncListItemSlot();

        // ✅ FIX: Make slots a regular List (server-only, not synced)
        [System.NonSerialized] // Don't even try to serialize this
        public List<ItemSlot> slots = new List<ItemSlot>();

        // ✅ Keep auctions as SyncList (clients need to see this)
        public class SyncListCharacterAuction : SyncList<CharacterAuction> { }
        public SyncListCharacterAuction auctions = new SyncListCharacterAuction();

        public AppearanceLibrary library;


        void Awake()
        {
            singleton = this;

            if (Database.singleton != null)
            {
                Database.singleton.onCharacterLoad.AddListener(OnCharacterLoaded);
            }
            Debug.Log($"[{Time.realtimeSinceStartup:F2}s] MyDatabases.Awake complete (lightweight)");
        }

        [Server]
        public List<character_leaderboard> GetAllPlayerStats()
        {
            if (Database.singleton == null || Database.singleton.connection == null)
            {
                Debug.LogError("Database connection not initialized.");
                return new List<character_leaderboard>();
            }
            try
            {
                return Database.singleton.connection.Table<character_leaderboard>().ToList();
            }
            catch (Exception ex)
            {
                Debug.LogError("Failed to get all player stats: " + ex.Message);
                return new List<character_leaderboard>();
            }
        }

        /// <summary>
        /// Gets player stats by steamId and name. Used to find existing characters.
        /// </summary>
        [Server]
        public character_leaderboard GetPlayerStatsBySteamIdAndName(string steamId, string name)
        {
            if (Database.singleton == null || Database.singleton.connection == null)
            {
                Debug.LogError("Database connection not initialized.");
                return null;
            }

            try
            {
                return Database.singleton.connection
                    .Table<character_leaderboard>()
                    .FirstOrDefault(s => s.steamId == steamId && s.name == name);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to get player stats for {name}: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Saves or updates player stats. Assumes player already has a valid characterId.
        /// </summary>
        [Server]
        public void SavePlayerStatsSafe(Player player)
        {
            if (player == null || string.IsNullOrWhiteSpace(player.characterId)) return;

            var db = Database.singleton.connection;

            // Get all entries for this characterId
            var duplicates = db.Table<character_leaderboard>()
                               .Where(r => r.characterId == player.characterId)
                               .ToList();

            character_leaderboard target;

            if (duplicates.Count == 0)
            {
                // No existing entry → insert new
                target = new character_leaderboard
                {
                    characterId = player.characterId,
                    steamId = player.id.ToString(),
                    name = player.name,
                    level = player.level.current,
                    deaths = player.totalDeaths,
                    playerKills = player.totalPlayerKills,
                    goonKills = player.totalGoonKills,
                    bossKills = player.totalBossKills
                };

                db.Insert(target);
                return;
            }
            else
            {
                // Consolidate duplicates
                target = duplicates[0]; // pick first as the one to keep

                foreach (var dup in duplicates.Skip(1))
                {
                    // Merge max stats
                    target.level = Math.Max(target.level, dup.level);
                    target.deaths = Math.Max(target.deaths, dup.deaths);
                    target.playerKills = Math.Max(target.playerKills, dup.playerKills);
                    target.goonKills = Math.Max(target.goonKills, dup.goonKills);
                    target.bossKills = Math.Max(target.bossKills, dup.bossKills);

                    // Remove the duplicate row
                    db.Delete(dup);
                }

                // Merge current player stats as well
                target.level = Math.Max(target.level, player.level.current);
                target.deaths = Math.Max(target.deaths, player.totalDeaths);
                target.playerKills = Math.Max(target.playerKills, player.totalPlayerKills);
                target.goonKills = Math.Max(target.goonKills, player.totalGoonKills);
                target.bossKills = Math.Max(target.bossKills, player.totalBossKills);

                db.Update(target);
            }
        }
        /// <summary>
        /// Loads player stats from database. Assumes player already has a valid characterId.
        /// </summary>
        [Server]
        public void LoadPlayerStats(Player player)
        {
            if (player == null) return;

            if (Database.singleton == null || Database.singleton.connection == null)
            {
                Debug.LogError("Database connection not initialized.");
                return;
            }

            // CharacterId should already be set by LeaderboardManager.EnsurePlayerHasCharacterId
            if (string.IsNullOrWhiteSpace(player.characterId))
            {
                Debug.LogError($"Player {player.name} has no characterId! Cannot load stats.");
                return;
            }

            try
            {
                // Load by characterId (the primary key)
                var stats = Database.singleton.connection
                    .Table<character_leaderboard>()
                    .FirstOrDefault(s => s.characterId == player.characterId);

                if (stats != null)
                {
                    player.level.current = stats.level;
                    player.totalDeaths = stats.deaths;
                    player.totalPlayerKills = stats.playerKills;
                    player.totalGoonKills = stats.goonKills;
                    player.totalBossKills = stats.bossKills;

                    Debug.Log($"Loaded stats for {player.name}: Lvl {stats.level}, Kills {stats.goonKills}");
                }
                else
                {
                    Debug.Log($"No existing stats found for {player.name} ({player.characterId}) - new character");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to load stats for {player.name}: {ex}");
            }
        }
        // Make sure all items have at least amount = 1 if they have an item
        void EnsureAmounts(ScriptableItemAndAmount[] list)
        {
            if (list == null) return;
            for (int i = 0; i < list.Length; ++i)
            {
                if (list[i].item != null && list[i].amount == 0)
                    list[i].amount = 1;
            }
        }

        public void InitializeDefaultAppearances()
        {
            if (library == null)
            {
                Debug.LogError("AppearanceLibrary is not assigned to MyDatabases!");
                return;
            }

            slots.Clear();
            List<ScriptableItemAndAmount> allAppearances = new List<ScriptableItemAndAmount>();

            // ✅ Load from the library
            allAppearances.AddRange(library.helmetAppearances);
            allAppearances.AddRange(library.maskAppearances);
            allAppearances.AddRange(library.shoulderAppearances);
            allAppearances.AddRange(library.chestAppearances);
            allAppearances.AddRange(library.capesAppearances);
            allAppearances.AddRange(library.beltsAppearances);
            allAppearances.AddRange(library.legsAppearances);
            allAppearances.AddRange(library.bootsAppearances);
            allAppearances.AddRange(library.glovesAppearances);

            foreach (var group in library.mainhandGroups)
                if (group?.appearances != null)
                    allAppearances.AddRange(group.appearances);

            foreach (var group in library.offhandGroups)
                if (group?.appearances != null)
                    allAppearances.AddRange(group.appearances);

            for (int i = 0; i < allAppearances.Count; ++i)
            {
                var appearance = allAppearances[i];
                if (appearance.item != null && appearance.amount > 0)
                    slots.Add(new ItemSlot(new Item(appearance.item), appearance.amount));
                else
                    slots.Add(new ItemSlot());
            }

            Debug.Log($"Initialized slots with {slots.Count} items from AppearanceLibrary");
        }







        // Make sure all items have at least amount = 1 if they have an item



        // KEEP THIS EXACTLY AS IT IS - Don't change it!


        // Replace these methods in MyDatabases.cs

        public void CharacterSaveCostumes(Player player, bool online, bool useTransaction = true)
        {
            if (player == null || player.equipment == null || player.inventory == null)
                return;

            Debug.Log($">>> CharacterSaveCostumes START for {player.name} <<<");

            if (useTransaction)
                Database.singleton.connection.BeginTransaction();

            // ✅ SAVE REGULAR ITEMS FIRST (to normal tables)
            Database.singleton.SaveEquipment((PlayerEquipment)player.equipment);
            Database.singleton.SaveInventory(player.inventory);

            // ✅ THEN save costume items (to costume tables)
            Database.singleton.SaveCostumeEquipment((PlayerEquipment)player.equipment);
            Database.singleton.SaveCostumeInventory(player.inventory);

            // ✅ Clean up: remove costume slots from normal tables
            CleanupNormalTablesAfterCostumeSave(player);

            Database.singleton.onCharacterSave.Invoke(player);

            if (useTransaction)
                Database.singleton.connection.Commit();

            Debug.Log($">>> CharacterSaveCostumes END for {player.name} <<<");
        }

        private void CleanupNormalTablesAfterCostumeSave(Player player)
        {
            Debug.Log($"=== CleanupNormalTables for {player.name} ===");
            var conn = Database.singleton.connection;

            // ✅ Get all costume entries (both types)
            var costumeSlots = conn.Query<character_costume>(
                "SELECT type, slot FROM character_costume WHERE character=?",
                player.name);

            foreach (var costume in costumeSlots)
            {
                if (costume.type == "equipment")
                {
                    // Delete from normal equipment table
                    conn.Execute(
                        "DELETE FROM character_equipment WHERE character=? AND slot=?",
                        player.name, costume.slot);
                }
                else if (costume.type == "inventory")
                {
                    // Delete from normal inventory table
                    conn.Execute(
                        "DELETE FROM character_inventory WHERE character=? AND slot=?",
                        player.name, costume.slot);
                }
            }

            Debug.Log($"=== CleanupNormalTables END ===");
        }


        public void CharacterSaveManyCostumes(IEnumerable<Player> players, bool online = true)
        {
            Database.singleton.connection.BeginTransaction();
            foreach (Player player in players)
                CharacterSaveCostumes(player, online, false);
            Database.singleton.connection.Commit();
        }

        // ✅ NEW METHOD: Remove items with costumeHash from normal database tables
       

        public void SavePlayers()
        {
            CharacterSaveManyCostumes(Player.onlinePlayers.Values);
            if (Player.onlinePlayers.Count > 0)
                Debug.Log("Saved " + Player.onlinePlayers.Count + " player(s)' costumes.");
        }
        private bool isInitialized = false;


        void OnCharacterLoaded(Player player)
        {
            if (player != null && player.inventory != null && player.equipment != null)
            {
                Debug.Log($"Deferring costume load for {player.name}");

                // ✅ DON'T load costumes immediately - wait until player is in world
                // This prevents blocking the scene load
            }
        }

        IEnumerator SpawnBuffEffectsDelayed(Player player)
        {
            // Wait a few frames for player to be fully initialized
            yield return null;
            yield return null;
            yield return null;

            if (player == null || player.skills == null)
            {
                Debug.LogWarning("Player or skills null, can't spawn buff effects");
                yield break;
            }

            Debug.Log($"Spawning buff effects for {player.name}");

            PlayerSkills skills = (PlayerSkills)player.skills;

            foreach (Buff buff in skills.buffs)
            {
                // Look up the skill data
                if (ScriptableSkill.All.TryGetValue(buff.name.GetStableHashCode(), out ScriptableSkill skillData))
                {
                    // Only spawn if it's a BuffSkill
                    if (skillData is BuffSkill buffSkill)
                    {
                        buffSkill.SpawnEffect(player, player);
                        Debug.Log($"Spawned buff effect for {buff.name}");
                    }
                }
            }

            Debug.Log($"Finished spawning buff effects for {player.name}");
        }

        IEnumerator LoadCostumesDelayed(Player player)
        {
            // ✅ Wait until scene is fully loaded
            yield return new WaitForSeconds(1f);

            if (player == null) yield break;

            Debug.Log($"Loading costume customizations for {player.name}");

            // Clean up duplicates
            Database.singleton.CleanupDuplicateCostumeEntries(player.name);

            // Load inventory (fast)
            Database.singleton.LoadCostumeInventory(player.inventory);

            // Load equipment (slower)
            bool costumesLoaded = false;
            Action refreshCallback = () =>
            {
                if (player.bs != null)
                {
                    // Refresh visuals
                    for (int i = 0; i < player.equipment.slots.Count; i++)
                    {
                        var slot = player.equipment.slots[i];
                        if (slot.amount > 0 && slot.item.hash != 0)
                        {
                            try
                            {
                                if (slot.item.data != null)
                                    player.bs.RefreshLocationdatacostume(i);
                            }
                            catch (Exception ex)
                            {
                                Debug.LogWarning($"Could not refresh slot {i}: {ex.Message}");
                            }
                        }
                    }

                    player.bs.RefreshUMAEquipmentVisuals();
                    player.bs.StartCoroutine(ApplyEnchantsAfterCostumeLoad(player.bs));
                }
                costumesLoaded = true;
            };

            Database.singleton.LoadCostumeEquipment((PlayerEquipment)player.equipment, refreshCallback);

            yield return new WaitUntil(() => costumesLoaded);
            Debug.Log($"✅ Costumes loaded for {player.name}");
        }

        // ✅ NEW: Apply enchants after costume load completes
        private IEnumerator ApplyEnchantsAfterCostumeLoad(battlescripts bs)
        {
            yield return new WaitForSeconds(0.3f);

            // Wait for hands
            int maxWait = 30;
            int waited = 0;
            while (waited < maxWait)
            {
                Transform mainHand = bs.FindInChildren(bs.transform, "mainhand");
                Transform offHand = bs.FindInChildren(bs.transform, "offhand");

                if (mainHand != null && offHand != null)
                {
                    Debug.Log("✅ [LoadCostumes] Applying enchants");
                    bs.ApplyWeaponEnchantVisuals();
                    
                    yield break;
                }

                waited++;
                yield return new WaitForSeconds(0.1f);
            }
        }
        public override void OnStartServer()
        {
            // Don't initialize here anymore - will be called explicitly
            Debug.Log($"[{Time.realtimeSinceStartup:F2}s] MyDatabases.OnStartServer - deferring initialization");

        }

        // Call this when you actually need the database initialized


        // Returns slots from source where the slot's item data matches any item in arr
        List<(ItemSlot slot, int realIndex)> GetSlotsFrom(ScriptableItemAndAmount[] arr, List<ItemSlot> source)
        {
            List<(ItemSlot, int)> result = new();
            if (arr == null) return result;

            // Create a HashSet of ScriptableItems for fast lookup
            HashSet<ScriptableItem> allowedItems = new(arr.Select(x => x.item));

            for (int i = 0; i < source.Count; ++i)
            {
                ItemSlot s = source[i];
                if (s.amount > 0 && s.item.data != null && allowedItems.Contains(s.item.data))
                {
                    result.Add((s, i));
                }
            }
            return result;
        }


        [Server]
        public void LoadAuctionsFromDB()
        {
            auctions.Clear();
            var dbAuctions = Database.GetAllAuctions();

            foreach (var dbAuction in dbAuctions)
            {
                Debug.Log($"Loading auction id={dbAuction.id}, name={dbAuction.name}, seller={dbAuction.character}");

                CharacterAuction auction = new CharacterAuction
                {
                    id = dbAuction.id,
                    seller = dbAuction.character,
                    itemName = dbAuction.name,
                    amount = dbAuction.amount,
                    gold = dbAuction.gold,
                    name = dbAuction.name,
                    slot = new ItemSlot()
                };

                if (ScriptableItem.All.TryGetValue(Extensions.GetStableHashCode(dbAuction.name), out var itemData))
                {
                    auction.slot = new ItemSlot(new Item(itemData), dbAuction.amount);
                }

                auctions.Add(auction);
            }
        }

        [Server]
        public void AddAuction(CharacterAuction auction)
        {
            auctions.Add(auction);
        }

        [Server]
        public void RemoveAuction(CharacterAuction auction)
        {
            auctions.Remove(auction);
        }

        [Server]
        public void Clear()
        {
            auctions.Clear();
        }
    }

    [System.Serializable]
    public class CharacterAuction
    {
        public int id;  // MUST be set to the DB row's id
        public ItemSlot slot;
        public int amount;
        public long gold;
        public string seller;
        public string name;
        public string itemName;
        public int itemLevel;
    }

    [System.Serializable]
    public class WeaponAppearanceGroup
    {
        public string type; // e.g., "Sword", "Axe", etc.
        public ScriptableItemAndAmount[] appearances;
    }

   

    [System.Serializable]
    public class ItemSlotArrayWrapper { public ItemSlot[] items; public ItemSlotArrayWrapper(ItemSlot[] i) => items = i; }
    public partial class Database
    {
        private static string connectionString;

        public void LoadPreviewEquipment(Player player)
        {
            LoadInventory(player.inventory);
            LoadEquipment((PlayerEquipment)player.equipment);
            LoadCostumeInventory(player.inventory);
            LoadCostumeEquipment((PlayerEquipment)player.equipment, null);
        }

        public static void Initialize(string dbPath)
        {
            connectionString = $"URI=file:{dbPath}";
        }
        // Run once to clean up existing duplicates
        /// <summary>
        /// Removes any duplicate costume entries that exist in both inventory and equipment
        /// </summary>
        public void CleanupDuplicateCostumeEntries(string characterName)
        {
            if (connection == null)
            {
                Debug.LogError("Database connection is null!");
                return;
            }

            try
            {
                // Get all equipped items
                var equippedItems = connection.Query<character_costume>(
                    "SELECT * FROM character_costume WHERE character=? AND type='equipment'",
                    characterName);

                // Remove those items from costume inventory
                foreach (var item in equippedItems)
                {
                    int deleted = connection.Execute(
                        "DELETE FROM character_costume WHERE character=? AND type='inventory' AND name=?",
                        characterName, item.name);

                    if (deleted > 0)
                    {
                        Debug.Log($"Removed {deleted} duplicate costume inventory entries for equipped item: {item.name}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"CleanupDuplicateCostumeEntries failed for {characterName}: {ex.Message}");
            }
        }
        private bool IsItemEquipped(Item item, PlayerEquipment equipment)
        {
            foreach (var slot in equipment.slots)
            {
                if (slot.amount > 0 &&
                    slot.item.name == item.name &&
                    slot.item.itemID == item.itemID &&
                    slot.item.costumeHash == item.costumeHash &&
                    slot.item.enchant == item.enchant)  // ✅ ADD THIS
                {
                    return true;
                }
            }
            return false;
        }
        public WeaponEnchantEffect.EnchantType GetCostumeEnchant(string characterName, int slotIndex, long itemHash, int amount)
        {
            // ✅ FIX: Load rows first, THEN filter in C# (not in SQL)
            var rows = connection.Table<character_costume>()
                .Where(x => x.character == characterName &&
                            x.slot == slotIndex &&
                            x.type == "equipment")
                .ToList(); // ← Execute SQL query first

            // ✅ NOW filter by hash in C# code
            var row = rows.FirstOrDefault(x => x.name.GetStableHashCode() == itemHash);

            if (row == null) return WeaponEnchantEffect.EnchantType.NONE;
            return (WeaponEnchantEffect.EnchantType)row.enchant;
        }
        public void SaveCostumeInventory(PlayerInventory inventory)
        {
            Debug.Log($"=== SaveCostumeInventory for {inventory.name} ===");
            Player player = Player.onlinePlayers[inventory.name];
            string characterName = player.name;
            PlayerEquipment equipment = (PlayerEquipment)player.equipment;

            // ✅ STEP 1: Get all current costume inventory entries from DB
            var existingEntries = connection.Query<character_costume>(
                "SELECT * FROM character_costume WHERE character=? AND type='inventory'",
                characterName);

            // ✅ STEP 2: Track which slots we're saving
            HashSet<int> savedSlots = new HashSet<int>();

            int savedCount = 0;
            for (int i = 0; i < inventory.slots.Count; ++i)
            {
                ItemSlot slot = inventory.slots[i];

                if (slot.amount > 0 && slot.item.data is WeaponItem)
                {
                    bool hasEnchant = slot.item.enchant != WeaponEnchantEffect.EnchantType.NONE;
                    bool hasCostume = slot.item.costumeHash != 0 && slot.item.costumeHash != slot.item.hash;

                    if (hasEnchant || hasCostume)
                    {
                        bool isEquipped = IsItemEquipped(slot.item, equipment);
                        if (!isEquipped)
                        {
                            connection.InsertOrReplace(new character_costume
                            {
                                character = characterName,
                                name = slot.item.name,
                                slot = i,
                                amount = slot.amount,
                                costumeHash = slot.item.costumeHash,
                                itemId = slot.item.itemID,
                                type = "inventory",
                                enchant = (int)slot.item.enchant
                            });
                            savedSlots.Add(i);
                            savedCount++;
                            Debug.Log($"  Saved inventory slot {i}: {slot.item.name}");
                        }
                    }
                }
            }

            // ✅ STEP 3: Delete old entries for slots that no longer have items
            foreach (var oldEntry in existingEntries)
            {
                if (!savedSlots.Contains(oldEntry.slot))
                {
                    connection.Execute(
                        "DELETE FROM character_costume WHERE character=? AND type='inventory' AND slot=?",
                        characterName, oldEntry.slot);
                    Debug.Log($"  🗑️ Deleted old inventory entry at slot {oldEntry.slot}");
                }
            }

            Debug.Log($"  Total saved: {savedCount}");
        }

        public void SaveCostumeEquipment(PlayerEquipment equipment)
        {
            string characterName = equipment.name;
            Debug.Log($"=== SaveCostumeEquipment for {characterName} ===");

            // ✅ STEP 1: Get all current costume equipment entries from DB
            var existingEntries = connection.Query<character_costume>(
                "SELECT * FROM character_costume WHERE character=? AND type='equipment'",
                characterName);

            // ✅ STEP 2: Track which slots we're saving
            HashSet<int> savedSlots = new HashSet<int>();

            int savedCount = 0;
            for (int i = 0; i < equipment.slots.Count; ++i)
            {
                ItemSlot slot = equipment.slots[i];

                if (slot.amount > 0 && slot.item.data is WeaponItem)
                {
                    bool hasEnchant = slot.item.enchant != WeaponEnchantEffect.EnchantType.NONE;
                    bool hasCostume = slot.item.costumeHash != 0 && slot.item.costumeHash != slot.item.hash;

                    if (hasEnchant || hasCostume)
                    {
                        connection.InsertOrReplace(new character_costume
                        {
                            character = characterName,
                            name = slot.item.name,
                            slot = i,
                            amount = slot.amount,
                            costumeHash = slot.item.costumeHash,
                            itemId = slot.item.itemID,
                            type = "equipment",
                            enchant = (int)slot.item.enchant
                        });
                        savedSlots.Add(i);
                        savedCount++;
                        Debug.Log($"  ✅ Saved equipment slot {i}: {slot.item.name}");
                    }
                }
            }

            // ✅ STEP 3: Delete old entries for slots that are no longer equipped
            foreach (var oldEntry in existingEntries)
            {
                if (!savedSlots.Contains(oldEntry.slot))
                {
                    connection.Execute(
                        "DELETE FROM character_costume WHERE character=? AND type='equipment' AND slot=?",
                        characterName, oldEntry.slot);
                    Debug.Log($"  🗑️ Deleted old equipment entry at slot {oldEntry.slot}");
                }
            }

            Debug.Log($"  Total equipment rows saved: {savedCount}");
        }
        public MailMessage GetMailMessage(string characterName, int mailId)
        {
            using (var connection = new SQLiteConnection(connectionString))
            {
                return connection.Table<MailMessage>()
                                 .FirstOrDefault(m => m.characterName == characterName && m.id == mailId);
            }
        }
        public bool TryGetMailMessage(string characterName, int mailId, out MailMessage result)
        {
            result = GetMailMessage(characterName, mailId);
            return result != null;
        }
        public static MailMessage LoadMailBySentAt(string playerName, string sentAt)
        {
            using (var conn = Player.GetConnection())
            {
                return conn.Table<MailMessage>().FirstOrDefault(m => m.recipient == playerName && m.sentAt == sentAt);
            }
        }
        
        // Call this from your Connect() to create the appearance table
        public static character_appearance GetDefaultAppearance()
        {
            return new character_appearance
            {
                hairIndex = 0,
                beardIndex = 0,
                eyebrowIndex = 0,
                tattooIndex = 0,

                // Black hair = #000000FF (RGBA hex)
                hairColor = "000000FF",

                // Blue eyes = #0000FFFF
                eyeColor = "0000FFFF",

                // Light brown skin = #CC9966FF (approximate RGBA)
                skinColor = "FFFFFFFF",

                // Defaults for costume

            };
        }

        public void CreateLeaderboardTable()
        {
            connection.CreateTable<character_leaderboard>();
        }
        public void CreateAppearanceTable()
        {
            connection.CreateTable<character_appearance>();
        }

        public void CreateCostumeTable()
        {
            connection.CreateTable<character_costume>();
            try
            {
                connection.Execute("ALTER TABLE character_costume ADD COLUMN enchant INTEGER DEFAULT 0;");
            }
            catch
            {
                // ignore if the column already exists
            }

            try
            {
                connection.Execute("ALTER TABLE character_inventory ADD COLUMN enchant INTEGER DEFAULT 0;");
            }
            catch
            {
                // ignore if the column already exists
            }

        }

        public void CreateAuctionTable()
        {
            connection.CreateTable<character_auction>();
        }

        public void CreateMailTable()
        {
            connection.CreateTable<MailMessage>();
        }

        public void SaveCharacterAppearance(character_appearance appearance)
        {
            var existing = connection.Table<character_appearance>().FirstOrDefault(a => a.character == appearance.character);
            if (existing == null)
            {
                connection.Insert(appearance);
            }
            else
            {
                // Update standard appearance fields
                existing.compressedDna = appearance.compressedDna;
                existing.hairIndex = appearance.hairIndex;
                existing.beardIndex = appearance.beardIndex;
                existing.eyebrowIndex = appearance.eyebrowIndex;
                existing.tattooIndex = appearance.tattooIndex;
                existing.hairColor = appearance.hairColor;
                existing.eyeColor = appearance.eyeColor;
                existing.skinColor = appearance.skinColor;

                // Costume-related fields


                connection.Update(existing);
            }
        }


        public void LoadCostumeInventory(PlayerInventory inventory)
        {
            List<character_costume> rows = connection.Query<character_costume>(
                "SELECT * FROM character_costume WHERE character=? AND type='inventory'", inventory.name);
            if (rows.Count == 0)
            {
                Debug.Log("No costume inventory rows found. Keeping normal inventory.");
                return;
            }
            Debug.Log($"Loading {rows.Count} costume inventory rows for {inventory.name}");

            // Clear slots that will be replaced
            foreach (character_costume row in rows)
            {
                if (row.slot >= 0 && row.slot < inventory.slots.Count)
                {
                    inventory.slots[row.slot] = new ItemSlot();
                }
            }

            // Load costume items
            foreach (character_costume row in rows)
            {
                int itemHash = row.name.GetStableHashCode();
                if (itemHash == 0)
                {
                    Debug.LogWarning($"Skipping costume row with invalid name '{row.name}'");
                    continue;
                }

                if (ScriptableItem.All.TryGetValue(itemHash, out ScriptableItem itemData) && itemData != null)
                {
                    // ✅ Set enchant on the Item itself
                    Item item = new Item(itemData)
                    {
                        costumeHash = row.costumeHash,
                        enchant = (WeaponEnchantEffect.EnchantType)row.enchant  // ✅ Here!
                    };

                    // ✅ Slot no longer has enchant field
                    ItemSlot slot = new ItemSlot(item, row.amount);

                    int slotIndex = row.slot;
                    if (slotIndex < 0 || slotIndex >= inventory.slots.Count)
                    {
                        Debug.LogWarning($"Invalid inventory slot index {slotIndex}");
                        continue;
                    }

                    inventory.slots[slotIndex] = slot;
                    Debug.Log($"Loaded item '{row.name}' with enchant {slot.item.enchant} into slot {slotIndex}");
                }
                else
                {
                    Debug.LogWarning($"No ScriptableItem found for '{row.name}'");
                }
            }
        }

        public void LoadCostumeEquipment(PlayerEquipment equipment, Action onComplete = null)
        {
            if (equipment == null)
            {
                Debug.LogError("❌ LoadCostumeEquipment: equipment is null");
                onComplete?.Invoke();
                return;
            }
            Player player = equipment.GetComponent<Player>();
            if (player == null)
            {
                Debug.LogError("❌ LoadCostumeEquipment: could not find Player component");
                onComplete?.Invoke();
                return;
            }

            string characterName = player.name;
            List<character_costume> rows = connection.Query<character_costume>(
                "SELECT * FROM character_costume WHERE character=? AND type='equipment'", characterName);

            Debug.Log($"📥 LoadCostumeEquipment: Found {rows.Count} rows for {characterName}");

            if (rows.Count == 0)
            {
                Debug.Log($"No costume equipment found for {characterName}");
                onComplete?.Invoke();
                return;
            }

            // ✅ CHANGED: Don't clear - just overwrite with costume data
            foreach (character_costume row in rows)
            {
                Debug.Log($"📥 Loading slot {row.slot}: {row.name}, enchant={row.enchant}");

                if (!ScriptableItem.All.TryGetValue(row.name.GetStableHashCode(), out ScriptableItem itemData))
                {
                    Debug.LogWarning($"⚠️ Missing ScriptableItem for {row.name}");
                    continue;
                }

                if (equipment.slots == null || row.slot < 0 || row.slot >= equipment.slots.Count)
                {
                    Debug.LogError($"❌ Slot index {row.slot} out of range");
                    continue;
                }


                // ✅ Update the existing item with costume/enchant data
                // ✅ Update the existing item with costume/enchant data
                ItemSlot existingSlot = equipment.slots[row.slot];
                if (existingSlot.amount > 0 && existingSlot.item.name == row.name)
                {
                    // Create NEW item instead of modifying a copy
                    Item item = new Item(itemData)
                    {
                        costumeHash = row.costumeHash,
                        enchant = (WeaponEnchantEffect.EnchantType)row.enchant
                    };
                    equipment.slots[row.slot] = new ItemSlot(item, existingSlot.amount);
                    Debug.Log($"✅ Updated slot {row.slot} with enchant {item.enchant}");
                }
                else  // ✅ ADD THIS ELSE
                {
                    // No item in slot or different item - load fresh
                    Item item = new Item(itemData)
                    {
                        costumeHash = row.costumeHash,
                        enchant = (WeaponEnchantEffect.EnchantType)row.enchant
                    };
                    equipment.slots[row.slot] = new ItemSlot(item, row.amount);
                    Debug.Log($"✅ Loaded fresh item in slot {row.slot} with enchant {item.enchant}");
                }
            }

            onComplete?.Invoke();
        }
        public character_costume GetCostumeEquipment(string characterName, int slot)
        {
            if (string.IsNullOrEmpty(characterName))
            {
                Debug.LogError("GetCostumeEquipment called with null or empty characterName");
                return null;
            }

            if (connection == null)
            {
                Debug.LogError("GetCostumeEquipment: Database connection is null!");
                return null;
            }

            if (connection == null)
            {
                Debug.LogError("Database connection is null!");
                return null;
            }

            try
            {
                List<character_costume> rows = connection.Query<character_costume>(
                    "SELECT * FROM character_costume WHERE character=? AND type='equipment' AND slot=?", characterName, slot);

                if (rows.Count > 0)
                    return rows[0];

                Debug.LogWarning($"⚠️ GetCostumeEquipment: No costume found for character {characterName} slot {slot}");
                return null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Database query failed in GetCostumeEquipment: {ex.Message}");
                return null;
            }
        }
        public character_appearance LoadCharacterAppearance(string characterName)
        {
            Debug.Log("LoadCharacterAppearance called for: " + characterName);

            // Check input
            if (string.IsNullOrEmpty(characterName))
            {
                Debug.LogWarning("LoadCharacterAppearance: characterName is null or empty. Returning default appearance.");
                return GetDefaultAppearance();
            }

            // Check DB connection
            if (connection == null)
            {
                Debug.LogError("LoadCharacterAppearance: Database connection is null! Returning default appearance.");
                return GetDefaultAppearance();
            }

            try
            {
                // Ensure the table exists first
                connection.CreateTable<character_appearance>();

                // Attempt to load the character appearance
                character_appearance result = connection.Table<character_appearance>()
                                                        .FirstOrDefault(a => a.character == characterName);

                if (result == null)
                {
                    Debug.LogWarning($"LoadCharacterAppearance: No appearance found for {characterName}. Using default.");
                    return GetDefaultAppearance();
                }

                return result;
            }
            catch (SQLite.SQLiteException sqlEx)
            {
                Debug.LogError($"LoadCharacterAppearance: SQLite exception: {sqlEx.Message}. Returning default appearance.");
                return GetDefaultAppearance();
            }
            catch (Exception ex)
            {
                Debug.LogError($"LoadCharacterAppearance: Unexpected exception: {ex.Message}. Returning default appearance.");
                return GetDefaultAppearance();
            }
        }

        public static void UpdateMailMessage(MailMessage mail)
        {
            var connection = GetConnection();
            if (connection == null) return;

            connection.Update(mail);
        }
        public static void SaveMailMessage(MailMessage mail)
        {
            var connection = GetConnection();
            if (connection == null)
            {
                Debug.LogError("Database connection is null");
                return;
            }

            // Insert or replace mail record in the DB
            if (mail.id == 0)
            {
                connection.Insert(mail);
            }
            else
            {
                connection.Update(mail);
            }
        }


        

        public static void DeleteMail(MailMessage mail)
        {
            var connection = GetConnection();
            if (connection == null) return;

            connection.Delete<MailMessage>(mail.id);
        }

        public static void MarkMailAsRead(MailMessage mail)
        {
            var connection = GetConnection();
            if (connection == null) return;

            mail.isRead = true;
            connection.Update(mail);
        }

        public static bool DoesPlayerExist(string playerName)
        {
            var connection = GetConnection();
            if (connection == null)
            {
                Debug.LogError("Database connection is null");
                return false;
            }

            Debug.Log("Running DoesPlayerExist on DB file: " + connection.DatabasePath); // Add a DatabasePath property if needed

            string query = "SELECT COUNT(1) FROM characters WHERE name = ?";
            int count = connection.ExecuteScalar<int>(query, playerName);
            Debug.Log($"DoesPlayerExist('{playerName}') returned count = {count}");
            return count > 0;
        }

        

        public static void UpdateMailReadStatus(int id, bool isRead)
        {
            var connection = GetConnection();
            if (connection == null) return;

            var mail = connection.Find<MailMessage>(id);
            if (mail != null)
            {
                mail.isRead = isRead;
                connection.Update(mail);
            }
        }

        static string ConnectionString
        {
            get
            {
                return System.IO.Path.Combine(Application.persistentDataPath, "Database.sqlite");
            }
        }

        static SQLiteConnection GetConnection()
        {
            if (Database.singleton == null || Database.singleton.connection == null)
            {
                Debug.LogError("Database connection not initialized. Did you forget to call Connect()?");
                return null;
            }

            return Database.singleton.connection;
        }

        public static List<MailMessage> LoadMailForPlayer(string playerName)
        {
            var connection = GetConnection();
            if (connection == null) return new List<MailMessage>();

            return connection.Table<MailMessage>().Where(m => m.recipient == playerName).ToList();
        }

        static IDbDataParameter newParameter(IDbCommand cmd, string name, object value)
        {
            var param = cmd.CreateParameter();
            param.ParameterName = name;
            param.Value = value;
            return param;
        }

        static string SerializeItems(ItemSlot[] items)
        {
            return JsonUtility.ToJson(new ItemSlotWrapper { items = items });
        }

        static ItemSlot[] DeserializeItems(string json)
        {
            if (string.IsNullOrEmpty(json))
                return new ItemSlot[0];
            var wrapper = JsonUtility.FromJson<ItemSlotWrapper>(json);
            return wrapper.items ?? new ItemSlot[0];
        }

        [Serializable]
        class ItemSlotWrapper
        {
            public ItemSlot[] items;
        }
        public static bool IsValidWeaponForSlot(Item item, EquipmentSlotLocations slot)
        {
            if (item.data is ScriptableItem template)
            {
                // Check only weapon slots
                if (slot == EquipmentSlotLocations.MainHand || slot == EquipmentSlotLocations.OffHand)
                {
                    if (template is ScriptableItem weapon)
                    {
                        switch (slot)
                        {
                            case EquipmentSlotLocations.MainHand:
                                // Allow one-handed or two-handed weapons in main hand
                                return weapon.hands == ScriptableItem.HandsRequired.ONE_HANDED ||
                                       weapon.hands == ScriptableItem.HandsRequired.TWO_HANDED;

                            case EquipmentSlotLocations.OffHand:
                                // Only allow one-handed weapons or shields in offhand
                                return weapon.hands == ScriptableItem.HandsRequired.ONE_HANDED ||
                                       weapon.hands == ScriptableItem.HandsRequired.TWO_HANDED;

                            default:
                                return false;
                        }
                    }
                    else
                    {
                        // Not a weapon
                        return false;
                    }
                }

                // If it's not a hand slot, assume valid for now (or add logic for armor types etc.)
                return true;
            }

            return false;
        }
        // ↑ You should see existing Database methods above here

        public void FixMisplacedHumanSpawns(Vector3 humanSpawnPos, Vector3 orcSpawnPos, float detectionRadius = 5f)
        {
            if (connection == null)
            {
                Debug.LogError("[SpawnFix] Database connection is null. Aborting.");
                return;
            }

            string[] humanClasses = { "gladiator", "ranger", "wizard", "brawler", "assassin", "accuser", "redeemer", "sentry" };

            var allRows = connection.Query<character_position_row>(
                "SELECT name, x, y, z, class FROM characters");

            var humanRows = allRows.Where(r =>
                r.@class != null &&
                humanClasses.Any(c => r.@class.ToLower().Contains(c))
            ).ToList();

            if (humanRows.Count == 0)
            {
                Debug.Log("[SpawnFix] No human class characters found in database.");
                return;
            }

            int fixedCount = 0;
            foreach (var row in humanRows)
            {
                Vector3 savedPos = new Vector3(row.x, row.y, row.z);
                float distFromOrcSpawn = Vector3.Distance(savedPos, orcSpawnPos);

                if (distFromOrcSpawn <= detectionRadius)
                {
                    Debug.Log($"[SpawnFix] Fixing '{row.name}' (class: {row.@class}) " +
                              $"— was at {savedPos}, moving to {humanSpawnPos}");
                    connection.Execute(
                        "UPDATE characters SET x=?, y=?, z=? WHERE name=?",
                        humanSpawnPos.x, humanSpawnPos.y, humanSpawnPos.z, row.name);
                    fixedCount++;
                }
            }

            Debug.Log($"[SpawnFix] Complete. Fixed {fixedCount} of {humanRows.Count} human character(s).");
        }

        private class character_position_row
        {
            public string name { get; set; }
            public float x { get; set; }
            public float y { get; set; }
            public float z { get; set; }
            [Column("class")]
            public string @class { get; set; }
        }

       

        public bool ListItem(Player seller, int inventorySlot, long price)
        {
            if (inventorySlot < 0 || inventorySlot >= seller.inventory.slots.Count)
                return false;

            ItemSlot slot = seller.inventory.slots[inventorySlot];

            if (slot.item.hash == 0 || slot.amount <= 0 || price <= 0)
                return false;

            if (slot.item.data == null)
                return false;

            string type = "None";
            if (slot.item.data is EquipmentItem equipment)
            {
                // If you have equipmentSlot property in EquipmentItem, use it here
                // Otherwise assign a default string
                type = "Equipment";
            }

            string itemId = slot.item.name;  // Or slot.item.data.name if preferred
            int amount = slot.amount;

            // Clear the inventory slot
            seller.inventory.slots[inventorySlot] = default;

            character_auction auction = new character_auction
            {
                character = seller.name,
                type = type,
                slot = inventorySlot,
                name = slot.item.name,
                amount = amount,
                gold = price,
                itemId = itemId,
                createdAt = DateTime.UtcNow
            };

            Database.InsertAuction(auction);
            return true;
        }

        public bool BuyItem(Player buyer, int auctionId)
        {
            character_auction auction = Database.GetAuction(auctionId);
            if (auction == null) return false;

            if (buyer.gold < auction.gold) return false;

            // Convert auction.itemId to correct type for dictionary lookup
            // Replace 'int' with the actual key type of ScriptableItem.All
            if (!int.TryParse(auction.itemId, out int itemIdInt))
                return false;

            if (!ScriptableItem.All.TryGetValue(itemIdInt, out ScriptableItem template) || template == null)
                return false;

            Item newItem = new Item(template);

            if (!buyer.inventory.Add(newItem, auction.amount))
                return false;

            buyer.gold -= auction.gold;
            Database.AddPendingGold(auction.character, auction.gold);
            Database.RemoveAuction(auctionId);

            return true;
        }

        public void ClaimGold(Player seller)
        {
            long pending = Database.GetPendingGold(seller.name);
            if (pending > 0)
            {
                seller.gold += pending;
                Database.ClearPendingGold(seller.name);
            }
        }

        public static void InsertAuction(character_auction auction)
        {
            var conn = Database.singleton.connection;
            conn.Insert(auction);
            auction.id = (int)conn.ExecuteScalar<long>("SELECT last_insert_rowid()");
        }
        public static void RemoveAuction(int id)
        {
            var conn = Database.singleton.connection;
            int rowsAffected = conn.Execute("DELETE FROM character_auction WHERE id = ?", id);
            Debug.Log($"RemoveAuction called for id={id}, rows affected={rowsAffected}");
        }

        public static character_auction GetAuction(int id)
        {
            var conn = Database.singleton.connection;

            // Use Query or Find with raw SQL to get single auction by rowid
            var list = conn.Query<character_auction>("SELECT rowid as Id, * FROM character_auction WHERE rowid = ?", id);
            return list.Count > 0 ? list[0] : null;
        }

        public static List<character_auction> GetAllAuctions()
        {
            var conn = Database.singleton.connection;
            return conn.Query<character_auction>("SELECT * FROM character_auction");
        }

        public static void AddPendingGold(string characterName, long gold)
        {
            var conn = Database.singleton.connection;
            // Use Execute for insert or update with parameter placeholders
            conn.Execute(@"
        INSERT INTO pending_gold (character, gold) 
        VALUES (?, ?)
        ON CONFLICT(character) DO UPDATE SET gold = gold + ?;",
                characterName, gold, gold);
        }

        public static long GetPendingGold(string characterName)
        {
            var conn = Database.singleton.connection;
            object result = conn.ExecuteScalar<object>(
                "SELECT gold FROM pending_gold WHERE character = ?", characterName);
            return result != null ? Convert.ToInt64(result) : 0;
        }

        public static void ClearPendingGold(string characterName)
        {
            var conn = Database.singleton.connection;
            conn.Execute("DELETE FROM pending_gold WHERE character = ?", characterName);
        }
    }
    [Serializable]
    [Table("character_mail")]
    public class MailMessage
    {
        [PrimaryKey, AutoIncrement]
        public int id { get; set; }

        public string characterName { get; set; }

        public string message { get; set; }
        public string sender { get; set; }
        public string recipient { get; set; }
        public long gold { get; set; }
        public string itemsSerialized { get; set; }
        public string sentAt { get; set; }
        public bool isRead { get; set; }
        public bool isDraft { get; set; }
        public string subject { get; set; }

        [Ignore]
        public ItemSlot[] items
        {
            get
            {
                if (string.IsNullOrEmpty(itemsSerialized)) return new ItemSlot[0];
                var wrapper = JsonUtility.FromJson<ItemSlotWrapper>(itemsSerialized);
                if (wrapper?.items == null) return new ItemSlot[0];

                // Recreate Item instances from names
                ItemSlot[] slots = new ItemSlot[wrapper.items.Length];
                for (int i = 0; i < wrapper.items.Length; i++)
                {
                    var data = wrapper.items[i];
                    if (ScriptableItem.All.TryGetValue(data.itemName.GetStableHashCode(), out ScriptableItem template))
                    {
                        Item item = new Item(template);
                        item.costumeHash = data.costumeHash;
                        slots[i] = new ItemSlot(item, data.amount);
                    }
                    else
                    {
                        slots[i] = new ItemSlot(); // fallback if item not found
                    }
                }
                return slots;
            }
            set
            {
                if (value == null || value.Length == 0)
                {
                    itemsSerialized = "";
                    return;
                }

                // Store only essential data
                ItemSlotData[] dataArray = new ItemSlotData[value.Length];
                for (int i = 0; i < value.Length; i++)
                {
                    dataArray[i] = new ItemSlotData
                    {
                        itemName = value[i].item.data.name,
                        amount = value[i].amount,
                        costumeHash = value[i].item.costumeHash
                    };
                }
                itemsSerialized = JsonUtility.ToJson(new ItemSlotWrapper { items = dataArray });
            }
        }

        [Serializable]
        public class ItemSlotWrapper
        {
            public ItemSlotData[] items;
        }

        [Serializable]
        public class ItemSlotData
        {
            public string itemName;
            public int amount;
            public int costumeHash;
            public int enchant;
        }

        public MailMessage() { }

        public MailMessage(string sender, string recipient, long gold, ItemSlot[] items, bool isDraft, string message, string subject)
        {
            this.sender = sender;
            this.recipient = recipient;
            this.gold = gold;
            this.items = items;
            this.isDraft = isDraft;
            this.message = message;
            this.subject = subject;
        }
    }

    public class MailMessageSyncList : SyncList<MailMessage> { }
    [System.Serializable]

    
    public class character_leaderboard
    {
        [PrimaryKey]
        public string characterId { get; set; }
        public string steamId { get; set; } // store as string
         // unique per character
        public string name { get; set; }
        public int level { get; set; }
        public int deaths { get; set; }
        public int playerKills { get; set; }
        public int goonKills { get; set; }
        public int bossKills { get; set; }
        public int rank { get; set; }


    }
    public class character_appearance
    {
        [PrimaryKey, AutoIncrement]
        public int id { get; set; }  // <-- integer primary key

        public string character { get; set; } // unique character name or id if you want

        public string compressedDna { get; set; }

        public int hairIndex { get; set; }
        public int beardIndex { get; set; }
        public int eyebrowIndex { get; set; }
        public int tattooIndex { get; set; }

        public string eyeColor { get; set; }

        public string skinColor { get; set; }

        public string hairColor { get; set; }
    }
    [System.Serializable]
    public class character_costume
    {
        public string character { get; set; }
        public string type { get; set; }
        public int slot { get; set; }
        public string name { get; set; }
        public int amount { get; set; }
        public int costumeHash { get; set; }
        public string unlockedCostumes { get; set; }
        public string itemId { get; set; }
        public int enchant { get; set; }
    }


    public class character_auction
    {
        [PrimaryKey, AutoIncrement]
        public int id { get; set; }

        public string character { get; set; }
        public string type { get; set; }
        public int slot { get; set; }
        public string name { get; set; }
        public int amount { get; set; }
        public long gold { get; set; }
        public string itemId { get; set; }
        public DateTime createdAt { get; set; }
    }

    public partial struct CharactersAvailableMsg
    {
        public void Load_UMA(List<Player> players)
        {
            Debug.Log("Load_UMA called! Applying UMA preview data...");
            for (int i = 0; i < players.Count; ++i)
            {
                var appearance = Database.singleton.LoadCharacterAppearance(players[i].name);
                if (appearance == null)
                    appearance = Database.GetDefaultAppearance();

                // update the struct in place
                var preview = characters[i];
                preview.hairIndex = appearance.hairIndex;
                preview.beardIndex = appearance.beardIndex;
                preview.eyebrowIndex = appearance.eyebrowIndex;
                preview.tattooIndex = appearance.tattooIndex;
                preview.compressedDna = appearance.compressedDna;
                preview.hairColor = appearance.hairColor;
                preview.skinColor = appearance.skinColor;
                preview.eyeColor = appearance.eyeColor;

                characters[i] = preview; // re-assign back
            }
        }
    }

    public static class CostumeType
    {
        public const string Inventory = "inventory";
        public const string Equipment = "equipment";
        public const string Unlocked = "unlocked";
    }

    [System.Serializable]
    public class AppearanceData
    {
        public string umaRecipe;
        public int hairIndex;
        public int beardIndex;
        public int eyebrowIndex;
        public int tattooIndex;

        public string hairColor;
        public string beardColor;
        public string eyeColor;
        public string tattooColor;
    }




    public static class CompressionUtils
    {
        public static bool IsBase64String(string s)
        {
            if (string.IsNullOrEmpty(s))
                return false;

            s = s.Trim();
            // quick check if it looks like base64 (rough)
            return (s.Length % 4 == 0) && Regex.IsMatch(s, @"^[a-zA-Z0-9\+/]*={0,3}$", RegexOptions.None);
        }

        public static string CompressToBase64(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";

            byte[] inputBytes = Encoding.UTF8.GetBytes(input);
            using (MemoryStream output = new MemoryStream())
            {
                using (GZipStream gzip = new GZipStream(output, System.IO.Compression.CompressionLevel.Optimal))
                {
                    gzip.Write(inputBytes, 0, inputBytes.Length);
                }
                return Convert.ToBase64String(output.ToArray());
            }
        }

        public static string DecompressIfBase64(string base64Input)
        {
            try
            {
                byte[] compressedBytes = Convert.FromBase64String(base64Input);
                using (MemoryStream input = new MemoryStream(compressedBytes))
                using (GZipStream gzip = new GZipStream(input, CompressionMode.Decompress))
                using (MemoryStream output = new MemoryStream())
                {
                    gzip.CopyTo(output);
                    return Encoding.UTF8.GetString(output.ToArray());
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning("Decompression failed: " + ex.Message);
                return base64Input; // fallback if it's not compressed
            }
        }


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
                return System.Convert.ToBase64String(mso.ToArray());
            }
        }

        public static string DecompressString(string compressedBase64)
        {
            if (string.IsNullOrEmpty(compressedBase64))
                return "";

            try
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
            catch (FormatException e)
            {
                Debug.LogError("DecompressString: Input string is not a valid Base64 string.");
                return compressedBase64; // fallback to raw string to avoid crash
            }
            catch (Exception e)
            {
                Debug.LogError($"DecompressString: Exception during decompression: {e.Message}");
                return compressedBase64; // fallback to raw string to avoid crash
            }
        }


    }

    public static class ChunkUtils
    {
        public static readonly int ChunkSize = 60000; // safe size under Mirror limit (~60 KB)

        // Split string into chunks
        public static string[] SplitStringIntoChunks(string str)
        {
            int totalChunks = (str.Length + ChunkSize - 1) / ChunkSize;
            string[] chunks = new string[totalChunks];

            for (int i = 0; i < totalChunks; i++)
            {
                int start = i * ChunkSize;
                int length = Math.Min(ChunkSize, str.Length - start);
                chunks[i] = str.Substring(start, length);
            }

            return chunks;
        }

        // Join chunks back to full string
        public static string JoinChunks(string[] chunks)
        {
            return string.Concat(chunks);
        }
    }

    public struct CostumeSlot
    {
        public int slot;
        public string itemName;
        public int amount;
        public string costumeHash;
    }
    public static class DatabaseConfig
    {
        public static string DbPath;
    }

    public static class ScriptableDebuffDatabase
    {
        public static Dictionary<string, ScriptableDebuff> dict;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            dict = new Dictionary<string, ScriptableDebuff>();
            foreach (ScriptableDebuff d in Resources.LoadAll<ScriptableDebuff>(""))
                dict[d.name] = d;
        }
    }



}
