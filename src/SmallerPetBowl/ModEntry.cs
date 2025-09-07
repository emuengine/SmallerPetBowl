using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Buildings;
using StardewValley.GameData.Buildings;
using StardewValley.Menus;
using System.Reflection;

namespace SmallerPetBowlCS;
public class ModEntry : Mod
{
    public const string SMALL_BOWL_BUILDING_TYPE = "BeazNees.SmallerPetBowl_Pet_Bowl";
    public const string BOWL_BUILDING_TYPE = "Pet Bowl";    
    private static readonly FieldInfo private_nameTimer = typeof(PetBowl).GetField("nameTimer", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo private_nameTimerMessage = typeof(PetBowl).GetField("nameTimerMessage", BindingFlags.Instance | BindingFlags.NonPublic);
    private static int nameTimer_small = 0;

    public override void Entry(IModHelper helper)
    {
        var harmony = new Harmony(this.ModManifest.UniqueID);

        harmony.Patch(
           original: typeof(PetBowl).GetMethod("draw"),
           prefix: new HarmonyMethod(typeof(ModEntry), nameof(PetBowl_Draw_Prefix))
        );

        harmony.Patch(
           original: typeof(PetBowl).GetMethod("Update"),
           prefix: new HarmonyMethod(typeof(ModEntry), nameof(PetBowl_Update_Prefix))
        );

        harmony.Patch(
           original: typeof(CarpenterMenu).GetMethod("CanDemolishThis",new Type[] { typeof(Building) }),
           prefix: new HarmonyMethod(typeof(ModEntry), nameof(CarpenterMenu_CanDemolishThis_Prefix))
        );
    }

    /// <summary>
    /// Prefix patch for CarpenterMenu. Updates the ability to demolish pet bowls. 
    /// 
    /// Makes smaller bowls count as vanilla pet bowls when checking if you can demolish them.
    /// This allows you to replace vanilla pet bowls completely with the smaller variety.
    /// </summary>
    private static bool CarpenterMenu_CanDemolishThis_Prefix(CarpenterMenu __instance, Building building, ref bool __result)
    {
        var buildingType = building?.buildingType.Value;
        if (buildingType == BOWL_BUILDING_TYPE || buildingType == SMALL_BOWL_BUILDING_TYPE)
        {
            var smallerBowlCount = __instance.TargetLocation.getNumberBuildingsConstructed(SMALL_BOWL_BUILDING_TYPE);
            var bowlCount = __instance.TargetLocation.getNumberBuildingsConstructed(BOWL_BUILDING_TYPE);
            if (__instance.TargetLocation == Game1.getFarm() && ((smallerBowlCount + bowlCount)<2 || !__instance.TargetLocation.HasMinBuildings(buildingType, 1)))
            {
                __result = false;
                return false;
            }
            __result = building != null;
            return false;
        }
        return true;
    }

    /// <summary>
    /// Prefix patch for PetBowl. 
    /// 
    /// Updates the new timer in the same way as the original Pet Bowl
    /// </summary>
    private static bool PetBowl_Update_Prefix(PetBowl __instance, GameTime time)
    {
        if (nameTimer_small > 0)
        {
            nameTimer_small -= (int)time.ElapsedGameTime.TotalMilliseconds;
        }
        return true;
    }

    /// <summary>
    /// Prefix patch for PetBowl. Fix draw code for small pet bowls text bubble.
    ///  
    /// If the PetBowl's building type specifically matches the SmallerPetBowl identifier, the method:
    /// - Retrieves and clears the internal timer for original pet bowl (if active).
    /// - Displays a small text bubble in the correct location above the pet bowl using the stored timer message.
    /// 
    /// </summary>
    /// <returns>Returns true to allow the original Draw method to execute.</returns>
    private static bool PetBowl_Draw_Prefix(PetBowl __instance, SpriteBatch b)
    {
        if (!__instance.buildingType.Contains(SMALL_BOWL_BUILDING_TYPE))
        {
            return true;
        }

        var old_timer = (int?)private_nameTimer.GetValue(__instance) ?? 0;
        var message = private_nameTimerMessage.GetValue(__instance)?.ToString();

        if (old_timer > 0)
        {
            nameTimer_small = old_timer;
            private_nameTimer.SetValue(__instance, 0);
        }
        if (nameTimer_small > 0 && message is not null)
        {
            BuildingData data2 = __instance.GetData();
            float sortY2 = (__instance.tileY.Value + __instance.tilesHigh.Value) * 64;
            if (data2 != null)
            {
                sortY2 -= data2.SortTileOffset * 64f;
            }
            sortY2 += 1.5f;
            sortY2 /= 10000f;
            SpriteText.drawSmallTextBubble(b,
                message,
                Game1.GlobalToLocal(new Vector2(((float)__instance.tileX.Value + 0.5f) * 64f, (__instance.tileY.Value * 64) - 32)),
                -1,
                sortY2 + 1E-06f
            );
        }
        return true;
    }
}
