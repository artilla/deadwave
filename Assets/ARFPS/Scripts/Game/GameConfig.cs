using System.Collections;
using System.Collections.Generic;
using ARFPS;
using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "ARFPS/Create Game Config")]
public class GameConfig : ScriptableObject {
    public GameObject itemHP;
    public GameObject itemPower;
    public GameObject itemGold;
    public GameObject itemPistol;
    public GameObject itemAssaultGun;
    public GameObject itemShotGun;
    public GameObject itemRocketLauncher;
    public GameObject itemGatlin;
    public GameObject itemLaser;
    public GameObject itemMissle;

    public GameObject[] spawnAreas;

    public GameObject[] enemies;

    public AgentConfiguration[] agentConfigurations;

    public List<WeaponID> weapons;
}
