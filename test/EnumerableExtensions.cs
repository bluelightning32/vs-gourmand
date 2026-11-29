namespace Gourmand.Test;

[TestClass]
public class EnumerableExtensions {
  [TestMethod]
  public void InterleaveEmpty() {
    IEnumerable<int>[] merge = [];

    Assert.AreSequenceEqual([], merge.Interleave().ToArray());
  }

  [TestMethod]
  public void InterleaveDiffLengths() {
    IEnumerable<int>[] merge = [
      [1, 3],
      [2],
      [],
    ];

    Assert.AreSequenceEqual([1, 2, 3], [..merge.Interleave()]);
  }

  [TestMethod]
  public void InterleaveMany() {
    IEnumerable<int>[] merge = [
      [1, 3, 5],
      [2, 4, 6],
      [],
    ];

    Assert.AreSequenceEqual([1, 2, 3, 4, 5, 6], [..merge.Interleave()]);
  }
}
