using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Author: Ruiqi Pi
// Purpose: Defend the desert city from incoming pirates, then climb to extraction.
[DefaultExecutionOrder(100)]
public class TrainingMission : MonoBehaviour
{
    public TMP_Text taskText;
    public MissionMarkerHUD hud;
    public EnemySpawner[] spawnPoints;
    public GameObject levelExit;
    [Min(1)] public float arrivalDistance = 130f;
    [Min(1)] public int shipsPerWave = 4;
    [Min(1)] public float approachSpeed = 48f;

    // Only an Inventory round trip keeps the mission in progress.
    static string level;
    static bool inBag, defending;
    static int kills;
    static Vector3 lastPosition;
    static float lastYaw;
    readonly List<EnemyAI> wave = new List<EnemyAI>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        level = null;
        inBag = defending = false;
        kills = 0;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        if (inBag && scene.name == level)
        {
            inBag = false;
            return;
        }

        inBag = level != null && scene.name == "Inventory";
        if (!inBag)
        {
            level = null;
            defending = false;
            kills = 0;
        }
    }

    void Awake()
    {
        // The mission calls the spawners manually. Never refill a defeated wave.
        if (levelExit) levelExit.SetActive(false);
        foreach (var point in spawnPoints)
            if (point) point.enabled = false;

        if (!taskText || !hud || !hud.player || !levelExit || spawnPoints.Length == 0 ||
            System.Array.Exists(spawnPoints, p => !p || !p.enemy || p.hp <= 0))
        {
            Debug.LogError("Check the city mission references and pirate HP.", this);
            enabled = false;
        }
    }

    IEnumerator Start()
    {
        Transform player = hud.player;
        if (level == gameObject.scene.name)
            player.SetPositionAndRotation(lastPosition, Quaternion.Euler(0, lastYaw, 0));
        else
        {
            Vector3 direction = transform.position - player.position;
            player.rotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));
        }
        if (player.TryGetComponent<Move3Dnew>(out var flight))
            flight.roty = player.eulerAngles.y;
        level = gameObject.scene.name;

        if (!defending)
        {
            taskText.text = "Rescue the city\nFly to the marker";
            hud.missionPoint = transform;
            yield return new WaitUntil(() =>
                Vector3.Distance(player.position, transform.position) <= arrivalDistance);
            defending = true;
        }

        int total = shipsPerWave * spawnPoints.Length;
        while (kills < total)
        {
            int index = kills / shipsPerWave;
            int start = kills;
            int end = (index + 1) * shipsPerWave;
            var point = spawnPoints[index];
            SpawnWave(point, end - start);

            int shown = -1;
            while (kills < end)
            {
                kills = start + (int)point.enemiesKilled;
                if (kills != shown)
                {
                    shown = kills;
                    taskText.text = $"Repel the pirates\nWave {index + 1}/{spawnPoints.Length}   Kills {kills}/{total}";
                }
                GuideWave();
                yield return null;
            }

            if (kills < total)
            {
                hud.missionPoint = transform;
                yield return new WaitForSeconds(2f);
            }
        }

        levelExit.SetActive(true);
        hud.missionPoint = levelExit.transform;
        taskText.text = $"City saved!  {kills}/{total}\nSPACE: Rise to {levelExit.transform.position.y:0} m";
    }

    void SpawnWave(EnemySpawner point, int count)
    {
        // Use the existing enemy prefab, stats, drops and kill counter.
        point.player = hud.player.gameObject;
        point.minEnemies = point.spawnLimit = count;
        for (int i = 0; i < count; i++) point.SpawnEnemeies();

        wave.Clear();
        Vector3 side = Vector3.Cross(Vector3.up, transform.position - point.transform.position).normalized;
        foreach (var ai in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
        {
            if (ai.spawner != point) continue;
            float lane = wave.Count - (count - 1) * 0.5f;
            ai.transform.position = point.transform.position + side * (lane * 24f);
            ai.transform.LookAt(transform);
            ai.enabled = false;
            ai.speed = 14f;
            ai.minDistance = 13f;
            ai.sightRange = 100f;
            if (ai.TryGetComponent<Rigidbody>(out var body)) body.sleepThreshold = 0f;
            wave.Add(ai);
        }
    }

    void GuideWave()
    {
        // If the pilot leaves, the pirates regroup over the city.
        bool nearby = Vector3.Distance(hud.player.position, transform.position) <= arrivalDistance + 40f;
        Vector3 center = nearby ? hud.player.position : transform.position;
        Transform target = null;
        float nearest = float.MaxValue;
        for (int i = 0; i < wave.Count; i++)
        {
            var ai = wave[i];
            if (!ai) continue;
            var ship = ai.transform;
            float distance = Vector3.Distance(ship.position, hud.player.position);
            if (distance < nearest)
            {
                nearest = distance;
                target = ship;
            }

            // Approach the city in formation. The original AI handles close combat.
            ai.enabled = distance < ai.sightRange * 0.5f;
            if (ai.enabled) continue;
            float angle = 360f * i / wave.Count;
            Vector3 goal = center + Quaternion.Euler(0, angle, 0) * Vector3.forward * 22f;
            if (Vector3.Distance(ship.position, goal) > 0.1f)
            {
                ship.LookAt(goal);
                ship.position = Vector3.MoveTowards(ship.position, goal, approachSpeed * Time.deltaTime);
            }
        }
        hud.missionPoint = nearby ? target : transform;
    }

    void LateUpdate()
    {
        lastPosition = hud.player.position;
        lastYaw = hud.player.eulerAngles.y;

        // Keep off-screen objectives visible, especially the exit directly above.
        if (!hud.missionPoint || !hud.marker || !hud.playerCamera) return;
        Camera cam = hud.playerCamera;
        Vector3 p = cam.WorldToViewportPoint(hud.missionPoint.position);
        Vector2 offset = new Vector2(p.x - 0.5f, p.y - 0.5f);
        if (p.z <= 0) offset = -offset;
        if (p.z <= 0 && offset.sqrMagnitude < 0.0001f) offset = Vector2.right;
        float edge = Mathf.Max(Mathf.Abs(offset.x) / 0.43f, Mathf.Abs(offset.y) / 0.33f);
        if (edge > 1 || p.z <= 0) offset /= Mathf.Max(edge, 0.001f);
        // Leave space for the compass, flight instruments and radar.
        offset.y = Mathf.Max(offset.y, Mathf.Abs(offset.x) > 0.24f ? -0.04f : -0.20f);
        if (offset.x < -0.24f) offset.y = Mathf.Min(offset.y, 0.22f);
        bool hidden = !hud.marker.gameObject.activeSelf;
        if (hidden) hud.marker.gameObject.SetActive(true);
        hud.marker.position = cam.ViewportToScreenPoint(new Vector3(0.5f + offset.x, 0.5f + offset.y, 0));
        if (hidden && hud.distanceText)
            hud.distanceText.SetText("{0}m", Mathf.RoundToInt(Vector3.Distance(lastPosition, hud.missionPoint.position)));
    }
}
