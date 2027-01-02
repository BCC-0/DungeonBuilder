using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Contains all player-related stats and inventory data.
/// Handles equipped items, health, and inventory management.
/// </summary>
public class CrawlerPlayerData : StatusEffectEntity
{
    private readonly List<ItemStatRow> statRows = new ();

    [Header("Player Attributes")]
    [SerializeField]
    [SaveField(1, 100, displayName: "health", description: "The max amount of health the player can have.")]
    private float maxHealth = 50f;

    [SerializeField]
    private float currentHealth = 50f;

    [SerializeField]
    private Slider healthSlider;
    [SerializeField]
    private SpriteFontText healthText;

    [SerializeField]
    [SaveField(1, 7, displayName: "speed", description: "The speed the player walks at.")]
    private float moveSpeed = 4f;

    [Header("Inventory")]
    private List<Item> inventory = new List<Item>();

    [SerializeField]
    private GameObject inventoryCanvas;

    [SerializeField]
    [Tooltip("The button of the inventory that leaves the crawler for the map list. Hidden during a playtest, where the playtest HUD has its own stop button.")]
    private GameObject inventoryExitButton;

    [SerializeField]
    private SpriteFontText inventoryNameText;

    [SerializeField]
    private SpriteFontText inventoryDescriptionText;

    [SerializeField]
    [Tooltip("The parent of the value rows. Use a vertical layout group so the rows stack.")]
    private RectTransform inventoryStatsContainer;

    [SerializeField]
    [Tooltip("The prefab of one value row with the ItemStatRow component on its root.")]
    private ItemStatRow itemStatRowPrefab;

    [SerializeField]
    private InventoryUI inventoryWeaponsUI;
    [SerializeField]
    private InventoryUI inventoryToolsUI;

    [Header("Equipped Items")]
    [SerializeField]
    private Weapon equippedWeapon;

    [SerializeField]
    private Tool equippedTool;

    [Header("Equipment Placeholder")]
    [SerializeField]
    private Transform weaponPlaceholder;

    private float lastUseTime = 0;

    /// <summary>
    /// Gets the player's maximum health.
    /// </summary>
    public float MaxHealth => this.maxHealth;

    /// <summary>
    /// Gets the player's current health.
    /// </summary>
    public float CurrentHealth => this.currentHealth;

    /// <summary>
    /// Gets the player's move speed, including status effect multipliers. It
    /// is zero while a status effect prevents movement.
    /// </summary>
    public float MoveSpeed
    {
        get
        {
            if (this.StatusEffects == null)
            {
                return this.moveSpeed;
            }

            if (this.StatusEffects.PreventsMovement)
            {
                return 0f;
            }

            return this.moveSpeed * this.StatusEffects.MoveSpeedMultiplier;
        }
    }

    /// <summary>
    /// Gets the player's inventory.
    /// </summary>
    public List<Item> Inventory => this.inventory;

    /// <summary>
    /// Gets whether the inventory is currently open.
    /// </summary>
    public bool IsInventoryOpen => this.inventoryCanvas.activeSelf;

    /// <summary>
    /// Gets the currently equipped weapon.
    /// </summary>
    public Weapon EquippedWeapon => this.equippedWeapon;

    /// <summary>
    /// Gets the currently equipped tool.
    /// </summary>
    public Tool EquippedTool => this.equippedTool;

    /// <summary>
    /// Gets the last use time.
    /// </summary>
    public float LastUseTime => this.lastUseTime;

    /// <summary>
    /// Gets the team of the player. Reflected damage is dealt with it.
    /// </summary>
    public override Team Team => Team.Player;

    /// <inheritdoc/>
    public override bool IsSaveFieldVisible(FieldInfo field)
    {
        return base.IsSaveFieldVisible(field) &&
            (field == null ||
             field.Name != DropSourceEntity.DeathDropsFieldName);
    }

    /// <summary>
    /// Heals the player.
    /// </summary>
    /// <param name="amount">Amount to heal.</param>
    /// <returns>The amount of health left after taking damage.</returns>
    public float Heal(float amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        this.currentHealth = Mathf.Min(this.currentHealth + amount, this.maxHealth);
        this.SetHealthSlider();
        return this.currentHealth;
    }

    /// <summary>
    /// Damages the player.
    /// </summary>
    /// <param name="amount">Amount of damage.</param>
    /// <returns>The amount of health left after taking damage.</returns>
    public float TakeDamage(float amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        this.currentHealth = Mathf.Max(this.currentHealth - amount, 0);
        this.SetHealthSlider();
        this.FlashHurtEffect();
        return this.currentHealth;
    }

