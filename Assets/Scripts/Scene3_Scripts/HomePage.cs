//Script2

using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class HomePage : MonoBehaviour
{
    [Header("Scene3Manager stuff")]
    [SerializeField] Scene3Manager Scene3ManagerScript;

    [SerializeField] Scene3_Backend Scene3_BackendScript;

    [SerializeField] OrderStatusManager OrderStatusManagerScript;


    [Header("Other stuff")]
    [SerializeField] private TMP_Text Username;





    private void Start()
    {
        Username.text = "Hey " + Script1.UserName;

        Scene3ManagerScript.MessageText.text = "Hello " + Script1.UserName;
        Scene3ManagerScript.EnableMessagePanel();

        //Start the Automatic refreshing.
        Scene3_BackendScript.StartHomePageRefreshing();
    }






    public void ClickedCreateOrder()
    {
        Scene3ManagerScript.CreateOrderPage();
    }

    public void ClickedActiveOrders()
    {
        Scene3ManagerScript.On_OrderHistoryPage = false;
        Scene3ManagerScript.On_ActiveOrdersPage = true;

        Scene3ManagerScript.EnableInvisiblePanel();

        //Commented this out for now.
        /*
        Scene3_BackendScript.GetRecentOrders
        (
            Success =>
            {
                if(Success)
                {
                    Debug.Log("Successfully built PrintDetails for every Pending + Printed order.");

                    OrderStatusManagerScript.CreateOrderStatusPanels();

                    Scene3ManagerScript.OrdersPage();
                }
                else
                {
                    Debug.Log("Couldn't process this request.");

                    //Without this the invisible panel ( enabled above ) would keep blocking every click.
                    Scene3ManagerScript.DisableInvisiblePanel();

                    Scene3ManagerScript.MessageText.text = "Couldn't process this request.";
                    Scene3ManagerScript.EnableMessagePanel();
                }
            }
        );
        */

        Scene3_BackendScript.GetOrdersForCurrentUser
        (
            Success =>
            {
                if (Success)
                {
                    //Debug.Log("Successfully built PrintDetails for every Pending + Printed order.");

                    if (!Scene3_BackendScript.Does_ActiveOrdersExist())
                    {
                        Scene3ManagerScript.DisableInvisiblePanel();

                        Scene3ManagerScript.MessageText.text = "No Active Orders exist.";
                        Scene3ManagerScript.EnableMessagePanel();

                        return;
                    }

                    OrderStatusManagerScript.Create_ActiveOrdersStatus_Panels();

                    Scene3ManagerScript.OrdersPage();
                }
                else
                {
                    Debug.Log("Couldn't process this request.");

                    //Without this the invisible panel ( enabled above ) would keep blocking every click.
                    Scene3ManagerScript.DisableInvisiblePanel();

                    Scene3ManagerScript.MessageText.text = "Couldn't process this request.";
                    Scene3ManagerScript.EnableMessagePanel();
                }
            }
        );
    }

    public void ClickedOrderHistory()
    {
        Scene3ManagerScript.On_ActiveOrdersPage = false;
        Scene3ManagerScript.On_OrderHistoryPage = true;

        Scene3ManagerScript.EnableInvisiblePanel();

        //Commented this out for now.
        /*
        Scene3_BackendScript.GetCollectedOrders
        (
            Success =>
            {
                if (Success)
                {
                    Debug.Log("Successfully built PrintDetails for every Collected order.");

                    OrderStatusManagerScript.CreateOrderStatusPanels();

                    Scene3ManagerScript.OrdersPage();
                }
                else
                {
                    Debug.Log("Couldn't process this request.");

                    //Without this the invisible panel ( enabled above ) would keep blocking every click.
                    Scene3ManagerScript.DisableInvisiblePanel();

                    Scene3ManagerScript.MessageText.text = "Couldn't process this request.";
                    Scene3ManagerScript.EnableMessagePanel();
                }
            }
        );
        */

        Scene3_BackendScript.GetOrdersForCurrentUser
        (
            Success =>
            {
                if (Success)
                {
                    //Debug.Log("Successfully built PrintDetails for every Collected order.");

                    if(!Scene3_BackendScript.Does_OrderHistoryExist())
                    {
                        Scene3ManagerScript.DisableInvisiblePanel();

                        Scene3ManagerScript.MessageText.text = "No Order History exists.";
                        Scene3ManagerScript.EnableMessagePanel();

                        return;
                    }

                    OrderStatusManagerScript.Create_OrderHistoryStatus_Panels();

                    Scene3ManagerScript.OrdersPage();
                }
                else
                {
                    Debug.Log("Couldn't process this request.");

                    //Without this the invisible panel ( enabled above ) would keep blocking every click.
                    Scene3ManagerScript.DisableInvisiblePanel();

                    Scene3ManagerScript.MessageText.text = "Couldn't process this request.";
                    Scene3ManagerScript.EnableMessagePanel();
                }
            }
        );
    }

    public void ClickedViewProfile()
    {
        SceneManager.LoadScene("Scene4_UpdateProfileInfo");
    }
}