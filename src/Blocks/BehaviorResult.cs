using Vintagestory.API.Common;

namespace Gourmand.Blocks;

public struct BehaviorResult<T>(T defaultResult) {
  public T Result = defaultResult;
  public EnumHandling Handled = EnumHandling.PassThrough;

  public readonly bool ShouldRunDefault =>
      Handled == EnumHandling.Handled || Handled == EnumHandling.PassThrough;

  public readonly bool ShouldUseResult => Handled != EnumHandling.PassThrough;
}
