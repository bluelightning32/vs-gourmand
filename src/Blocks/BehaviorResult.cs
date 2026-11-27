using Vintagestory.API.Common;

namespace Gourmand.Blocks;

public struct BehaviorResult<T> {
  public T Result;
  public EnumHandling Handled = EnumHandling.PassThrough;

  public BehaviorResult(T defaultResult) { Result = defaultResult; }

  public readonly bool ShouldRunDefault =>
      Handled == EnumHandling.Handled || Handled == EnumHandling.PassThrough;

  public readonly bool ShouldUseResult => Handled != EnumHandling.PassThrough;
}
