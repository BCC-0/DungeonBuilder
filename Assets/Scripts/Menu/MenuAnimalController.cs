using UnityEngine;

/// <summary>
/// Spawns two random menu animals under the animal parent and lets them walk
/// inside the rectangle of that parent.
/// </summary>
public class MenuAnimalController : MonoBehaviour
{
    /// <summary>
    /// How many menu animals are spawned.
    /// </summary>
    private const int SpawnCount = 2;

    /// <summary>
    /// The menu animals to choose from.
    /// </summary>
    [SerializeField]
    [Tooltip("The menu animals to choose from. One is picked at random for each spawned animal.")]
    private MenuAnimalPrefab[] animalPrefabs;

    /// <summary>
    /// The parent whose rectangle the animals walk in.
    /// </summary>
    [SerializeField]
    [Tooltip("The parent whose rectangle the animals walk in, such as AnimalParent.")]
    private RectTransform animalParent;

    /// <summary>
    /// Spawns the menu animals.
    /// </summary>
    private void Start()
    {
        this.SpawnAnimals();
    }

    /// <summary>
    /// Instantiates two random animal prefabs under the animal parent.
    /// </summary>
    private void SpawnAnimals()
    {
        if (this.animalPrefabs == null || this.animalPrefabs.Length == 0)
        {
            Debug.LogWarning("Menu animal controller: assign at least one animal prefab.", this);

            return;
        }

        if (this.animalParent == null)
        {
            return;
        }

        for (int i = 0; i < SpawnCount; i++)
        {
            MenuAnimalPrefab prefab = this.animalPrefabs[Random.Range(0, this.animalPrefabs.Length)];

            if (prefab == null)
            {
                continue;
            }

            MenuAnimalPrefab animal = Instantiate(prefab, this.animalParent);

            animal.Initialize(this.animalParent);
        }
    }
}
