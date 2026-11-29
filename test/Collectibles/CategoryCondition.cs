using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Gourmand.Test.Collectibles;

using Real = Gourmand.Collectibles;

[TestClass]
public class CategoryCondition {
  private readonly Real.MatchResolver _resolver;

  public CategoryCondition() {
    _resolver = new(LoadAssets.Server.World, LoadAssets.Server.Api.Logger);
    const string rulesJson = @"
    [
      {
        code: { match: ""game:fruit-*"", type: ""item"" },
        outputs: {
          ""cat1"": [ 11 ]
        }
      },
      {
        code: { match: ""game:fruit-cranberry"", type: ""item"" },
        priority: 2,
        deletes: [
          ""cat1""
        ]
      }
    ]";
    List<Real.MatchRule> rules = ParseItemRules(rulesJson);
    _resolver.Load(rules);
  }

  private static List<Real.MatchRule> ParseItemRules(string json) {
    return JsonUtil.ToObject<List<Real.MatchRule>>(json, "gourmand");
  }

  [TestMethod]
  public void EnumerateMatchesExistingNull() {
    const string json = @"
    {
      input: ""cat1"",
    }
    ";
    Real.CategoryCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CategoryCondition>(null,
                                                                   "gourmand");

    List<CollectibleObject> matches = null;
    cond.EnumerateMatches(_resolver, ref matches);

    Assert.Contains(LoadAssets.GetItem("game", "fruit-pineapple"), matches);
    Assert.Contains(LoadAssets.GetItem("game", "fruit-blueberry"), matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "fruit-cranberry"),
                          matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "firestarter"), matches);
  }

  [TestMethod]
  public void EnumerateMatchesExisting() {
    const string json = @"
    {
      input: ""cat1"",
    }
    ";
    Real.CategoryCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CategoryCondition>(null,
                                                                   "gourmand");

    List<CollectibleObject> matches = [
      LoadAssets.GetItem("game", "fruit-pineapple"),
      LoadAssets.GetItem("game", "fruit-cranberry"),
      LoadAssets.GetItem("game", "firestarter")
    ];
    cond.EnumerateMatches(_resolver, ref matches);

    Assert.Contains(LoadAssets.GetItem("game", "fruit-pineapple"), matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "fruit-blueberry"),
                          matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "fruit-cranberry"),
                          matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "firestarter"), matches);
  }

  [TestMethod]
  public void GetCategoriesOutputEmpty() {
    const string json = @"
    {
      input: ""cat1"",
    }
    ";
    Real.CategoryCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CategoryCondition>(null,
                                                                   "gourmand");

    Dictionary<AssetLocation, IAttribute[]> categories =
        new(cond.GetCategories(_resolver.Resolver, _resolver.CatDict,
                               LoadAssets.GetItem("game", "fruit-pineapple")));
    Assert.AreSequenceEqual(categories, []);
  }

  [TestMethod]
  public void GetCategoriesOutput2() {
    const string json = @"
    {
      input: ""cat1"",
      outputs: [ ""output1"", ""output2"" ]
    }
    ";
    Real.CategoryCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CategoryCondition>(null,
                                                                   "gourmand");

    Dictionary<AssetLocation, IAttribute[]> categories =
        new(cond.GetCategories(_resolver.Resolver, _resolver.CatDict,
                               LoadAssets.GetItem("game", "fruit-pineapple")));
    LoadAssets.AssertCategoriesEqual(
        new Dictionary<AssetLocation, IAttribute> {
          { new AssetLocation("gourmand", "output1"), new LongAttribute(11) },
          { new AssetLocation("gourmand", "output2"), new LongAttribute(11) }
        },
        categories);
  }

  [TestMethod]
  public void Categories2() {
    const string json = @"
    {
      input: ""cat1"",
      outputs: [ ""output1"", ""output2"" ]
    }
    ";
    Real.CategoryCondition cond =
        JsonObject.FromJson(json).AsObject<Real.CategoryCondition>(null,
                                                                   "gourmand");

    Assert.AreSequenceEqual(
        new List<AssetLocation>() {
          new("gourmand", "output1"),
          new("gourmand", "output2"),
        },
        [..cond.Categories],
        Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
  }
}
