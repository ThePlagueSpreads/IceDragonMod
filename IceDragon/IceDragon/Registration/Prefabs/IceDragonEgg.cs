using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Assets.PrefabTemplates;
using Nautilus.Handlers;
using UnityEngine;

namespace IceDragon.Registration.Prefabs;

public static class IceDragonEgg
{
    public const string ClassId = "IceDragonEgg";
    
    public static PrefabInfo Info { get; private set; }

    public static void Register(TechType babyTechType)
    {
        Info = PrefabInfo.WithTechType(ClassId)
            .WithIcon(ModRegistration.Assets.LoadAsset<Sprite>("IceDragonEggIcon"))
            .WithSizeInInventory(new Vector2int(4, 4));
        var prefab = new CustomPrefab(Info);
        var egg = new EggTemplate(Info, ModRegistration.Assets.LoadAsset<GameObject>("IceDragonEggPrefab"))
            .WithHatchingCreature(babyTechType)
            .WithCellLevel(LargeWorldEntity.CellLevel.Medium)
            .WithHatchingTime(2.8f)
            .WithMass(100)
            .WithMaxHealth(3500)
            .OnModifyPrefab(ModifyPrefab)
            .SetUndiscoveredTechType();
        prefab.AddGadget(
            new EggGadget(prefab, 2)
                .SetPickupSound("event:/loot/pickup_egg"));
        CraftDataHandler.SetPickupSound(egg.UndiscoveredTechType, "event:/loot/pickup_egg");
        
        prefab.SetGameObject(egg);
        prefab.Register();
    }

    private static void ModifyPrefab(GameObject prefab)
    {
        var material = prefab.GetComponentInChildren<Renderer>(true).material;
        material.color = new Color(1.5f, 1.5f, 1.5f);
        material.SetFloat("_Shininess", 6);
        material.SetFloat("_SpecInt", 2.5f);
        material.SetFloat("_Fresnel", 0);
        material.SetFloat("_EmissionLM", 0.01f);
        material.SetFloat("_EmissionLMNight", 0.01f);
        material.SetFloat("_GlowStrength", 3f);
        material.SetFloat("_GlowStrengthNight", 2f);
        material.SetFloat("_IBLreductionAtNight", 0.9f);
    }
}