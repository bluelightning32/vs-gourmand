using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using HarmonyLib;

using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace Gourmand.Blocks;

#pragma warning disable IDE1006, RCS1163, IDE0060

/// <summary>
/// Patches BlockMeal to walk the behaviors on the OnHeldInteract,
/// OnBlockInteract, and OnContainedInteract methods.
/// </summary>
[HarmonyPatch(typeof(BlockMeal))]
static class BlockMealPatch {
  private static MethodInfo _PlacedBlockEating;

  public static bool ShouldSkipPatch(string name, Patches existing) {
    HashSet<string> existingOwners = [..existing?.Owners ?? []];

    // Do not apply the Gourmand patch if the target method is already patched
    // by any mod that isn't allowlisted.
    //
    // attributerenderinglibrary patches every method that takes an ItemStack.
    existingOwners.Remove("attributerenderinglibrary");
    // The attributerenderinglibrary harmony name was updated to this on
    // 2026-08-06.
    existingOwners.Remove("ARL (Ignore this, look at stacktrace instead! in " +
                          "99.9% cases the crash is not related to ARL)");
    // HydrateOrDiedrate patches BlockMeal.GetHeldItemInfo. Somehow that gets
    // reported as a patch for BlockPie.GetHeldItemInfo. The HydrateOrDiedrate
    // does not duplicate the Gourmand patch's function of forwarding to the
    // behaviors.
    existingOwners.Remove("com.chronolegionnaire.hydrateordiedrate");
    // Food Preferences intercepts many of the block interations. It forwards
    // the interactions to the FoodPreferenceService. It does not forward the
    // operations to behaviors.
    existingOwners.Remove("com.justu.foodpreferences");

    if (existingOwners.Count > 0) {
      GourmandSystem.Logger.Debug("{0} is already patched by [{1}]. " +
                                      "Skipping Gourmand's patch.",
                                  name, string.Join(", ", existingOwners));
      return true;
    }
    return false;
  }

  [HarmonyPrepare]
  public static bool Prepare(MethodBase original) {
    if (original != null) {
      // Prepare was already called for the class. Now it is getting called for
      // every method.
      return true;
    }
    if (ShouldSkipPatch("BlockMeal.OnBlockInteractStop",
                        Harmony.GetPatchInfo(typeof(BlockMeal).GetMethod(
                            "OnBlockInteractStop")))) {
      return false;
    }
    _PlacedBlockEating = typeof(BlockMeal).PropertyGetter("PlacedBlockEating");
    return true;
  }

  public static bool GetPlacedBlockEating(BlockMeal instance) {
    return (bool)_PlacedBlockEating.Invoke(instance, null);
  }

  [HarmonyPrefix]
  [HarmonyPatch("OnBlockInteractStart")]
  public static bool
  OnBlockInteractStart(BlockMeal __instance, ref bool __result,
                       out BehaviorResult<bool> __state, IWorldAccessor world,
                       IPlayer byPlayer, BlockSelection blockSel) {
    if (!GetPlacedBlockEating(__instance)) {
      // When PlacedBlockEating is disabled, BlockMeal delegates to
      // BlockContainer, which calls the behaviors normally. So do not add an
      // extra level of calling behaviors in that case.
      __state = new(true);
      return true;
    }
    __state = __instance.WalkBlockBehaviors(
        true,
        (BlockBehavior behavior, ref bool result, ref EnumHandling handled) => {
          result &= behavior.OnBlockInteractStart(world, byPlayer, blockSel,
                                                  ref handled);
        });
    __result = __state.Result;
    return __state.ShouldRunDefault;
  }

