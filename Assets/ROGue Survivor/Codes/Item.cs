using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class Item : MonoBehaviour
{
    public ItemData data;
    public int level;
    public Weapon weapon;
    public Gear gear;
    public bool CanUpgrade => data != null &&
        (data.itemType == ItemData.ItemType.Heal || level < data.damages.Length);

    private float WeaponDamage => level == 0 ? data.baseDamage :
        data.baseDamage + data.baseDamage * data.damages[level];

    Image icon;
    Text textLevel;
    Text textName;
    Text textDesc;

    void Awake()
    {
        icon = GetComponentsInChildren<Image>()[1];
        icon.sprite = data.itemIcon;

        Text[] texts = GetComponentsInChildren<Text>();
        textLevel = texts[0];
        textName = texts[1];
        textDesc = texts[2];
        textName.text = data.itemName;
    }

    void OnEnable() // showing upgrade level image with autofilling description
    {
        textLevel.text = "Lv." + (level + 1);

        switch(data.itemType)
        {
            case ItemData.ItemType.Melee:
                textDesc.text = string.Format(data.itemDescription, data.damages[level] * 100, data.counts[level]);
                break;
            case ItemData.ItemType.Range:
                int pierce = level == 0 ? data.baseCount : weapon.count + data.counts[level];
                textDesc.text = string.Format(data.itemDescription, WeaponDamage, pierce);
                break;
            case ItemData.ItemType.Glove:
            case ItemData.ItemType.Shoe:
                textDesc.text = string.Format(data.itemDescription, data.damages[level] * 100);
                break;
            default: 
                textDesc.text = string.Format(data.itemDescription);
                break;
        }
    }

    public void OnClick()
    {
        if (!CanUpgrade) return;
        switch(data.itemType)
        {
            case ItemData.ItemType.Melee:
            case ItemData.ItemType.Range:
                if (level == 0)
                {
                    GameObject newWeapon = new GameObject();
                    weapon = newWeapon.AddComponent<Weapon>();
                    weapon.Init(data);
                }
                else
                {
                    weapon.LevelUp(WeaponDamage, data.counts[level]);
                }
                level++;
                break;
            case ItemData.ItemType.Glove:
            case ItemData.ItemType.Shoe:
                if (level == 0)
                {
                    GameObject newGear = new GameObject();
                    gear = newGear.AddComponent<Gear>();
                    gear.Init(data);
                }
                else
                {
                    float nextRate = data.damages[level];
                    gear.LevelUp(nextRate);
                }
                level++;
                break;
            case ItemData.ItemType.Heal:
                GameManager.instance.health = GameManager.instance.maxHealth;
                break;
        }
        
        if (data.itemType != ItemData.ItemType.Heal && level >= data.damages.Length)
        {
            GetComponent<Button>().interactable = false;
        }
    }
}
