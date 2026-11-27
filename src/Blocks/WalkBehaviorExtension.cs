using Vintagestory.API.Common;

namespace Gourmand.Blocks;

public static class WalkBehaviorExtension {
  public delegate void BlockBehaviorDelegate<T>(BlockBehavior behavior,
                                                ref T result,
                                                ref EnumHandling handling);

  public delegate void
  CollectibleBehaviorDelegate<T>(CollectibleBehavior behavior, ref T result,
                                 ref EnumHandling handling);

  /// <summary>
  /// Walk the behaviors on the block, and return whether the default action
  /// should be run.
  /// </summary>
  /// <param name="block">the block to traverse</param>
  /// <param name="initialResult">the value to initialize the result in the
  /// state</param>
  /// <param name="callBehavior">delegate to run on every behavior
  /// on the block (unless handled says to end the traversal early)</param>
  /// <returns>the result of the behaviors</returns>
  public static BehaviorResult<T>
  WalkBlockBehaviors<T>(this Block block, T initialResult,
                        BlockBehaviorDelegate<T> callBehavior) {
    BehaviorResult<T> state = new(initialResult);
    foreach (BlockBehavior behavior in block.BlockBehaviors) {
      EnumHandling behaviorHandled = EnumHandling.PassThrough;
      T tempResult = state.Result;
      callBehavior(behavior, ref tempResult, ref behaviorHandled);
      if (behaviorHandled != EnumHandling.PassThrough) {
        state.Handled = behaviorHandled;
        state.Result = tempResult;
      }
      if (behaviorHandled == EnumHandling.PreventSubsequent) {
        return state;
      }
    }
    return state;
  }

  /// <summary>
  /// Walk the behaviors on the collectible, and return whether the default
  /// action should be run.
  /// </summary>
  /// <param name="collectible">the block to traverse</param>
  /// <param name="initialResult">the value to initialize the result in the
  /// state</param>
  /// <param name="callBehavior">delegate to run on every behavior
  /// on the block (unless handled says to end the traversal early)</param>
  /// <returns>the result of the behaviors</returns>
  public static BehaviorResult<T>
  WalkCollectibleBehaviors<T>(this CollectibleObject collectible,
                              T initialResult,
                              CollectibleBehaviorDelegate<T> callBehavior) {
    BehaviorResult<T> state = new(initialResult);
    foreach (CollectibleBehavior behavior in collectible.CollectibleBehaviors) {
      EnumHandling behaviorHandled = EnumHandling.PassThrough;
      T tempResult = state.Result;
      callBehavior(behavior, ref tempResult, ref behaviorHandled);
      if (behaviorHandled != EnumHandling.PassThrough) {
        state.Handled = behaviorHandled;
        state.Result = tempResult;
      }
      if (behaviorHandled == EnumHandling.PreventSubsequent) {
        return state;
      }
    }
    return state;
  }
}