  [HarmonyPostfix]
  [HarmonyPatch("OnBlockInteractStart")]
  public static void OnBlockInteractStartPostfix(
      BlockMeal __instance, ref bool __result, BehaviorResult<bool> __state,
      IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel) {
    if (__state.ShouldUseResult) {
      __result &= __state.Result;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch("OnBlockInteractStep")]
  public static bool OnBlockInteractStep(BlockMeal __instance,
                                         ref bool __result,
                                         out BehaviorResult<bool> __state,
                                         float secondsUsed,
                                         IWorldAccessor world, IPlayer byPlayer,
                                         BlockSelection blockSel) {
    if (!GetPlacedBlockEating(__instance)) {
      // When PlacedBlockEating is disabled, BlockMeal delegates to
      // BlockContainer, which calls the behaviors normally. So do not add an
      // extra level of calling behaviors in that case.
      __state = new(true);
      return true;
    }
    __state = __instance.WalkBlockBehaviors(
        true,
        (BlockBehavior behavior, ref bool result, ref EnumHandling handled) => {
          result &= behavior.OnBlockInteractStep(secondsUsed, world, byPlayer,
                                                 blockSel, ref handled);
        });
    __result = __state.Result;
    return __state.ShouldRunDefault;
  }

  [HarmonyPostfix]
  [HarmonyPatch("OnBlockInteractStep")]
  public static void
  OnBlockInteractStepPostfix(BlockMeal __instance, ref bool __result,
                             BehaviorResult<bool> __state, float secondsUsed,
                             IWorldAccessor world, IPlayer byPlayer,
                             BlockSelection blockSel) {
    if (__state.ShouldUseResult) {
      __result &= __state.Result;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch("OnBlockInteractStop")]
  public static bool OnBlockInteractStop(BlockMeal __instance,
                                         float secondsUsed,
                                         IWorldAccessor world, IPlayer byPlayer,
                                         BlockSelection blockSel) {
    if (!GetPlacedBlockEating(__instance)) {
      // When PlacedBlockEating is disabled, BlockMeal delegates to
      // BlockContainer, which calls the behaviors normally. So do not add an
      // extra level of calling behaviors in that case.
      return true;
    }
    BehaviorResult<bool> result = __instance.WalkBlockBehaviors(
        true,
        (BlockBehavior behavior, ref bool result, ref EnumHandling handled) => {
          behavior.OnBlockInteractStop(secondsUsed, world, byPlayer, blockSel,
                                       ref handled);
        });
    return result.ShouldRunDefault;
  }

  [HarmonyPrefix]
  [HarmonyPatch("OnContainedInteractStart")]
  public static bool OnContainedInteractStart(BlockMeal __instance,
                                              ref bool __result,
                                              out BehaviorResult<bool> __state,
                                              BlockEntityContainer be,
                                              ItemSlot slot, IPlayer byPlayer,
                                              BlockSelection blockSel) {
    __state = __instance.WalkCollectibleBehaviors(
        false, (CollectibleBehavior behavior, ref bool result,
                ref EnumHandling handled) => {
          if (behavior is IContainedInteractable interactable) {
            result |= interactable.OnContainedInteractStart(be, slot, byPlayer,
                                                            blockSel);
            handled = EnumHandling.Handled;
          }
        });
    __result = __state.Result;
    return __state.ShouldRunDefault;
  }

  [HarmonyPostfix]
  [HarmonyPatch("OnContainedInteractStart")]
  public static void
  OnContainedInteractStartPostfix(BlockMeal __instance, ref bool __result,
                                  BehaviorResult<bool> __state,
                                  BlockEntityContainer be, ItemSlot slot,
                                  IPlayer byPlayer, BlockSelection blockSel) {
    if (__state.ShouldUseResult) {
      __result |= __state.Result;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch("OnContainedInteractStep")]
  public static bool
  OnContainedInteractStep(BlockMeal __instance, ref bool __result,
                          out BehaviorResult<bool> __state, float secondsUsed,
                          BlockEntityContainer be, ItemSlot slot,
                          IPlayer byPlayer, BlockSelection blockSel) {
    __state = __instance.WalkCollectibleBehaviors(
        false, (CollectibleBehavior behavior, ref bool result,
                ref EnumHandling handled) => {
          if (behavior is IContainedInteractable interactable) {
            result |= interactable.OnContainedInteractStep(
                secondsUsed, be, slot, byPlayer, blockSel);
            handled = EnumHandling.Handled;
          }
        });
    __result = __state.Result;
    return __state.ShouldRunDefault;
  }

  [HarmonyPostfix]
  [HarmonyPatch("OnContainedInteractStep")]
  public static void OnContainedInteractStepPostfix(
      BlockMeal __instance, ref bool __result, BehaviorResult<bool> __state,
      float secondsUsed, BlockEntityContainer be, ItemSlot slot,
      IPlayer byPlayer, BlockSelection blockSel) {
    if (__state.ShouldUseResult) {
      __result |= __state.Result;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch("OnContainedInteractStop")]
  public static bool OnContainedInteractStop(BlockMeal __instance,
                                             float secondsUsed,
                                             BlockEntityContainer be,
                                             ItemSlot slot, IPlayer byPlayer,
                                             BlockSelection blockSel) {
    BehaviorResult<bool> result = __instance.WalkCollectibleBehaviors(
        false, (CollectibleBehavior behavior, ref bool result,
                ref EnumHandling handled) => {
          if (behavior is IContainedInteractable interactable) {
            interactable.OnContainedInteractStop(secondsUsed, be, slot,
                                                 byPlayer, blockSel);
            handled = EnumHandling.Handled;
          }
        });
    return result.ShouldRunDefault;
  }

  [HarmonyPrefix]
  [HarmonyPatch("OnHeldInteractStart")]
  public static bool
  OnHeldInteractStart(BlockMeal __instance,
                      out BehaviorResult<EnumHandHandling> __state,
                      ItemSlot slot, EntityAgent byEntity,
                      BlockSelection blockSel, EntitySelection entitySel,
                      bool firstEvent, ref EnumHandHandling handHandling) {
    __state = __instance.WalkCollectibleBehaviors(
        EnumHandHandling.NotHandled,
        (CollectibleBehavior behavior, ref EnumHandHandling result,
         ref EnumHandling handled) => {
          behavior.OnHeldInteractStart(slot, byEntity, blockSel, entitySel,
                                       firstEvent, ref result, ref handled);
        });
    handHandling = __state.Result;
    return __state.ShouldRunDefault;
  }

  [HarmonyPostfix]
  [HarmonyPatch("OnHeldInteractStart")]
  public static void OnHeldInteractStartPostfix(
      BlockMeal __instance, BehaviorResult<EnumHandHandling> __state,
      ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel,
      EntitySelection entitySel, bool firstEvent,
      ref EnumHandHandling handHandling) {
    if (__state.ShouldUseResult) {
      handHandling = __state.Result;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch("OnHeldInteractStep")]
  public static bool OnHeldInteractStep(BlockMeal __instance, ref bool __result,
                                        out BehaviorResult<bool> __state,
                                        float secondsUsed, ItemSlot slot,
                                        EntityAgent byEntity,
                                        BlockSelection blockSel,
                                        EntitySelection entitySel) {
    __state = __instance.WalkCollectibleBehaviors(
        true, (CollectibleBehavior behavior, ref bool result,
               ref EnumHandling handled) => {
          result &= behavior.OnHeldInteractStep(
              secondsUsed, slot, byEntity, blockSel, entitySel, ref handled);
        });
    __result = __state.Result;
    return __state.ShouldRunDefault;
  }

  [HarmonyPostfix]
  [HarmonyPatch("OnHeldInteractStep")]
  public static void OnHeldInteractStepPostfix(
      BlockMeal __instance, ref bool __result, BehaviorResult<bool> __state,
      float secondsUsed, ItemSlot slot, EntityAgent byEntity,
      BlockSelection blockSel, EntitySelection entitySel) {
    if (__state.ShouldUseResult) {
      __result = __state.Result;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch("OnHeldInteractStop")]
  public static bool OnHeldInteractStop(BlockMeal __instance, float secondsUsed,
                                        ItemSlot slot, EntityAgent byEntity,
                                        BlockSelection blockSel,
                                        EntitySelection entitySel) {
    BehaviorResult<bool> result = __instance.WalkCollectibleBehaviors(
        true, (CollectibleBehavior behavior, ref bool result,
               ref EnumHandling handled) => {
          behavior.OnHeldInteractStop(secondsUsed, slot, byEntity, blockSel,
                                      entitySel, ref handled);
        });
    return result.ShouldRunDefault;
  }

  [HarmonyPrefix]
  [HarmonyPatch("GetContainedInteractionHelp")]
  public static bool GetContainedInteractionHelp(
      BlockMeal __instance, ref WorldInteraction[] __result,
      out BehaviorResult<WorldInteraction[]> __state, BlockEntityContainer be,
      ItemSlot slot, IPlayer byPlayer, BlockSelection blockSel) {
    __state = __instance.WalkCollectibleBehaviors(
        null, (CollectibleBehavior behavior, ref WorldInteraction[] result,
               ref EnumHandling handled) => {
          if (behavior is IContainedInteractable interactable) {
            WorldInteraction[] interactions =
                interactable.GetContainedInteractionHelp(be, slot, byPlayer,
                                                         blockSel);
            if (interactions != null) {
              result =
                  result == null ? interactions : result.Append(interactions);
              handled = EnumHandling.Handled;
            }
          }
        });
    __result = __state.Result;
    return __state.ShouldRunDefault;
  }

  [HarmonyPostfix]
  [HarmonyPatch("GetContainedInteractionHelp")]
  public static void GetContainedInteractionHelpPostfix(
      BlockMeal __instance, ref WorldInteraction[] __result,
      BehaviorResult<WorldInteraction[]> __state, BlockEntityContainer be,
      ItemSlot slot, IPlayer byPlayer, BlockSelection blockSel) {
    if (__state.ShouldUseResult) {
      __result =
          __result == null ? __state.Result : __result.Append(__state.Result);
    }
  }
}

#pragma warning restore RCS1163, IDE1006, IDE0060
