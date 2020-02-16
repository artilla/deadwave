using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ItemType
{
    None = 0,
    Hp,
    Power,
    Gold,
    Weapon,
    RandomBullets,
    Random,         // over theses, In-Game item
    Ammo,           // IAP Item 
    AssaultGun,
    ShotGun,
    RocketLauncer,
    LaserGun,
    Sniper,
    MachineGun,
    Saw,
}

public class Constant
{
    //the zoom speed from normal camera to shooting camera
    public const float CAMERA_ZOOM_SPEED            = 10.0f;
    //the deflection speed when shooting with armed heavy weapons(eg, machine gun)
    public const float DEFLECTION_SPEED             = 2.0f;

    public const float FLOORHEIGHT                  = 10000.1f;

    public const float POWERBUFFTIME                = 30.0f;

    public const float ITEM_HIGHPOINT               = 1.2f;
    public const float ITEM_LOWPOINT                = 1f;

    public const float PLAYING_WALKINGSPEED_DISCOUNT_WHEN_SHOOTING = 0.8f;

    public const float ANIMATION_ENDS_PERCENT       = 1.0f;

    public const float SPARK_MIN_DISTANCE           = 2.0f;

    public const float MAX_WAVE_TIME                = 1800.0f;



    public const float DOCTOR_HP_RECOVERY           = 1.0f;
    public const float MARINE_POWER_UP              = 1.2f;
    public const float SWAT_HP                      = 2.0f;
    public const float NERD_MORE_LOOT_RATE          = 1.3f;
    public const float COWBOY_SPEED_UP              = 1.3f;
    public const float RICHMAN_MONEY_MORE           = 1.2f;
    public const float ENEGY_ARMOR__DAMAGE_BOOST    = 2.0f;
    public const float ENEGY_ARMOR_HP_BOOST         = 3.0f;
    public const float ENEGY_ARMOR_SPEED_UP         = 1.3f;

    public const float POWER_BUFF                   = 2.0f;

    public const int WOODBOX_LOOT                   = 300;

    public const int MAX_CASH                       = 99999999;

    public const int SELECTION_NUM                  = 3;

    public const float R = 0.5f;

}

public class PhysicsLayer
{
    public const int Default            = 0;
    public const int PLAYER             = 8;
    public const int ENEMY              = 9;
    public const int WALL               = 11;
    public const int SCENE_OBJECT       = 13;
    public const int FLOOR              = 15;
    public const int TRANSPARENT_WALL   = 16;
    public const int SKY                = 17;
    public const int DEADBODY           = 18;
    public const int WOODBOX            = 19;
    public const int ITEMS              = 20;
    public const int PLAYER_WEAPON      = 21;
    public const int TANK_WALL          = 22;
    public const int WOODBOX_AIM        = 23;
}