    /// <summary>
    /// Applies damage that comes from a status effect, such as poison, or from
    /// reflected damage. It does not go through the damage multipliers, so
    /// effects can never feed into each other.
    /// </summary>
    /// <param name="amount">The amount of damage.</param>
    public override void ApplyStatusDamage(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        float health = this.TakeDamage(amount);

        if (health > 0)
        {
            return;
        }

        CrawlerPlayerHandler handler = this.GetComponent<CrawlerPlayerHandler>();

        if (handler != null)
        {
            handler.Die();
        }
    }

    /// <summary>
    /// Equips the specified item in the correct slot.
    /// </summary>
    /// <param name="item">Item to equip.</param>
    public void EquipItem(Item item)
    {
        if (item == null)
        {
            return;
        }

        if (item is EquippableItem equippable)
        {
            equippable.Initialize();
            if (item is Weapon weapon)
            {
                if (this.equippedWeapon != null)
                {
                    this.equippedWeapon.Unequip();
                }

                this.equippedWeapon = weapon;
                this.equippedWeapon.Equip(this.weaponPlaceholder);
                this.ShowItemInfo(weapon);
            }
            else if (item is Tool tool)
            {
                if (this.equippedTool != null)
                {
                    this.equippedTool.Unequip();
                }

                this.equippedTool = tool;
                this.equippedTool.Equip(this.weaponPlaceholder);
                this.ShowItemInfo(tool);
            }
        }

        ItemButtonUI[] uibuttons = FindObjectsByType<ItemButtonUI>();
        foreach (ItemButtonUI btn in uibuttons)
        {
            if ((btn.ItemType == ItemType.Weapon && item is Weapon) ||
                (btn.ItemType == ItemType.Tool && item is Tool))
            {
                if (btn != null)
                {
                    btn.Deselect();
                }
            }
        }
    }

    /// <summary>
    /// Adds an item to the inventory and equips it automatically if the corresponding slot is empty.
    /// </summary>
    /// <param name="item">Item to add.</param>
    public void AddToInventory(Item item)
    {
        if (item == null)
        {
            return;
        }

        this.inventory.Add(item);

        if (item is Weapon weapon && this.equippedWeapon == null)
        {
            this.EquipItem(weapon);
        }
        else if (item is Tool tool && this.equippedTool == null)
        {
            this.EquipItem(tool);
        }
    }

    /// <summary>
    /// Uses the currently equipped weapon.
    /// </summary>
    /// <param name="playerHandler">The player handler used for animating.</param>
    public void UseWeapon(CrawlerPlayerHandler playerHandler)
    {
        this.equippedWeapon?.Use(playerHandler, this);
    }

    /// <summary>
    /// Uses the currently equipped tool.
    /// </summary>
    /// <param name="playerHandler">The player handler used for animating.</param>
    public void UseTool(CrawlerPlayerHandler playerHandler)
    {
        this.equippedTool?.Use(playerHandler, this);
    }

    /// <summary>
    /// Removes an item from the inventory, unequips it when it is equipped and
    /// destroys the runtime item.
    /// </summary>
    /// <param name="item">The item to remove.</param>
    public void RemoveItem(Item item)
    {
        if (item == null)
        {
            return;
        }

        this.inventory.Remove(item);

        bool wasTool = this.equippedTool == item;
        bool wasWeapon = this.equippedWeapon == item;

        if (wasTool)
        {
            this.equippedTool = null;
        }

        if (wasWeapon)
        {
            this.equippedWeapon = null;
        }

        if (item is EquippableItem equippable)
        {
            equippable.Unequip();
        }

        Destroy(item);

        if (wasTool)
        {
            Tool nextTool = this.inventory.OfType<Tool>().FirstOrDefault();

            if (nextTool != null)
            {
                this.EquipItem(nextTool);
            }
        }

        if (wasWeapon)
        {
            Weapon nextWeapon = this.inventory.OfType<Weapon>().FirstOrDefault();

            if (nextWeapon != null)
            {
                this.EquipItem(nextWeapon);
            }
        }
    }

    /// <summary>
    /// Checks whether the player carries a key.
    /// </summary>
    /// <returns>True when the inventory contains a key.</returns>
    public bool HasKey()
    {
        return this.inventory.OfType<KeyItem>().Any();
    }

