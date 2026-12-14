using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Purpose: Guide the player through flight, combat, equipment and extraction.
[DefaultExecutionOrder(100)]
public class TutorialManager : MonoBehaviour
{
    public TMP_Text taskText;
    public MissionMarkerHUD hud;
    public Transform pointA, pointB, pointC;
    public EnemyStats enemy;
    public EnemySpawner spawner;
    public GameObject levelExit;
    [Min(1)] public float radius = 28f;

    enum Step { Move, Turn, Height, Fight, Inventory, Exit }
    static Step step;
    static string forest;
    static bool visitingBag;
    static Vector3 lastPosition;
    static float lastYaw;
    bool inBag;

    // Inventory reloads the level. Remember the ship's last pose in this run.
    void LateUpdate()
    {
        if (!hud || !hud.player) return;
        lastPosition = hud.player.position;
        lastYaw = hud.player.eulerAngles.y;
    }

    // 只在森林和背包之间保留进度
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        step = Step.Move;
        forest = null;
        visitingBag = false;
        SceneManager.sceneLoaded -= ChangeScene;
        SceneManager.sceneLoaded += ChangeScene;
    }

    // Keep progress only for a trip to Inventory and back to this level.
    static void ChangeScene(Scene scene, LoadSceneMode mode)
    {
        if (forest == null || mode != LoadSceneMode.Single) return;

        if (scene.name == "Inventory")
        {
            visitingBag = true;
            new GameObject("Equip Tutorial").AddComponent<TutorialManager>();
            return;
        }

        if (!visitingBag || scene.name != forest)
        {
            step = Step.Move;
            forest = null;
        }
        visitingBag = false;
    }

    IEnumerator Start()
    {
        inBag = gameObject.scene.name == "Inventory";
        if (inBag)
        {
            // Only fit the existing inventory during tutorial visits.
            var canvas = FindFirstObjectByType<CanvasScaler>();
            if (canvas && (Screen.width < 1920 || Screen.height < 1080))
            {
                canvas.referenceResolution = new Vector2(1920, 1080);
                canvas.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                canvas.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            }
            // Keep Go above the ship slots and clear of the upgrades panel.
            var go = GameObject.Find("To Level Button");
            if (go && go.transform is RectTransform button)
                button.anchoredPosition = new Vector2(-618, 444);

            if (step == Step.Inventory) yield return TeachEquipment();
            else inBag = false;
            yield break;
        }

        bool returning = forest == gameObject.scene.name;
        forest = gameObject.scene.name;
        if (!taskText || !hud || !hud.player || !pointA || !pointB || !pointC ||
            !enemy || !spawner || !levelExit || !enemy.TryGetComponent<EnemyAI>(out var ai))
        {
            Debug.LogError("Check TutorialManager references.", this);
            yield break;
        }

        if (returning)
        {
            hud.player.SetPositionAndRotation(lastPosition, Quaternion.Euler(0, lastYaw, 0));
            if (hud.player.TryGetComponent<Move3Dnew>(out var flight))
                flight.roty = lastYaw;
        }

        spawner.enabled = false;
        levelExit.SetActive(false);
        enemy.gameObject.SetActive(false);

        // 每次从背包回来，只执行还没有完成的步骤
        if (step == Step.Move)
            yield return FlyTo(pointA, "W / S: Forward / Back", Step.Turn);
        if (step == Step.Turn)
            yield return FlyTo(pointB, "D: Turn right. W: Fly.", Step.Height);
        if (step == Step.Height)
            yield return FlyTo(pointC, $"Space: Rise to {pointC.position.y:0} m", Step.Fight);

        if (step == Step.Fight)
        {
            enemy.spawner = ai.spawner = spawner;
            spawner.numEnemies = 1;
            float before = spawner.enemiesKilled;
            enemy.gameObject.SetActive(true);
            // Keep the training target responsive while it hovers.
            if (enemy.TryGetComponent<Rigidbody>(out var body))
                body.sleepThreshold = 0f;
            Show("Close to 15 m. Auto-fire.", enemy.transform);
            yield return new WaitUntil(() => spawner.enemiesKilled > before);
            step = Step.Inventory;
        }

        if (step == Step.Inventory)
        {
            Show("Open Inventory to equip.", null);
            yield break;
        }

        levelExit.SetActive(true);
        Show("Fly to extraction.", levelExit.transform);
    }

    IEnumerator FlyTo(Transform point, string hint, Step next)
    {
        Show(hint, point);
        yield return new WaitUntil(() =>
            Vector3.Distance(hud.player.position, point.position) <= radius);
        step = next;
    }

    void Show(string hint, Transform target)
    {
        taskText.text = hint;
        hud.missionPoint = target;
    }

    IEnumerator TeachEquipment()
    {
        yield return null; // 等背包加载完掉落物
        var bag = FindFirstObjectByType<InventoryManager>();
        if (bag && !InventoryManager.slots.Take(35).Any(used => used))
            bag.MakeNewMod("c");

        // 背包格 1–35，飞船格 36–41。只追踪本次从背包拿出的模块。
        var items = FindObjectsByType<Module>(FindObjectsSortMode.None)
            .Where(m => m.slotNum >= 1 && m.slotNum <= 35).ToArray();

        while (true)
        {
            bool equipped = items.Any(m => m && m.slotNum >= 36 && m.slotNum <= 41
                && InventoryManager.slots[m.slotNum - 1]
                && m.transform.parent && m.transform.parent.TryGetComponent<InvnetorySlot>(out var slot)
                && slot.shipSlot && slot.slotNum == m.slotNum);
            step = equipped ? Step.Exit : Step.Inventory;
            yield return null;
        }
    }

    void OnGUI()
    {
        if (!inBag) return;
        GUI.Box(new Rect((Screen.width - 310) / 2f, Screen.height - 32, 310, 28),
            step == Step.Exit ? "Equipped! Click Go." : "Drag a module to an empty ship slot.");
    }
}
