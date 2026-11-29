using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Can be called by entities to display a name and/or health bar at a given position.
/// </summary>
public class EntityWorldUI
{
    private const float DefaultStatusIconFadeDuration = 0.15f;

    private readonly RectTransform uiTransform;
    private readonly Camera worldCamera;
    private readonly Canvas canvas;

    private readonly SpriteFontText nameText;
    private readonly Slider healthSlider;
    private readonly bool showVitals;
    private readonly List<GameObject> statusIconObjects = new List<GameObject>();
    private readonly List<Image> statusIcons = new List<Image>();
    private readonly List<Image> statusBadges = new List<Image>();

    private readonly Vector3 offset;

    private Transform statusContainer;
    private GameObject statusIconTemplate;
    private StatusEffectLevelIcons levelIcons;

    private string displayName;
    private float? currentHealth;
    private float? maxHealth;

    private bool isBehindCamera;
    private int statusEffectCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="EntityWorldUI"/> class.
    /// </summary>
    /// <param name="prefab">The prefab containing the health slider and name text.</param>
    /// <param name="canvas">The canvas to use for the UI prefab.</param>
    /// <param name="worldCamera">The main camera.</param>
    /// <param name="offset">By how much the UI should be offset.</param>
    /// <param name="parent">The parent of the UI prefab.</param>
    /// <param name="includeVitals">
    /// Whether the name and health of the entity are shown. False turns this
    /// UI into a status effect display only.
    /// </param>
    public EntityWorldUI(
        GameObject prefab,
        Canvas canvas,
        Camera worldCamera,
        Vector3 offset,
        Transform parent = null,
        bool includeVitals = true)
    {
        this.canvas = canvas;
        this.worldCamera = worldCamera;
        this.offset = offset;
        this.showVitals = includeVitals;

        GameObject instance = Object.Instantiate(
            prefab,
            parent != null ? parent : canvas.transform);

        this.uiTransform = instance.GetComponent<RectTransform>();
        this.levelIcons = instance
            .GetComponentInChildren<StatusEffectLevelIcons>(true);

        Transform statusRoot = instance.transform.Find("StatusEffects");

        if (statusRoot != null)
        {
            this.statusContainer = statusRoot;

            Transform iconTemplate = statusRoot.Find("StatusIcon");

            if (iconTemplate != null)
            {
                this.statusIconTemplate = iconTemplate.gameObject;
                this.statusIconTemplate.SetActive(false);
            }
        }

        this.nameText = instance.transform
            .Find("DisplayName")
            ?.GetComponent<SpriteFontText>();

        this.healthSlider = instance.transform
            .Find("Health")
            ?.GetComponent<Slider>();

        if (!includeVitals)
        {
            // A status only UI never calls UpdateUI, so the name, the health
            // bar and the hurt flash of the prefab have to be hidden here.
            this.SetChildActive("DisplayName", false);
            this.SetChildActive("Health", false);
        }

        this.uiTransform.SetAsFirstSibling();
        this.uiTransform.gameObject.SetActive(false);
    }

    /// <summary>
    /// Gets a value indicating whether the world UI prefabs are globally enabled.
    /// </summary>
    public static bool IsEnabled { get; private set; } = true;

    /// <summary>
    /// Gets a value indicating whether the UI has anything to show.
    /// </summary>
    private bool HasContent =>
        this.statusEffectCount > 0 ||
        this.HasVisibleStatusIcons() ||
        (this.showVitals &&
            (!string.IsNullOrEmpty(this.displayName) ||
             (this.currentHealth.HasValue &&
              this.maxHealth.HasValue &&
              this.maxHealth.Value > 0)));

    /// <summary>
    /// Gets how long the status icons and level badges take to fade in and
    /// out, in seconds, from the prefab when it has the settings for it.
    /// </summary>
    private float StatusIconFadeDuration =>
        this.levelIcons != null
            ? this.levelIcons.FadeDuration
            : DefaultStatusIconFadeDuration;

    /// <summary>
    /// Enables or disables all entity world UI instances.
    /// </summary>
    /// <param name="enabled">A value indicating whether the UI prefab should be enabled.</param>
    public static void SetGlobalEnabled(bool enabled)
    {
        IsEnabled = enabled;
    }

    /// <summary>
    /// Finds a canvas that belongs to the scene of the given object, so world
    /// UI is not parented to a canvas of another scene, such as the loading
    /// overlay that survives a scene change.
    /// </summary>
    /// <param name="owner">The object the UI belongs to.</param>
    /// <returns>The canvas to parent the world UI to, or null when there is none.</returns>
    public static Canvas FindWorldUICanvas(GameObject owner)
    {
        Canvas fallback = null;

        foreach (Canvas candidate in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (owner != null && candidate.gameObject.scene == owner.scene)
            {
                return candidate;
            }

            if (fallback == null &&
                candidate.GetComponentInParent<BuilderLoadingOverlay>() == null)
            {
                fallback = candidate;
            }
        }

        return fallback;
    }

