using System;
using System.Collections;
using System.Collections.Generic;

using Vintagestory.API.Common;
using Vintagestory.API.Util;

namespace Gourmand.Collectibles;

public class ListAdapter<X>(IList<X> list) : IReadOnlyList<X> {
  private readonly IList<X> _list = list;

  public X this[int index] => _list[index];

  public int Count => _list.Count;

  public IEnumerator<X> GetEnumerator() { return _list.GetEnumerator(); }

  IEnumerator IEnumerable.GetEnumerator() { return _list.GetEnumerator(); }
}

/// <summary>
/// Temporarily holds the state necessary to resolve the matchers. This is
/// destructed after the matchers are resolved.
/// </summary>
public class MatchResolver(IWorldAccessor resolver, ILogger logger) {
  public readonly IWorldAccessor Resolver = resolver;
  private readonly CategoryDict _catdict = new();
  public IReadonlyCategoryDict CatDict => _catdict;

  public readonly ILogger Logger = logger;

  // An dictionary of all item variants, indexed by the first part of their code
  // (everything up to the first '-'). Only items that have a '-' in their code
  // are included in the dictionary.
  private Dictionary<string, List<Item>> ItemVariantsByPrefix {
    get {
      if (field == null) {
        field = [];
        foreach (Item item in Resolver.Items) {
          if (item.Code == null) {
            // ServerSystemBlockSimulation loads the items list with 4000
            // "noitems". They do not have an item code. Skip them.
            continue;
          }
          int variantStart = item.Code.Path.IndexOf('-');
          if (variantStart != -1) {
            string first = item.Code.Path[..variantStart];
            if (!field.TryGetValue(first, out List<Item> items)) {
              items = [];
              field.Add(first, items);
            }
            items.Add(item);
          }
        }
      }
      return field;
    }
  }

  public IReadOnlyList<Item> AllItems {
    get {
      if (field == null) {
        field = Resolver.Items as IReadOnlyList<Item>;
        field ??= new ListAdapter<Item>(Resolver.Items);
      }
      return field;
    }
  } = null;

  public IReadOnlyList<Block> AllBlocks {
    get {
      if (field == null) {
        field = Resolver.Blocks as IReadOnlyList<Block>;
        field ??= new ListAdapter<Block>(Resolver.Blocks);
      }
      return field;
    }
  } = null;

  // An dictionary of all block variants, indexed by the first part of their
  // code (everything up to the first '-'). Only items that have a '-' in their
  // code are included in the dictionary.
  private Dictionary<string, List<Block>> BlockVariantsByPrefix {
    get {
      if (field == null) {
        field = [];
        foreach (Block block in Resolver.Blocks) {
          if (block.Code == null) {
            // Skip unknown blocks (the question mark blocks from deleting mods
            // that were previously installed).
            continue;
          }
          int variantStart = block.Code.Path.IndexOf('-');
          if (variantStart != -1) {
            string first = block.Code.Path[..variantStart];
            if (!field.TryGetValue(first, out List<Block> blocks)) {
              blocks = [];
              field.Add(first, blocks);
            }
            blocks.Add(block);
          }
        }
      }
      return field;
    }
  }

  private static IReadOnlyList<X> GetMatchingCollectibles<X>(
      AssetLocation wildcard,
      System.Func<string, AssetLocation, IReadOnlyList<X>> acceleratedSearch,
      IReadOnlyList<X> all, System.Func<AssetLocation, IReadOnlyList<X>> search,
      System.Func<AssetLocation, IReadOnlyList<X>> getDirect)
      where X : CollectibleObject {
    if (wildcard.Path[0] == '@') {
      // Everything after the @ is a regular expression.
      for (int pos = 1; pos < wildcard.Path.Length; ++pos) {
        if (wildcard.Path[pos] == '-') {
          // Found the hyphen before any special characters. This can be
          // accelerated.
          return acceleratedSearch(wildcard.Path[1..pos], wildcard);
        }
        if (!char.IsAsciiLetterOrDigit(wildcard.Path[pos])) {
          // A special character was found before the hyphen. Use the
          // unaccelerated search.
          return search(wildcard);
        }
      }
      // No hyphen or special character was in the regex. The regex was
      // unnecessary.
      return getDirect(new AssetLocation(wildcard.Domain, wildcard.Path[1..]));
    }
    for (int pos = 0; pos < wildcard.Path.Length; ++pos) {
      if (wildcard.Path[pos] == '-') {
        // Found the hyphen before any special characters.
        for (int starPos = pos + 1; starPos < wildcard.Path.Length; ++starPos) {
          if (wildcard.Path[starPos] == '*') {
            // There is a star, and this can be accelerated.
            return acceleratedSearch(wildcard.Path[0..pos], wildcard);
          }
        }
        // The path is not a wildcard. Use the game's default dictionary.
        return getDirect(wildcard);
      }
      if (wildcard.Path[pos] == '*') {
        if (pos == 0 && wildcard.Path.Length == 1 && wildcard.Domain == "*") {
          return all;
        } else {
          // The asterisk came before the hyphen. This cannot be accelerated.
          return search(wildcard);
        }
      }
    }
    // The path was not a wildcard.
    return getDirect(wildcard);
  }

