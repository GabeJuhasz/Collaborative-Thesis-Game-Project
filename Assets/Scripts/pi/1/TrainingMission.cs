using System.Collections;
using UnityEngine;

// Author: Ruiqi Pi
// Purpose: Guide the player through enemy waves and then to the extraction point.
public class TrainingMission : MonoBehaviour
{
    public MissionMarkerHUD hud;
    public EnemySpawner[] spawnPoints;  // 按任务顺序拖入刷怪点
    public GameObject levelExit;
    [Min(1f)] public float arrivalDistance = 50f;

    void Awake()
    {
        levelExit.SetActive(false);

        foreach (EnemySpawner point in spawnPoints)
            point.enabled = false;
    }

    IEnumerator Start()
    {
        foreach (EnemySpawner point in spawnPoints)
        {
            // 指向当前刷怪点，等玩家到达。
            hud.missionPoint = point.transform;
            yield return new WaitUntil(() =>
                Vector3.Distance(hud.player.position, point.transform.position)
                <= arrivalDistance);

            // 用这个点的 Spawn Limit 作为本波总数。
            float waveSize = point.spawnLimit;
            point.enabled = true;

            // 已经生成的数量 = 还活着的 + 已击毁的。
            yield return new WaitUntil(() =>
                point.numEnemies + point.enemiesKilled >= waveSize);

            point.enabled = false;
            yield return new WaitUntil(() => point.numEnemies == 0);
        }

        // 最后一波清完，交给已有的撤离点处理通关。
        levelExit.SetActive(true);
        hud.missionPoint = levelExit.transform;
    }
}