    /// <summary>
    /// Updates the displayed name and health.
    /// </summary>
    /// <param name="displayName">The display name to set.</param>
    /// <param name="currentHealth">The current health of the entity.</param>
    /// <param name="maxHealth">The max health of the entity.</param>
    public void UpdateUI(
        string displayName = null,
        float? currentHealth = null,
        float? maxHealth = null)
    {
        this.displayName = displayName;
        this.currentHealth = currentHealth;
        this.maxHealth = maxHealth;

        bool showName = !string.IsNullOrEmpty(displayName);

        bool showHealth = currentHealth.HasValue &&
                          maxHealth.HasValue &&
                          maxHealth.Value > 0;

        if (this.showVitals && this.nameText != null)
        {
            this.nameText.gameObject.SetActive(showName);

            if (showName)
            {
                this.nameText.SetText(displayName);
            }
        }

        if (this.showVitals && this.healthSlider != null)
        {
            this.healthSlider.gameObject.SetActive(showHealth);

            if (showHealth)
            {
                this.healthSlider.maxValue = maxHealth.Value;
                this.healthSlider.value = Mathf.Clamp(
                    maxHealth.Value - currentHealth.Value, 0, maxHealth.Value);
            }
        }

        this.UpdateVisibility();
    }

    /// <summary>
    /// Shows an icon for every active status effect, with the level of the
    /// effect in front of it when the effect is above its first level.
    /// </summary>
    /// <param name="effects">The active effects, in display order.</param>
    public void SetStatusEffects(IReadOnlyList<StatusEffectInstance> effects)
    {
        if (!this.showVitals)
        {
            // A status only UI must never show the vitals of the prefab, even
            // when something else activated them again.
            this.SetChildActive("DisplayName", false);
            this.SetChildActive("Health", false);
        }

        int count = effects != null ? effects.Count : 0;
        this.statusEffectCount = count;

        if (this.statusContainer == null || this.statusIconTemplate == null)
        {
            this.UpdateVisibility();
            return;
        }

        while (this.statusIconObjects.Count < count)
        {
            this.CreateStatusIcon();
        }

        for (int i = 0; i < this.statusIconObjects.Count; i++)
        {
            bool visible = i < count;
            GameObject iconObject = this.statusIconObjects[i];
            Image icon = this.statusIcons[i];
            Image badge = this.statusBadges[i];

            if (!visible)
            {
                FadeOut(iconObject, icon, this.StatusIconFadeDuration);
                FadeOut(
                    badge != null ? badge.gameObject : null,
                    badge,
                    this.StatusIconFadeDuration);

                continue;
            }

            StatusEffectInstance instance = effects[i];
            StatusEffectDefinition definition = instance.Definition;

            if (icon != null)
            {
                icon.sprite = definition != null ? definition.Icon : null;
            }

            FadeIn(iconObject, icon, this.StatusIconFadeDuration);

            this.UpdateStatusBadge(badge, definition, instance.Level);
        }

        this.UpdateVisibility();
    }

    /// <summary>
    /// Updates the position of the UI to follow the entity.
    /// </summary>
    /// <param name="worldPosition">The world position of the entity.</param>
    public void UpdateUIPosition(Vector3 worldPosition)
    {
        if (!IsEnabled || this.uiTransform == null)
        {
            this.uiTransform.gameObject.SetActive(false);
            return;
        }

        if (!this.HasContent)
        {
            this.uiTransform.gameObject.SetActive(false);
            return;
        }

        Vector3 screenPosition = this.worldCamera.WorldToScreenPoint(
            worldPosition + this.offset);

        // Hide UI when the entity is behind the camera.
        this.isBehindCamera = screenPosition.z <= 0;

        this.UpdateVisibility();

        if (this.isBehindCamera)
        {
            return;
        }

        RectTransform canvasRect = this.canvas.GetComponent<RectTransform>();

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            this.canvas.worldCamera,
            out Vector2 localPoint);

