using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine.Purchasing;

// Only instantiate for a configured mobile storefront. Restored pending orders
// use exactly the same delivery path as new purchases.
public sealed class RubyStore : IDisposable
{
    readonly DominoSession session;
    readonly string product,store,account;
    readonly Action<string,bool> notify;
    readonly StoreController controller;
    readonly HashSet<string> sending = new HashSet<string>();
    bool disposed;
    public string Price { get; private set; }
    public bool Busy { get; private set; }

    public RubyStore(DominoSession session,string store,string account,string product,Action<string,bool> notify)
    {
        this.session=session;
        this.store=store;
        this.account=account;
        this.product=product;
        this.notify=notify;
        controller=UnityIAPServices.StoreController();
        controller.OnProductsFetched+=Products;
        controller.OnPurchasePending+=Deliver;
        controller.OnPurchasesFetched+=Restore;
        controller.OnPurchaseFailed+=Failed;
        controller.OnPurchaseDeferred+=Deferred;
        controller.OnPurchaseConfirmed+=Confirmed;
        controller.OnProductsFetchFailed+=ProductsFailed;
        controller.OnPurchasesFetchFailed+=OrdersFailed;
        controller.OnStoreDisconnected+=Disconnected;
    }

    public async void Connect()
    {
        try
        {
            await controller.Connect();
            if (disposed) return;
            if (store=="apple") controller.AppleStoreExtendedService.SetAppAccountToken(Guid.Parse(account));
            else controller.GooglePlayStoreExtendedService.SetObfuscatedAccountId(account);
            controller.FetchProducts(new List<ProductDefinition>{ new ProductDefinition(product,ProductType.Consumable) });
        }
        catch (Exception) { Unavailable(); }
    }

    void Products(List<Product> products)
    {
        var pack=products.FirstOrDefault(p=>p.definition.id==product && p.availableToPurchase);
        if (pack==null) { Unavailable(); return; }
        Price=pack.metadata.localizedPriceString;
        notify(null,false);
        controller.FetchPurchases();
    }

    public void Buy()
    {
        if (disposed || Busy || Price==null) return;
        Busy=true;
        try { controller.PurchaseProduct(product); }
        catch (Exception) { Unavailable(); }
    }

    void Restore(Orders orders)
    {
        foreach (var order in orders.PendingOrders) Deliver(order);
    }

    async void Deliver(PendingOrder order)
    {
        if (disposed || !order.CartOrdered.Items().Any(i=>i.Product.definition.id==product)) return;
        string proof=store=="apple" ? order.Info.Apple?.jwsRepresentation : order.Info.Google?.PurchaseToken;
        if (string.IsNullOrEmpty(proof)) { Unavailable(); return; }
        if (!sending.Add(proof)) return;
        try
        {
            if (!await session.Redeem(store,proof) || disposed) return;
            controller.ConfirmPurchase(order);
            notify("Rubies delivered.",true);
        }
        catch (Exception)
        {
            if (!disposed) notify("Verification pending. Reopen the game to retry.",false);
        }
        finally { sending.Remove(proof); Busy=false; }
    }

    void Unavailable() { Busy=false; Price=null; if (!disposed) notify("Store unavailable.",false); }
    void Disconnected(StoreConnectionFailureDescription _) => Unavailable();
    void ProductsFailed(ProductFetchFailed _) => Unavailable();
    void OrdersFailed(PurchasesFetchFailureDescription _) => Unavailable();
    void Failed(FailedOrder _) { Busy=false; notify("Purchase did not complete.",false); }
    void Deferred(DeferredOrder _) { Busy=false; notify("Awaiting store approval.",false); }
    void Confirmed(Order order)
    {
        if (order is FailedOrder) notify("Store confirmation pending. Reopen the game to retry.",false);
    }

    public void Dispose()
    {
        disposed=true;
        controller.OnProductsFetched-=Products;
        controller.OnPurchasePending-=Deliver;
        controller.OnPurchasesFetched-=Restore;
        controller.OnPurchaseFailed-=Failed;
        controller.OnPurchaseDeferred-=Deferred;
        controller.OnPurchaseConfirmed-=Confirmed;
        controller.OnProductsFetchFailed-=ProductsFailed;
        controller.OnPurchasesFetchFailed-=OrdersFailed;
        controller.OnStoreDisconnected-=Disconnected;
    }
}
