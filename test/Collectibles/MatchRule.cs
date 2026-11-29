using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Gourmand.Test.Collectibles;

using CategoryValue = Gourmand.CategoryValue;
using Real = Gourmand.Collectibles;

[TestClass]
public class MatchRule {
  private readonly Real.MatchResolver _resolver;

  public MatchRule() {
    _resolver = new(LoadAssets.Server.World, LoadAssets.Server.Api.Logger);
  }

  [TestMethod]
  public void JsonParseMissingOptionals() {
    const string json = @"
    {
    }
    ";
    Real.MatchRule rule = JsonUtil.ToObject<Real.MatchRule>(json, "gourmand");
    Assert.AreEqual(1.0, rule.Priority);
    Assert.AreSequenceEqual([], rule.Outputs.ToList());
    Assert.AreSequenceEqual([], rule.Deletes);
    Assert.AreSequenceEqual([], rule.Conditions.ToList());
  }

  [TestMethod]
  public void JsonParseOutputs() {
    const string json = @"
    {
      outputs: {
        ""category"" : [ ""value"" ]
      }
    }
    ";
    Real.MatchRule rule = JsonUtil.ToObject<Real.MatchRule>(json, "gourmand");
    LoadAssets.AssertCategoriesEqual(
        new Dictionary<AssetLocation, IAttribute> {
          { new("gourmand", "category"), new StringAttribute("value") }
        },
        rule.Outputs);
  }

  [TestMethod]
  public void JsonParseIgnoreNoMatches() {
    const string json = @"
    {
      ignoreNoMatches: true
    }
    ";
    Real.MatchRule rule = JsonUtil.ToObject<Real.MatchRule>(json, "gourmand");
    Assert.IsTrue(rule.IgnoreNoMatches);
  }

  [TestMethod]
  public void EnumerateMatches() {
    const string json = @"
    {
      code: { match: ""game:fruit-*"", type: ""item"", outputs: [ ""category"" ] },
      outputs: {
        ""category"" : [ ""value"" ]
      }
    }
    ";
    Real.MatchRule rule = JsonUtil.ToObject<Real.MatchRule>(json, "gourmand");
    List<CollectibleObject> matches = rule.EnumerateMatches(_resolver);

    Assert.Contains(LoadAssets.GetItem("game", "fruit-pineapple"), matches);
    Assert.Contains(LoadAssets.GetItem("game", "fruit-blueberry"), matches);
    Assert.DoesNotContain(LoadAssets.GetItem("game", "firestarter"), matches);
  }

  [TestMethod]
  public void NoConditions() {
    const string json = @"
    {
      deletes: [ ""category"" ]
    }
    ";
    Real.MatchRule rule =
        JsonObject.FromJson(json).AsObject<Real.MatchRule>(null, "gourmand");
    List<CollectibleObject> matches = rule.EnumerateMatches(_resolver);
    Assert.AreSequenceEqual(
        [], matches,
        Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
  }

  [TestMethod]
  public void UpdateCategoriesLowPriority() {
    Item pineapple = LoadAssets.GetItem("game", "fruit-pineapple");
    const string json = @"
    {
      code: { match: ""game:fruit-*"", type: ""item"", outputs: [ ""category"" ] },
      outputs: {
        ""category"" : [ ""value"" ]
      }
    }
    ";
    Real.MatchRule rule = JsonUtil.ToObject<Real.MatchRule>(json, "gourmand");
    Real.CategoryDict categories = new();
    categories.Set(new AssetLocation("gourmand", "category"), pineapple,
                   new CategoryValue(2, null));
    HashSet<AssetLocation> emitted = [];
    rule.UpdateCategories(_resolver.Resolver, pineapple, _resolver.CatDict,
                          categories, emitted);
    Assert.DoesNotContain(new AssetLocation("gourmand", "category"),
                          emitted.ToList());
    Assert.AreEqual(categories.GetValue(
                        new AssetLocation("gourmand", "category"), pineapple),
                    new CategoryValue(2, null));
  }

  [TestMethod]
  public void UpdateCategoriesHighPriority() {
    Item pineapple = LoadAssets.GetItem("game", "fruit-pineapple");
    const string json = @"
    {
      priority: 1,
      outputs: {
        ""category"" : [ ""value"" ],
        ""category2"" : [ ""value2"" ]
      },
      code: {
        match: ""game:fruit-*"", type: ""item"", outputs: [ ""category"" ]
      }
    }
    ";
    Real.MatchRule rule = JsonUtil.ToObject<Real.MatchRule>(json, "gourmand");
    Real.CategoryDict categories = new();
    categories.Set(new AssetLocation("gourmand", "category"), pineapple,
                   new CategoryValue(0, null));
    HashSet<AssetLocation> emitted = [];
    rule.UpdateCategories(_resolver.Resolver, pineapple, _resolver.CatDict,
                          categories, emitted);
    Assert.AreSequenceEqual(
        [new("gourmand", "category"), new("gourmand", "category2")],
        emitted.ToList(),
        Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
    Assert.AreEqual(
        new CategoryValue(1,
                          [
                            new StringAttribute("value"),
                            new StringAttribute("game:fruit-pineapple")
                          ]),
        categories.GetValue(new AssetLocation("gourmand", "category"),
                            pineapple));
    Assert.AreEqual(new CategoryValue(1, [new StringAttribute("value2")]),
                    categories.GetValue(
                        new AssetLocation("gourmand", "category2"), pineapple));
  }

  [TestMethod]
  public void UpdateCategoriesDelete() {
    Item pineapple = LoadAssets.GetItem("game", "fruit-pineapple");
    const string json = @"
    {
      priority: 1,
      deletes: [
        ""category2""
      ],
      code: {
        match: ""game:fruit-*"", type: ""item"", outputs: [ ""category"" ]
      }
    }
    ";
    Real.MatchRule rule = JsonUtil.ToObject<Real.MatchRule>(json, "gourmand");
    Real.CategoryDict categories = new();
    categories.Set(new AssetLocation("gourmand", "category2"), pineapple,
                   new CategoryValue(0, [new StringAttribute("value")]));
    HashSet<AssetLocation> emitted = [];
    rule.UpdateCategories(_resolver.Resolver, pineapple, _resolver.CatDict,
                          categories, emitted);
    Assert.AreSequenceEqual(
        [new("gourmand", "category"), new("gourmand", "category2")],
        emitted.ToList(),
        Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
    Assert.AreEqual(
        new CategoryValue(1, [new StringAttribute("game:fruit-pineapple")]),
        categories.GetValue(new AssetLocation("gourmand", "category"),
                            pineapple));
    Assert.AreEqual(new CategoryValue(1, null),
                    categories.GetValue(
                        new AssetLocation("gourmand", "category2"), pineapple));
  }
}