        this.uiTransform.localPosition = localPoint;
    }

    /// <summary>
    /// Sets the visibility of the UI prefab.
    /// </summary>
    /// <param name="visible">A value indicating whether the UI prefab should be visible.</param>
    public void SetVisible(bool visible)
    {
        if (this.uiTransform != null)
        {
            this.uiTransform.gameObject.SetActive(
                visible && IsEnabled);
        }
    }

    /// <summary>
    /// Destroys the UI prefab.
    /// </summary>
    public void Destroy()
    {
        if (this.uiTransform != null)
        {
            Object.Destroy(this.uiTransform.gameObject);
        }
    }

    /// <summary>
    /// Turns a direct child of the UI prefab on or off, when it exists.
    /// </summary>
    /// <param name="childName">The name of the child object.</param>
    /// <param name="active">Whether the child should be active.</param>
    private void SetChildActive(string childName, bool active)
    {
        if (this.uiTransform == null)
        {
            return;
        }

        Transform child = this.uiTransform.Find(childName);

        if (child != null)
        {
            child.gameObject.SetActive(active);
        }
    }

    /// <summary>
    /// Gets a value indicating whether a status icon is still on screen,
    /// which is the case while the last icons fade out.
    /// </summary>
    /// <returns>True when at least one icon is visible.</returns>
    private bool HasVisibleStatusIcons()
    {
        for (int i = 0; i < this.statusIconObjects.Count; i++)
        {
            if (this.statusIconObjects[i].activeSelf)
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateVisibility()
    {
        if (this.uiTransform == null)
        {
            return;
        }

        this.uiTransform.gameObject.SetActive(
            IsEnabled && this.HasContent && !this.isBehindCamera);
    }

    /// <summary>
    /// Fades an icon in and turns its object on. An icon that is already
    /// fully visible is left alone, so repeated calls do not restart the fade.
    /// </summary>
    /// <param name="target">The object that holds the icon.</param>
    /// <param name="image">The image to fade, or null for none.</param>
    /// <param name="duration">The fade duration in seconds.</param>
    private static void FadeIn(GameObject target, Image image, float duration)
    {
        if (target == null)
        {
            return;
        }

        bool wasVisible = target.activeInHierarchy;

        if (image == null)
        {
            target.SetActive(true);
            return;
        }

        if (wasVisible &&
            !DOTween.IsTweening(image, true) &&
            image.color.a >= 1f)
        {
            return;
        }

        image.DOKill();
        target.SetActive(true);

        if (!wasVisible)
        {
            Color color = image.color;
            color.a = 0f;
            image.color = color;
        }

        image.DOFade(1f, duration);
    }

    /// <summary>
    /// Fades an icon out and turns its object off when the fade is done.
    /// </summary>
    /// <param name="target">The object that holds the icon.</param>
    /// <param name="image">The image to fade, or null for none.</param>
    /// <param name="duration">The fade duration in seconds.</param>
    private static void FadeOut(GameObject target, Image image, float duration)
    {
        if (target == null)
        {
            return;
        }

        if (image == null ||
            !target.activeSelf)
        {
            target.SetActive(false);
            return;
        }

        if (!DOTween.IsTweening(image, true) &&
            image.color.a <= 0f)
        {
            target.SetActive(false);
            return;
        }

        image.DOKill();
        image.DOFade(0f, duration).OnComplete(() => target.SetActive(false));
    }

    /// <summary>
    /// Clones the icon template and remembers its icon and level badge.
    /// </summary>
    private void CreateStatusIcon()
    {
        GameObject iconObject = Object.Instantiate(
            this.statusIconTemplate,
            this.statusContainer);

        iconObject.name = "StatusIcon" + this.statusIconObjects.Count;

        Transform iconTransform = iconObject.transform.Find("Icon");
        Transform badgeTransform = iconObject.transform.Find("LevelBadge");
        Image badge = badgeTransform != null
            ? badgeTransform.GetComponent<Image>()
            : null;

        // A new badge starts hidden, so it fades in together with its icon.
        if (badge != null)
        {
            Color color = badge.color;
            color.a = 0f;
            badge.color = color;
            badge.gameObject.SetActive(false);
        }

        this.statusIconObjects.Add(iconObject);
        this.statusIcons.Add(iconTransform != null
            ? iconTransform.GetComponent<Image>()
            : iconObject.GetComponent<Image>());
        this.statusBadges.Add(badge);
    }

    /// <summary>
    /// Shows the sprite of the level in front of the icon of an effect. Level
    /// one hides the badge, because the weakest level is the normal state.
    /// </summary>
    /// <param name="badge">The badge of the icon, or null when there is none.</param>
    /// <param name="definition">The effect the icon stands for.</param>
    /// <param name="level">The level the effect runs at.</param>
    private void UpdateStatusBadge(
        Image badge,
        StatusEffectDefinition definition,
        int level)
    {
        if (badge == null)
        {
            return;
        }

        Sprite sprite = null;

        if (definition != null &&
            definition.LevelCount > 1 &&
            level > 1 &&
            this.levelIcons != null)
        {
            sprite = this.levelIcons.GetIcon(level);
        }

        if (sprite != null)
        {
            badge.sprite = sprite;
            FadeIn(badge.gameObject, badge, this.StatusIconFadeDuration);
        }
        else
        {
            FadeOut(badge.gameObject, badge, this.StatusIconFadeDuration);
        }
    }
}
