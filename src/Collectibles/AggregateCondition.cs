using System.Collections.Generic;
using System.Linq;

using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Gourmand.Collectibles;

abstract public class AggregateCondition : ICondition {
  protected AggregateCondition() {}

  public abstract IEnumerable<ICondition> Conditions { get; }

  public IEnumerable<AssetLocation> Categories {
    get {
      IEnumerable<AssetLocation> result = [];
      foreach (ICondition cond in Conditions) {
        result = result.Concat(cond.Categories);
      }
      return result;
    }
  }

  public IEnumerable<KeyValuePair<AssetLocation, IAttribute[]>>
  GetCategories(IWorldAccessor resolver, IReadonlyCategoryDict catdict,
                CollectibleObject match) {
    IEnumerable<KeyValuePair<AssetLocation, IAttribute[]>> result = [];
    foreach (ICondition cond in Conditions) {
      result = result.Concat(cond.GetCategories(resolver, catdict, match));
    }
    return result;
  }

  public void EnumerateMatches(MatchResolver resolver,
                               ref List<CollectibleObject> matches) {
    foreach (ICondition cond in Conditions) {
      if (cond == null) {
        continue;
      }
      cond.EnumerateMatches(resolver, ref matches);
    }
  }
}
