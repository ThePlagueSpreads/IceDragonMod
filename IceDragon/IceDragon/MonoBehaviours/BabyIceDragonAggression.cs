using UnityEngine;

namespace IceDragon.MonoBehaviours;

public class BabyIceDragonAggression : AggressiveWhenSeeTarget
{
    public bool ignoreVehicles = true;

    public override GameObject GetAggressionTarget()
    {
        return EcoRegionManager.main.FindNearestTarget(targetType, transform.position, NewIsTargetValid, maxSearchRings)?.GetGameObject();
    }

    private bool NewIsTargetValid(IEcoTarget target)
    {
        return IsTargetValid(target?.GetGameObject());
    }

    private new bool IsTargetValid(GameObject target)
    {
        if (!target)
        {
            return false;
        }
        if (target == Player.main.gameObject)
        {
            return false;
        }
        if (ignoreVehicles && Player.main.GetVehicle() != null && target == Player.main.GetVehicle().gameObject)
        {
            return false;
        }
        return base.IsTargetValid(target);
    }
}
