//namespaces =
using UnityEngine;
using TMPro;



public class PrintPrices : MonoBehaviour
{
    //Reference to scripts =
    [SerializeField] Scene3Manager Scene3ManagerScript;
    [SerializeField] Scene3_Backend Scene3_BackendScript;

    [SerializeField] PrintBillsManager PrintBillsManagerScript;


    //Reference to each text fields =
    [SerializeField] TMP_Text BW_SS;
    [SerializeField] TMP_Text BW_DS;
    [SerializeField] TMP_Text Color_SS;
    [SerializeField] TMP_Text Color_DS;


    //Pricing values
    public double BW_SS_int;
    public double BW_DS_int;
    public double Color_SS_int;
    public double Color_DS_int;


    [SerializeField] public TMP_Text StationeryName;






    public void Retrieve_Prices()
    {
        Scene3_BackendScript.GetPricing
        (
            Script1.StationeryID,
            (received, prices) =>
            {
                if (!received)
                {
                    Scene3ManagerScript.DisableAllPanels();
                    Scene3ManagerScript.EnablePrintManager();
                    

                    Scene3ManagerScript.MessageText.text = "Couldn't retrieve print prices from the server. "
                                                         + "Try again later.";

                    Scene3ManagerScript.EnableMessagePanel();

                    return;
                }

                BW_SS_int       = prices.PriceSingleSidedBW;
                Color_SS_int    = prices.PriceSingleSidedColor;
                BW_DS_int       = prices.PriceDoubleSidedBW;
                Color_DS_int    = prices.PriceDoubleSidedColor;


                BW_SS.text      = "`" + BW_SS_int.ToString();
                Color_SS.text   = "`" + Color_SS_int.ToString();
                BW_DS.text      = "`" + BW_DS_int.ToString();
                Color_DS.text   = "`" + Color_DS_int.ToString();

                //Note - CreateBills does not use the pricing values stored in PrintPrices script...
                //It just sends a get request to backend, sending the info about the selected prints,
                //it's print settings, etc. In return, the same request provides the bill for each print.

                PrintBillsManagerScript.CreateBills();
            }
        );
    }





    public void Clicked_PreviousPageButton()
    {
        Scene3ManagerScript.DisableAllPanels();
        Scene3ManagerScript.EnablePrintBillsManager();
    }
}
