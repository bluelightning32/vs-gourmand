using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using System;
using System.Collections.Generic;
using System.Linq;

using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Gourmand.Collectibles;

public class AttributeCondition(string[] path, JToken value,
                                AssetLocation[] outputs)
    : ICondition {
  [JsonProperty(Required = Required.Always)]
  readonly public string[] Path = path;
  [JsonProperty]
  public readonly JToken Value = value;
  [JsonProperty]
  public readonly AssetLocation[] Outputs = outputs ?? [];

  [JsonIgnore]
  public IEnumerable<AssetLocation> Categories => Outputs;

  public IEnumerable<KeyValuePair<AssetLocation, IAttribute[]>>
  GetCategories(IWorldAccessor resolver, IReadonlyCategoryDict catdict,
                CollectibleObject match) {
    JsonObject found = match.Attributes;
    foreach (string name in Path) {
      found = found[name];
    }
    foreach (AssetLocation category in Outputs) {
      yield return new KeyValuePair<AssetLocation, IAttribute[]>(
          category, [found.ToAttribute()]);
    }
  }

  public void EnumerateMatches(MatchResolver resolver,
                               ref List<CollectibleObject> matches) {
    matches ??= [..resolver.Resolver.Blocks.Concat<CollectibleObject>(
        resolver.Resolver.Items)];
    matches.RemoveAll((c) => !IsMatch(c.Attributes));
  }

  private bool IsMatch(JsonObject attributes) {
    if (attributes == null) {
      return false;
    }
    foreach (string name in Path) {
      attributes = attributes[name];
    }
    if (Value != null) {
      return JToken.DeepEquals(attributes.Token, Value);
    } else {
      return attributes.Exists;
    }
  }
}
