using System;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;


public class BattleEnemySpawner : MonoBehaviour
{
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private Transform battlePoint;
    [SerializeField] private Player player;

    [SerializeField] private HPManager hpManager;

    [SerializeField] private Canvas canvas;

    private Enemy battleEnemy;

    [Header("Debug")]
    [SerializeField] private bool spawnOnStart = false;

    [Header("”wŒi")]
    [SerializeField] private SpriteRenderer backgroundRenderer;


    // ¶‚«‚Ä‚¢‚é“G‚Ìˆê——iƒRƒs[‚ğ•Ô‚·j

    // í“¬’†‚Ì“Gˆê——
    private readonly List<Enemy> enemies = new List<Enemy>();

    // ¶‚«‚Ä‚¢‚é“G‚Ìˆê——iƒRƒs[‚ğ•Ô‚·j
    public List<Enemy> GetAliveEnemies()
    {
        return enemies.Where(e => e != null && !e.IsDead()).ToList();
    }
    //private void Start()
    //{
    //    if(spawnOnStart)
    //    {
    //        SpawnEnemy();
    //    }
    //}

    public void SpawnEnemy(EnemyData data)
    {
        if (data == null) return;

        // ‘O‚Ì“G‚ªc‚Á‚Ä‚¢‚ê‚Îíœ
        if (battleEnemy != null)
        {
            Destroy(battleEnemy.gameObject);
            battleEnemy = null;
        }
        enemies.Clear();   // © ’Ç‰Á

        battleEnemy = Instantiate(enemyPrefab, battlePoint.position, Quaternion.identity);
        enemies.Add(battleEnemy);   // © ’Ç‰Á

        battleEnemy.Initialize(data);

        battleEnemy.SetDamageCanvas(canvas);

        hpManager.SetEnemy(battleEnemy);

        battleEnemy.SetRandomCommands();

        player.SetEnemy(battleEnemy);
    }

    public void SpawnCurrentEnemy()
    {
        EnemyData data = StageManager.Instance.GetCurrentEnemyData();

        if (data == null)
            return;

        SpawnEnemy(data);
        SetBackground(data);
    }

    public void SetBackground(EnemyData data)
    {
        if (data == null || backgroundRenderer == null)
        {
            Debug.LogWarning("”wŒi‚Ìİ’è‚É¸”s‚µ‚Ü‚µ‚½B");
            return;
        }

        if (data.backgroundSprite == null)
        {
            Debug.LogWarning("EnemyData‚É”wŒi‰æ‘œ‚ªİ’è‚³‚ê‚Ä‚¢‚Ü‚¹‚ñB");
            return;
        }

        backgroundRenderer.sprite = data.backgroundSprite;
    }

    public Enemy GetBattleEnemy()
    {
        return battleEnemy;
    }
}