  private IReadOnlyList<Item>
  GetMatchingItemsWithoutWildcard(AssetLocation code) {
    Item item = Resolver.GetItem(code);
    if (item == null) {
      return [];
    } else {
      return [item];
    }
  }

  private IReadOnlyList<Item>
  AcceleratedGetMatchingItems(string firstPart, AssetLocation wildcard) {
    if (!ItemVariantsByPrefix.TryGetValue(firstPart, out List<Item> search)) {
      return [];
    }
    List<Item> result = [];
    foreach (Item item in search) {
      if (WildcardUtil.Match(wildcard, item.Code)) {
        result.Add(item);
      }
    }
    return result;
  }

  public IReadOnlyList<Item> GetMatchingItems(AssetLocation wildcard) {
    return GetMatchingCollectibles(wildcard, AcceleratedGetMatchingItems,
                                   AllItems, Resolver.SearchItems,
                                   GetMatchingItemsWithoutWildcard);
  }

  private IReadOnlyList<Block>
  GetMatchingBlocksWithoutWildcard(AssetLocation code) {
    Block block = Resolver.GetBlock(code);
    if (block == null) {
      return [];
    } else {
      return [block];
    }
  }

  private IReadOnlyList<Block>
  AcceleratedGetMatchingBlocks(string firstPart, AssetLocation wildcard) {
    if (!BlockVariantsByPrefix.TryGetValue(firstPart, out List<Block> search)) {
      return [];
    }
    List<Block> result = [];
    foreach (Block block in search) {
      if (WildcardUtil.Match(wildcard, block.Code)) {
        result.Add(block);
      }
    }
    return result;
  }

  private IReadOnlyList<Block>
  UnacceleratedGetMatchingBlocks(AssetLocation wildcard) {
    if (wildcard.Domain == "*") {
      // The base game sometimes supports wildcards in the domain, but not in
      // the SearchBlocks method. So this code needs to do it directly.
      List<Block> result = [];
      foreach (Block block in Resolver.Blocks) {
        if (WildcardUtil.Match(wildcard, block.Code)) {
          result.Add(block);
        }
      }
      return result;
    }
    return Resolver.SearchBlocks(wildcard);
  }

  public IReadOnlyList<Block> GetMatchingBlocks(AssetLocation wildcard) {
    return GetMatchingCollectibles(wildcard, AcceleratedGetMatchingBlocks,
                                   AllBlocks, UnacceleratedGetMatchingBlocks,
                                   GetMatchingBlocksWithoutWildcard);
  }

  public IReadOnlyList<CollectibleObject>
  GetMatchingCollectibles(AssetLocation wildcard, EnumItemClass itemClass) {
    return itemClass switch {
      EnumItemClass.Block => GetMatchingBlocks(wildcard),
      EnumItemClass.Item => GetMatchingItems(wildcard),
      _ => throw new ArgumentException("Invalid enum value", nameof(itemClass)),
    };
  }

  /// <summary>
  /// Loads the result of the rules into <see cref="CatDict"/>. It is
  /// recommended to only load rules once. If another set of rules are loaded,
  /// then they must affect different collectibles than the previously loaded
  /// rules.
  /// </summary>
  /// <param name="rules">The rules to load</param>
  public CategoryDict Load(IEnumerable<MatchRule> rules) {
    MatchRuleSorter sorter = new(rules, Resolver.Api.ModLoader);
    CategoryDict accum = new();
    HashSet<AssetLocation> emitted = [];
    foreach (RuleOrCategory entry in sorter.Result) {
      if (entry.Rule != null) {
        foreach (AssetLocation category in entry.Rule.Deletes) {
          accum.Register(category);
        }
        foreach (CollectibleObject collectible in entry.Rule.EnumerateMatches(
                     this)) {
          entry.Rule.UpdateCategories(Resolver, collectible, CatDict, accum,
                                      emitted);
        }
      }
      if (entry.Category != null) {
        accum.Transfer(entry.Category, _catdict);
      }
    }
    return _catdict;
  }
}
