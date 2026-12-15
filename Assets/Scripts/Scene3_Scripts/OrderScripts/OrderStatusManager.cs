//Script9

using System.Collections.Generic;
using UnityEngine;

public class OrderStatusManager : MonoBehaviour
{
    [Header("Scene3Manager")]
    [SerializeField] Scene3Manager Scene3ManagerScript;
    [SerializeField] Scene3_Backend Scene3_BackendScript;

    [Header("PrintManager")]
    [SerializeField] PrintManager PrintManagerScript;

    [Header("PrintBillsManager")]
    [SerializeField] PrintBillsManager PrintBillsManagerScript;

    [Header("Order Status")]
    [SerializeField] GameObject OrderStatusPrefab;
    [SerializeField] GameObject OrderStatusListParent;



    public void CreateOrderStatusPanels()
    {
        SyncPanels(Order => true);
    }

    //Creates ONE panel for this order, unless it already has one.
    public void CreateOrderStatusPanel(OrderSummary Order)
    {
        //true = also look inside inactive objects ( the whole list is inactive while the user isn't on the Orders page ).
        foreach (OrderStatus Panel in OrderStatusListParent.GetComponentsInChildren<OrderStatus>(true))
        {
            if (Panel.OrderSummaryObject.OrderID == Order.OrderID) { return; }
        }

        CreatePanel(Order);
    }

    OrderStatus CreatePanel(OrderSummary Order)
    {
        GameObject OrderStatusObject = Instantiate(
                                                    OrderStatusPrefab,
                                                    OrderStatusListParent.transform
                                                  );

        OrderStatus OrderStatusScript = OrderStatusObject.GetComponent<OrderStatus>();

        OrderStatusScript.InitializeRequiredScripts(
                                                        Scene3ManagerScript,
                                                        Scene3_BackendScript,
                                                        PrintBillsManagerScript,
                                                        this
                                                   );

        OrderStatusScript.SetOrderSummary(Order);

        return OrderStatusScript;
    }




    //Called by the automatic refresh, and when the user opens the page.
    public void Create_ActiveOrdersStatus_Panels()
    {
        SyncPanels
        (
            Order => Order.Status == 0 || Order.Status == 1 || Order.Status == 3
        );
    }

    public void Create_OrderHistoryStatus_Panels()
    {
        SyncPanels
        (
            Order => Order.Status == 2
        );
    }




    //==========================================================================================
    //Brings the panels in line with the freshly downloaded orders ( Scene3_BackendScript.ConfirmedOrders ).
    //
    //The old code skipped every order which already had a panel, so a panel kept the data it was
    //created with ( e.g. Status = Pending ) forever, and only a fresh page visit showed the new status.
    //
    //Now, for every order which belongs on this page ( Belongs() ) :
    //    - no panel yet                        -> a panel is created.
    //    - panel exists, nothing has changed   -> left alone ( no flicker ).
    //    - panel exists, something has changed -> replaced by a new panel with the new data.
    //And panels whose order no longer belongs on this page ( e.g. it just got Collected ) are removed.
    //Panels are kept in the same order as the downloaded orders ( newest first ).
    //==========================================================================================

    //SyncPanels() accepts a function as a parameter.
    //Here, the paramter function accepts an OrderSummary object, and returns a bool.
    void SyncPanels
    (
        System.Func < OrderSummary, bool > Belongs
    )
    {

        //========================================================================================================================================

        // Existing panels, by OrderID.
        Dictionary<int, OrderStatus> Existing = new Dictionary<int, OrderStatus>();

        //Here, we are adding Panels to the Dictionary one-by-one. 
        //As soon as we notice a duplicate Panel, i.e. if OrderStatus_ListParent has 2 Panels with the same OrderID,
        
        //Step 1 - Then we delete the Older Panel object.
        //Step 2 - We assign the new Panel to the deleted Panel's key ( as both of them had the same key / OrderID ) in the dictionary.

        foreach (OrderStatus Panel in OrderStatusListParent.GetComponentsInChildren<OrderStatus>(true))
        {
            int OrderID = Panel.OrderSummaryObject.OrderID;

            if (Existing.ContainsKey(OrderID))
            {
                //Two panels for one order should never happen, but if it does, keep only the first.
                RemovePanel(Panel);

                continue;
            }

            Existing[OrderID] = Panel;
        }
        //========================================================================================================================================



        HashSet<int> Wanted = new HashSet<int>();

        int Position = 0;

        foreach (OrderSummary Order in Scene3_BackendScript.ConfirmedOrders.Orders)
        {
            //For each order, check if the order belongs.
            //This means for ActiveOrders -> Only Pending & Printed Orders belong.
            //For OrderHistory -> Only Collected Orders belong.

            if (!Belongs(Order))
            {
                continue;
            }

            //Due to the Belongs ananyomous function usage, only Orders belonging to ActiveOrders / OrderHistory will be saved in Wanted HashSet.
            Wanted.Add(Order.OrderID);

            OrderStatus OldPanel;

            if (Existing.TryGetValue(Order.OrderID, out OldPanel))
            {
                if (IsSame(OldPanel.OrderSummaryObject, Order))
                {
                    OldPanel.transform.SetSiblingIndex(Position);
                    Position++;

                    continue;
                }

                RemovePanel(OldPanel);
            }

            OrderStatus NewPanel = CreatePanel(Order);

            NewPanel.transform.SetSiblingIndex(Position);
            Position++;
        }

        // Panels of orders which don't belong on this page anymore.
        foreach (KeyValuePair<int, OrderStatus> Pair in Existing)
        {
            if (!Wanted.Contains(Pair.Key))
            {
                RemovePanel(Pair.Value);
            }
        }
    }

    //True if nothing which a panel shows has changed.
    bool IsSame(OrderSummary Old, OrderSummary New)
    {
        return Old.Status == New.Status
             && Old.RemainingTime == New.RemainingTime
             && Old.FinalAmount == New.FinalAmount
             && Old.CompletedAt == New.CompletedAt
             && Old.CollectedAt == New.CollectedAt
             && Old.Prints.Count == New.Prints.Count;
    }

    //Destroys the older, duplicate Panel object.
    void RemovePanel(OrderStatus Panel)
    {
        //Detached first, because Destroy() only happens at the end of the frame, and the old panel must not stay in the list until then.
        Panel.transform.SetParent(null);

        Destroy(Panel.gameObject);
    }




    public void ClickedPreviousPageButton()
    {
        foreach (Transform Child in OrderStatusListParent.transform)
        {
            Destroy(Child.gameObject);
        }

        Scene3ManagerScript.On_ActiveOrdersPage = false;
        Scene3ManagerScript.On_OrderHistoryPage = false;

        Scene3ManagerScript.HomePage();
    }
}