    /// <summary>
    /// Uses the first key in the inventory on an unlockable. The key is removed
    /// only when it unlocks the object.
    /// </summary>
    /// <param name="unlockable">The unlockable to open.</param>
    /// <returns>True when the key unlocked the object.</returns>
    public bool UseKeyOn(UnlockableEntity unlockable)
    {
        KeyItem key = this.inventory.OfType<KeyItem>().FirstOrDefault();

        if (key == null ||
            unlockable == null ||
            !unlockable.TryOpenWithKey())
        {
            return false;
        }

        this.RemoveItem(key);
        return true;
    }

    /// <summary>
    /// Sets the last time an equippable item was used.
    /// </summary>
    /// <param name="time">The current time when an item is used.</param>
    public void SetLastUseTime(float time)
    {
        this.lastUseTime = time;
    }

    /// <summary>
    /// Displays the inventory and populates its contents.
    /// </summary>
    public void ShowInventory()
    {
        this.inventoryCanvas.SetActive(true);
        this.OnInventoryChange();
        this.ClearItemInfo();
    }

    /// <summary>
    /// Hides the inventory.
    /// </summary>
    public void HideInventory()
    {
        this.inventoryCanvas.SetActive(false);
    }

    /// <summary>
    /// Called when the map is finished loading.
    /// </summary>
    public override void OnFinishMapLoad()
    {
        base.OnFinishMapLoad();

        this.currentHealth = this.maxHealth;

        this.healthSlider.maxValue = this.maxHealth;
        this.SetHealthSlider();

        this.Inventory.Clear();
        if (this.inventoryCanvas.activeSelf)
        {
            this.HideInventory();
        }
    }

    private void SetHealthSlider()
    {
        float damage = this.maxHealth - this.currentHealth;
        if (damage > 0f)
        {
            this.healthSlider.value = damage;
        }

        this.healthText.SetText(
            Mathf.CeilToInt(this.currentHealth) + "/" +
            Mathf.RoundToInt(this.maxHealth));
    }

    private void OnInventoryChange()
    {
        List<Item> weapons = this.inventory
            .Where(item => item.ItemType == ItemType.Weapon)
            .ToList();

        List<Item> tools = this.inventory
            .Where(item => item.ItemType == ItemType.Tool)
            .ToList();

        this.inventoryWeaponsUI.PopulateInventory(this, weapons.ToArray());
        this.inventoryToolsUI.PopulateInventory(this, tools.ToArray());
    }

    /// <summary>
    /// Shows the name, the description and the builder-editable values of an
    /// item in the inventory panel.
    /// </summary>
    /// <param name="item">The item to show.</param>
    private void ShowItemInfo(Item item)
    {
        if (item == null)
        {
            return;
        }

        if (this.inventoryNameText != null)
        {
            this.inventoryNameText.SetText(item.ItemID);
        }

        if (this.inventoryDescriptionText != null)
        {
            this.inventoryDescriptionText.SetText(item.Description);
            this.inventoryDescriptionText.gameObject.SetActive(
                !string.IsNullOrEmpty(item.Description));
        }

        this.ClearStatRows();

        if (this.inventoryStatsContainer == null ||
            this.itemStatRowPrefab == null)
        {
            return;
        }

        foreach (KeyValuePair<string, string> stat in item.GetRuntimeEditableValues())
        {
            ItemStatRow row = Instantiate(
                this.itemStatRowPrefab,
                this.inventoryStatsContainer);
            row.Set(stat.Key, stat.Value);
            this.statRows.Add(row);
        }
    }

    /// <summary>
    /// Removes the value rows of the item that was shown before.
    /// </summary>
    private void ClearStatRows()
    {
        foreach (ItemStatRow row in this.statRows)
        {
            if (row != null)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
        }

        this.statRows.Clear();
    }

    /// <summary>
    /// Empties the name, the description and the value rows of the inventory
    /// panel, so it shows no item text until the player selects an item.
    /// </summary>
    private void ClearItemInfo()
    {
        if (this.inventoryNameText != null)
        {
            this.inventoryNameText.SetText(string.Empty);
        }

        if (this.inventoryDescriptionText != null)
        {
            this.inventoryDescriptionText.SetText(string.Empty);
            this.inventoryDescriptionText.gameObject.SetActive(false);
        }

        this.ClearStatRows();
    }

    /// <summary>
    /// Hides the button that leaves the crawler to the map list during a
    /// playtest. A playtest has no map list to return to, and the playtest HUD
    /// has its own stop button.
    /// </summary>
    private void Start()
    {
        if (this.inventoryExitButton == null)
        {
            return;
        }

        this.inventoryExitButton.SetActive(
            FindAnyObjectByType<PlaytestManager>() == null);
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
    }
}
