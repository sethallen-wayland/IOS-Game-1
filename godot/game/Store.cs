// Port of src/platform/store.ts: the catalogue of things to buy and the purchase system behind a small interface.
// There is NO real payment code here. StandInStore asks for a confirmation on a clearly labelled test sheet and records
// ownership in the profile; a real shop (Steam, a platform store) would be another IStore.
using System;
using System.Collections.Generic;
using System.Linq;
using Engine = Meridian.Core.Engine;

namespace Meridian.Game;

#pragma warning disable CS8981, IDE1006
public sealed record Product(string id, string title, string price, string description);
/// ok, or why not: "cancelled" | "failed".
public sealed record PurchaseResult(bool ok, string? id, string? reason);

public interface IStore
{
    IReadOnlyList<Product> Products();
    /// Starts a purchase; `done` is called once with the outcome (after the player has answered).
    void Purchase(string id, Action<PurchaseResult> done);
    /// What the store says this player already owns (for "Restore purchases").
    IReadOnlyList<string> Restore();
    IReadOnlyList<string> Owned();
}

public static class Catalogue
{
    public const string BUNDLE_ID = "bundle.all";
    public static string raceProductId(string race) => $"race.{race}";

    public static readonly IReadOnlyList<Product> CATALOGUE = Engine.RACE_LIST.Where((c) => !Engine.RACES[c].free)
        .Select((c) => new Product(raceProductId(c), Engine.RACES[c].name, "$1.99", $"Play as the {Engine.RACES[c].name}"))
        .Append(new Product(BUNDLE_ID, "All races", "$5.99", "Every race, including future ones")).ToList();
    public static Product? Find(string id) => CATALOGUE.FirstOrDefault((p) => p.id == id);
}

/// Stand-in for a real shop: no money moves. `confirm` shows the test sheet (its button reads T.shop.testButton,
/// "Test purchase — no money is taken") and answers yes or no; ownership is loaded from and saved to the profile.
public sealed class StandInStore : IStore
{
    /// The label of the only button that completes a purchase here.
    public const string ButtonLabel = "Test purchase — no money is taken";
    readonly Func<List<string>> load; readonly Action<List<string>> save; readonly Action<Product, Action<bool>> confirm;
    public StandInStore(Func<List<string>> load, Action<List<string>> save, Action<Product, Action<bool>> confirm) { this.load = load; this.save = save; this.confirm = confirm; }

    public IReadOnlyList<Product> Products() => Catalogue.CATALOGUE;
    public void Purchase(string id, Action<PurchaseResult> done)
    {
        var product = Catalogue.Find(id);
        if (product == null) { done(new PurchaseResult(false, null, "failed")); return; }
        confirm(product, (yes) =>
        {
            if (!yes) { done(new PurchaseResult(false, null, "cancelled")); return; }
            var owned = load();
            if (!owned.Contains(id)) save(owned.Append(id).ToList());
            done(new PurchaseResult(true, id, null));
        });
    }
    public IReadOnlyList<string> Restore() => load();
    public IReadOnlyList<string> Owned() => load();
}
