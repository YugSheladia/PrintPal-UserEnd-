using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;






//==================================
// CREATE ORDER CLASSES
//==================================
[System.Serializable]
public class CreateOrderRequest
{
    public int UserID;
    public int StationeryID;
    public float FinalAmount;

    public List<int> PrintIDs;
}

[System.Serializable]
public class PrintDTO
{
    public int PrintNumber;
    public int PrintID;

    public string PDFName;
    public string PDFFilePath;

    public int Pages;
    public int Copies;

    public int PageSelection;
    public int SideSelection;
    public int Collated;
    public int Orientation;
    public int Margin;
    public int PagesPerSheet;
    public int Color;

    public int EffectiveSheets;
    public float BillAmount;
}

[System.Serializable]
public class CurrentOrderResponse
{
    public bool Success;

    public int OrderID;
    public int OTP;

    //public PrintSummary[] Prints;

    public string Message;
}







//=======================================================
// Receive all possible info about an issued order.
//=======================================================

// ORDERS TABLE
[System.Serializable]
public class OrderSummary
{
    public int OrderID;
    public int UserID;

    public int OrderOTP;

    public float FinalAmount;

    public int Status;

    public int ArchivedByUser;

    public string CreatedAt;
    public string CompletedAt;
    public string CollectedAt;

    public int RemainingTime;

    public string ArchivedByUserAt;

    public int Completed;

    public List<PrintDetails> Prints = new();
}

[System.Serializable]
public class OrderSummaryWrapper
{
    public bool Success;

    public List<OrderSummary> Orders = new();
}


// PRINTS TABLE
[System.Serializable]
public class PrintSummary
{
    public int PrintID;

    public int PrintNumber;

    public int OrderID;

    public string PDFName;
    public string PDFFilePath;

    public int TotalPages;
}

[System.Serializable]
public class PrintSummaryWrapper
{
    public List<PrintSummary> Prints = new();
}


// PRINT SETTINGS TABLE
[System.Serializable]
public class PrintSettingsSummary
{
    public int PrintSettingsID;

    public int PrintID;

    public int PageSelection;
    public int SideSelection;
    public int Collated;
    public int Orientation;
    public int Margin;
    public int PagesPerSheet;

    public int Color;
    public int Copies;
}

[System.Serializable]
public class PrintSettingsSummaryWrapper
{
    public List<PrintSettingsSummary> PrintSettings = new();
}


// PRINT BILLS TABLE
[System.Serializable]
public class PrintBillsSummary
{
    public int PrintBillID;

    public int PrintID;

    public int TotalPages;

    public int EffectiveSheets;

    public int TotalCopies;

    public int Color;

    public int SideSelection;

    public int PagesPerSheet;

    public float BillAmount;
}

[System.Serializable]
public class PrintBillsSummaryWrapper
{
    public List<PrintBillsSummary> PrintBills = new();
}


// STATIONERIES TABLE
[System.Serializable]
public class StationerySummary
{
    public int StationeryID;

    public string StationeryName;

    public string UPINumber;
    public string PhoneNumber;
    public string Email;

    public int AutomaticPrinting;
    public int IsActive;

    public string CreatedAt;
}

[System.Serializable]
public class StationerySummaryWrapper
{
    public bool Success;
    public string Message;

    public StationerySummary[] Stationeries;
}


// PDF Upload Response
[System.Serializable]
public class UploadResponse
{
    public bool Success;
    public string Message;

    public int PrintID;
    public string PDFName;

    public int TotalPages;
    public int FileSize;
}








//===================================================================================
//These classes exist to check which type of prints are supported by a stationery.
//===================================================================================
[System.Serializable]
public class StationeryPrinterInfo
{
    public int StationeryPrinterID;
    public int StationeryID;

    public string PrinterName;

    public bool SupportsDoubleSidedPrinting;
    public bool SupportsColorPrinting;
}

[System.Serializable]
public class GetStationeryPrintersResponse
{
    public bool Success;
    public string Message;

    public StationeryPrinterInfo[] Printers;
}







//==================================================
// MAIN CLASS
//==================================================
public class Scene3_Backend : MonoBehaviour
{
    [SerializeField] Scene3Manager Scene3ManagerScript;
    [SerializeField] PrintManager PrintManagerScript;
    [SerializeField] PrintBillsManager PrintBillsManagerScript;
    [SerializeField] OrderStatusManager OrderStatusManagerScript;

    [SerializeField] UpdateStationery2 UpdateStationery2Script;

    [SerializeField] PrintPrices PrintPricesScript;


    // Creating an Order Request & Server Response.
    CreateOrderRequest CurrentOrderRequest;
    CurrentOrderResponse CurrentOrderResponse;


    // Wrapper objects.
    public OrderSummaryWrapper ConfirmedOrders = new();
    public PrintSummaryWrapper ConfirmedPrints = new();
    public PrintSettingsSummaryWrapper ConfirmedPrintSettings = new();
    public PrintBillsSummaryWrapper ConfirmedPrintBills = new();



    bool OperationSucceeded;

    public void CreateOrder()
    {
        StartCoroutine(CreateOrderRoutine());
    }

    IEnumerator CreateOrderRoutine()
    {
        //Very important : Setting OperationSucceded = true.
        //Say the user clicks on Pay, and for some reason, due to some error, OperationSucceeded becomes false.
        //If the user clicks on Pay again, it is important that OperationSucceeded is reset, hence the following line of code.
        OperationSucceeded = true;

        CurrentOrderRequest = new CreateOrderRequest();

        CurrentOrderRequest.UserID = Script1.UserID;
        CurrentOrderRequest.StationeryID = Script1.StationeryID;
        CurrentOrderRequest.FinalAmount = PrintBillsManagerScript.FinalBillAmount;

        CurrentOrderRequest.PrintIDs = new List<int>();


        yield return ValidateAllPDFs();


        if (!OperationSucceeded)
        {
            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Debug.Log("fffff");
            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnablePrintBillsManager();

            yield break;
        }

        yield return UploadAllPrints();


        if (!OperationSucceeded)
        {
            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Debug.Log("gggg");
            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnablePrintBillsManager();

            yield break;
        }

        yield return SubmitOrder();

        if (!OperationSucceeded)
        {
            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Debug.Log("hhhhh");
            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnablePrintBillsManager();

            yield break;
        }

        //Debug.Log("Done");

        PrintBillsManagerScript.ConfirmOrder();
    }

    IEnumerator ValidateAllPDFs()
    {
        foreach (PrintDetails print in PrintManagerScript.PrintDetailsList)
        {
            if (!File.Exists(print.PDFFilePath))
            {
                Debug.LogError("File does not exist:\n" + print.PDFFilePath);
                OperationSucceeded = false;

                Scene3ManagerScript.MessageText.text = "PDF could not be found";
                Scene3ManagerScript.EnableMessagePanel();

                yield break;
            }

            if (Path.GetExtension(print.PDFFilePath).ToLower() != ".pdf")
            {
                Debug.LogError("Not a PDF:\n" + print.PDFFilePath);
                OperationSucceeded = false;

                Scene3ManagerScript.MessageText.text = "File is of incorrect extension";
                Scene3ManagerScript.EnableMessagePanel();

                yield break;
            }

            FileInfo fileInfo = new FileInfo(print.PDFFilePath);

            if (fileInfo.Length == 0)
            {
                Debug.LogError("PDF is empty:\n" + print.PDFFilePath);
                OperationSucceeded = false;

                Scene3ManagerScript.MessageText.text = "PDF is empty";
                Scene3ManagerScript.EnableMessagePanel();

                yield break;
            }

            byte[] header = new byte[5];

            using (FileStream stream = File.OpenRead(print.PDFFilePath))
            {
                stream.Read(header, 0, 5);
            }

            string headerString = System.Text.Encoding.ASCII.GetString(header);

            if (headerString != "%PDF-")
            {
                Debug.LogError("Invalid PDF:\n" + print.PDFFilePath);
                OperationSucceeded = false;

                Scene3ManagerScript.MessageText.text = "Invalid PDF.";
                Scene3ManagerScript.EnableMessagePanel();

                yield break;
            }
        }

        Debug.Log("All PDFs validated successfully.");
    }

    IEnumerator UploadAllPrints()
    {
        foreach (PrintDetails print in PrintManagerScript.PrintDetailsList)
        {
            if (!File.Exists(print.PDFFilePath))
            {
                Debug.LogError("File not found:\n" + print.PDFFilePath);

                OperationSucceeded = false;

                Scene3ManagerScript.MessageText.text = "PDF could not be found";

                Scene3ManagerScript.EnableMessagePanel();

                Scene3ManagerScript.DisableAllPanels();

                Scene3ManagerScript.EnablePrintBillsManager();

                yield break;
            }

            byte[] pdfBytes = File.ReadAllBytes(print.PDFFilePath);

            WWWForm form = new WWWForm();

            //--------------------------------------------------
            // PDF
            //--------------------------------------------------

            form.AddBinaryData
            (
                "PDF",
                pdfBytes,
                Path.GetFileName(print.PDFFilePath),
                "application/pdf"
            );

            //--------------------------------------------------
            // Print information
            //--------------------------------------------------

            form.AddField("PrintNumber", print.PrintNumber);

            form.AddField("PDFName", Path.GetFileName(print.PDFFilePath));
            form.AddField("PrintFilePath", print.PDFFilePath);

            form.AddField("PageSelection", (int)print.PageSelection);
            form.AddField("SideSelection", (int)print.SideSelection);
            form.AddField("Collated", (int)print.CollatedOrNot);
            form.AddField("Orientation", (int)print.Orientation);
            form.AddField("Margin", (int)print.Margin);
            form.AddField("PagesPerSheet", (int)print.PagesPerSheet);
            form.AddField("Color", (int)print.Color);

            form.AddField("Copies", print.Copies);

            form.AddField("EffectiveSheets", print.EffectiveSheets);


            //Looks weird, but this is just to avoid issues the bill amount being a float value. 
            form.AddField("BillAmount", print.BillAmount.ToString(CultureInfo.InvariantCulture));


            using (UnityWebRequest request = UnityWebRequest.Post(
                                                                    "https://printpal-backend.onrender.com/upload-print", form)
                                                                 )
            {
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError(request.error);

                    if (!string.IsNullOrEmpty(request.downloadHandler.text))
                    {
                        Debug.LogError(request.downloadHandler.text);

                        Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
                        Scene3ManagerScript.EnableMessagePanel();

                        Scene3ManagerScript.DisableAllPanels();
                        Scene3ManagerScript.EnablePrintBillsManager();
                    }


                    OperationSucceeded = false;


                    Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";

                    Scene3ManagerScript.EnableMessagePanel();

                    Scene3ManagerScript.DisableAllPanels();

                    Scene3ManagerScript.EnablePrintBillsManager();

                    yield break;
                }


                UploadResponse response = JsonUtility.FromJson<UploadResponse>(request.downloadHandler.text);

                if (!response.Success)
                {

                    Debug.LogError(response.Message);
                    OperationSucceeded = false;


                    Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
                    Scene3ManagerScript.EnableMessagePanel();


                    Scene3ManagerScript.DisableAllPanels();
                    Scene3ManagerScript.EnablePrintBillsManager();

                    yield break;
                }

                //--------------------------------------------------
                // Save PrintID for CreateOrder()
                //--------------------------------------------------

                CurrentOrderRequest.PrintIDs.Add(response.PrintID);

                //--------------------------------------------------
                // Optional: update local data
                //--------------------------------------------------

                print.PrintID = response.PrintID;     //Added by me.
                print.Pages = response.TotalPages;
                print.FileSize = response.FileSize;
                print.PDFName = response.PDFName;


                Debug.Log($"Uploaded Print #{print.PrintNumber} (ID = {response.PrintID})");
            }
        }

        //Debug.Log("All prints uploaded successfully.");
    }

    IEnumerator SubmitOrder()
    {
        string json = JsonUtility.ToJson(CurrentOrderRequest);

        //Debug.Log(json);

        byte[] raw = System.Text.Encoding.UTF8.GetBytes(json);

        UnityWebRequest request = new UnityWebRequest(
                                                        "https://printpal-backend.onrender.com/create-order",
                                                        "POST"
                                                     );

        request.uploadHandler = new UploadHandlerRaw(raw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader(
                                    "Content-Type",
                                    "application/json"
                                );

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(request.error);

            if (!string.IsNullOrEmpty(request.downloadHandler.text))
            {
                Debug.LogError(request.downloadHandler.text);
            }

            OperationSucceeded = false;

            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            yield break;
        }

        CurrentOrderResponse = JsonUtility.FromJson<CurrentOrderResponse>(
                                                                            request.downloadHandler.text
                                                                         );

        if (!CurrentOrderResponse.Success)
        {
            Debug.LogError(CurrentOrderResponse.Message);
            OperationSucceeded = false;

            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            yield break;
        }

        Debug.Log(
                    "Order Created \n" +
                    "\nOrder ID = " + CurrentOrderResponse.OrderID +
                    "\nOTP = " + CurrentOrderResponse.OTP
                 );
    }










    //==============================================================
    //Only ONE order download may run at a time.
    //Every download clears and refills ConfirmedOrders / ConfirmedPrints / etc., so two downloads running together
    //( e.g. the 5 second Home Page refresh + the user clicking Active Orders ) would wipe each other's lists
    //and could throw "Collection was modified" inside the foreach loops.
    //==============================================================
    bool OrdersDownloading = false;

    //Wraps an OnComplete so that the "download running" flag is released right before the caller's OnComplete runs.
    System.Action<bool> ReleaseWhenDone(System.Action<bool> OnComplete)
    {
        return Success =>
        {
            OrdersDownloading = false;

            OnComplete?.Invoke(Success);
        };
    }

    //JsonUtility.FromJson, but a bad / non-JSON reply gives null instead of throwing ( which would leave OrdersDownloading stuck on true ).
    T ParseJson<T>(string Text) where T : class
    {
        try
        {
            return JsonUtility.FromJson<T>(Text);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Could not read server reply: " + e.Message);

            return null;
        }
    }


    //==============================================================
    //Order Downloading stuff -
    //
    //Every function which downloads orders can now be given an OnComplete callback:
    //    OnComplete( true )  = everything was downloaded and the order panels were created.
    //    OnComplete( false ) = something went wrong ( the error message has already been shown ).
    //It is called once, after everything has finished ( including the creation of the order panels ).
    //OnComplete is optional, so calls which don't pass one keep working exactly as before.
    //==============================================================

    // Download all User Orders.
    public void GetOrdersForCurrentUser(System.Action<bool> OnComplete = null)
    {
        StartCoroutine(GetOrders(OnComplete));
    }
    IEnumerator GetOrders(System.Action<bool> OnComplete)
    {
        //Wait for any other order download to finish, then take over.
        while (OrdersDownloading)
        {
            yield return null;
        }

        OrdersDownloading = true;
        OnComplete = ReleaseWhenDone(OnComplete);

        //Debug.Log("Downloading Orders...");

        // Clear previously downloaded data.
        ConfirmedOrders.Orders.Clear();
        ConfirmedPrints.Prints.Clear();
        ConfirmedPrintSettings.PrintSettings.Clear();
        ConfirmedPrintBills.PrintBills.Clear();

        UnityWebRequest request = UnityWebRequest.Get
                                                  (
                                                        "https://printpal-backend.onrender.com/orders/user/id/"
                                                        + Script1.UserID
                                                  );

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(request.error);

            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            OnComplete?.Invoke(false);
            yield break;
        }

        //Debug.Log(request.downloadHandler.text);

        OrderSummaryWrapper Response = ParseJson<OrderSummaryWrapper>
                                                   (
                                                        request.downloadHandler.text
                                                   );

        if (Response == null || !Response.Success)
        {
            Debug.LogError("Failed to download orders.");

            Scene3ManagerScript.MessageText.text = "Failed to download orders, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            OnComplete?.Invoke(false);
            yield break;
        }

        if (Response.Orders != null)
        {
            ConfirmedOrders.Orders.AddRange(Response.Orders);
        }

        Debug.Log
        (
            "Downloaded "
            + ConfirmedOrders.Orders.Count
            + " Orders."
        );

        //The last step of this chain ( GetPrintBills() ) is the one which calls OnComplete.
        yield return StartCoroutine(GetPrints(OnComplete));

        //Debug.Log("Finished downloading Orders.");
    }

    //Download Pending + Printed Orders.
    public void GetRecentOrders(System.Action<bool> OnComplete = null)
    {
        StartCoroutine(GetRecentOrdersFromServer(OnComplete));
    }
    IEnumerator GetRecentOrdersFromServer(System.Action<bool> OnComplete)
    {
        //Wait for any other order download to finish, then take over.
        while (OrdersDownloading)
        {
            yield return null;
        }

        OrdersDownloading = true;
        OnComplete = ReleaseWhenDone(OnComplete);

        ConfirmedOrders.Orders.Clear();
        ConfirmedPrints.Prints.Clear();
        ConfirmedPrintSettings.PrintSettings.Clear();
        ConfirmedPrintBills.PrintBills.Clear();

        UnityWebRequest request = UnityWebRequest.Get
                                                  (
                                                        $"https://printpal-backend.onrender.com/get-active-orders/{Script1.UserID}"
                                                  );

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(request.error);

            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnableHomePage();

            OnComplete?.Invoke(false);
            yield break;
        }

        Debug.Log(request.downloadHandler.text);

        OrderSummaryWrapper Response = ParseJson<OrderSummaryWrapper>
                                                   (
                                                        request.downloadHandler.text
                                                   );

        if (Response == null || !Response.Success)
        {
            Debug.LogError("Failed to download orders.");

            Scene3ManagerScript.MessageText.text = "Failed to download orders, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnableHomePage();

            OnComplete?.Invoke(false);
            yield break;
        }

        if (Response.Orders != null)
        {
            ConfirmedOrders.Orders.AddRange(Response.Orders);
        }

        Debug.Log
        (
            "Downloaded "
            + ConfirmedOrders.Orders.Count
            + " Orders."
        );

        yield return StartCoroutine(GetPrints(OnComplete));

        Debug.Log("Finished downloading recent Orders.");
    }

    //Download Collected Orders.
    public void GetCollectedOrders(System.Action<bool> OnComplete = null)
    {
        StartCoroutine(GetCollectedOrdersFromServer(OnComplete));
    }
    IEnumerator GetCollectedOrdersFromServer(System.Action<bool> OnComplete)
    {
        //Wait for any other order download to finish, then take over.
        while (OrdersDownloading)
        {
            yield return null;
        }

        OrdersDownloading = true;
        OnComplete = ReleaseWhenDone(OnComplete);

        ConfirmedOrders.Orders.Clear();
        ConfirmedPrints.Prints.Clear();
        ConfirmedPrintSettings.PrintSettings.Clear();
        ConfirmedPrintBills.PrintBills.Clear();

        UnityWebRequest request = UnityWebRequest.Get
                                                  (
                                                        $"https://printpal-backend.onrender.com/get-collected-orders/{Script1.UserID}"
                                                  );

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(request.error);

            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnableHomePage();

            OnComplete?.Invoke(false);
            yield break;
        }

        Debug.Log(request.downloadHandler.text);

        OrderSummaryWrapper Response = ParseJson<OrderSummaryWrapper>
                                                   (
                                                        request.downloadHandler.text
                                                   );

        if (Response == null || !Response.Success)
        {
            Debug.LogError("Failed to download orders.");

            Scene3ManagerScript.MessageText.text = "Failed to download orders, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnableHomePage();

            OnComplete?.Invoke(false);
            yield break;
        }

        if (Response.Orders != null)
        {
            ConfirmedOrders.Orders.AddRange(Response.Orders);
        }

        Debug.Log
        (
            "Downloaded "
            + ConfirmedOrders.Orders.Count
            + " Orders."
        );

        yield return StartCoroutine(GetPrints(OnComplete));

        Debug.Log("Finished downloading Collected Orders.");
    }










    //Used by above functions.
    //GetOrders() -> GetPrints() -> GetPrintSettings() -> GetPrintBills() -> BuildPrintDetails()
    //
    //OnComplete is passed along the chain. Every step remembers if any of ITS requests failed ( AllSucceeded ),
    //and the last step ( GetPrintBills() ) calls OnComplete once, with true only if no request in the whole chain failed.
    //( As before, a failed request doesn't stop the chain - the orders which could be built are still shown. )
    IEnumerator GetPrints(System.Action<bool> OnComplete)
    {
        //Debug.Log("Downloading Prints...");

        bool AllSucceeded = true;

        foreach (OrderSummary Order in ConfirmedOrders.Orders)
        {
            UnityWebRequest request = UnityWebRequest.Get
                                                      (
                                                            "https://printpal-backend.onrender.com/prints/order/"
                                                            + Order.OrderID
                                                      );

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);

                Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
                Scene3ManagerScript.EnableMessagePanel();

                AllSucceeded = false;

                continue;
            }

            //Debug.Log(request.downloadHandler.text);

            PrintSummaryWrapper Response = ParseJson<PrintSummaryWrapper>
                                                       (
                                                            request.downloadHandler.text
                                                       );

            if (Response == null)
            {
                Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
                Scene3ManagerScript.EnableMessagePanel();

                AllSucceeded = false;

                continue;
            }

            if (Response.Prints != null)
            {
                ConfirmedPrints.Prints.AddRange(Response.Prints);
            }
        }

        Debug.Log
        (
            "Downloaded "
            + ConfirmedPrints.Prints.Count
            + " Prints."
        );

        yield return StartCoroutine
        (
            GetPrintSettings
            (
                StepSucceeded => OnComplete?.Invoke(AllSucceeded && StepSucceeded)
            )
        );

        //Debug.Log("Finished downloading Prints.");
    }
    IEnumerator GetPrintSettings(System.Action<bool> OnComplete)
    {
        //Debug.Log("Downloading Print Settings...");

        bool AllSucceeded = true;

        foreach (PrintSummary Print in ConfirmedPrints.Prints)
        {
            UnityWebRequest request = UnityWebRequest.Get
                                                      (
                                                            "https://printpal-backend.onrender.com/settings/print/"
                                                            + Print.PrintID
                                                      );

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);

                Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
                Scene3ManagerScript.EnableMessagePanel();

                AllSucceeded = false;

                continue;
            }

            //Debug.Log(request.downloadHandler.text);

            PrintSettingsSummaryWrapper Response = ParseJson<PrintSettingsSummaryWrapper>
                                                               (
                                                                    request.downloadHandler.text
                                                               );

            if (Response == null)
            {
                Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
                Scene3ManagerScript.EnableMessagePanel();

                AllSucceeded = false;

                continue;
            }

            if (Response.PrintSettings != null)
            {
                ConfirmedPrintSettings.PrintSettings.AddRange(Response.PrintSettings);
            }
        }

        Debug.Log
        (
            "Downloaded "
            + ConfirmedPrintSettings.PrintSettings.Count
            + " Print Settings."
        );

        yield return StartCoroutine
        (
            GetPrintBills
            (
                StepSucceeded => OnComplete?.Invoke(AllSucceeded && StepSucceeded)
            )
        );
    }
    IEnumerator GetPrintBills(System.Action<bool> OnComplete)
    {
        //Debug.Log("Downloading Print Bills...");

        bool AllSucceeded = true;

        foreach (PrintSummary Print in ConfirmedPrints.Prints)
        {
            UnityWebRequest request = UnityWebRequest.Get
                                                      (
                                                            "https://printpal-backend.onrender.com/bill/print/"
                                                            + Print.PrintID
                                                      );
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);

                Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
                Scene3ManagerScript.EnableMessagePanel();

                AllSucceeded = false;

                continue;
            }

            //Debug.Log(request.downloadHandler.text);

            PrintBillsSummaryWrapper Response = ParseJson<PrintBillsSummaryWrapper>
                                                            (
                                                                request.downloadHandler.text
                                                            );

            if (Response == null)
            {
                Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
                Scene3ManagerScript.EnableMessagePanel();

                AllSucceeded = false;

                continue;
            }

            if (Response.PrintBills != null)
            {
                ConfirmedPrintBills.PrintBills.AddRange(Response.PrintBills);
            }
        }

        Debug.Log
        (
            "Downloaded "
            + ConfirmedPrintBills.PrintBills.Count
            + " Print Bills."
        );

        try
        {
            BuildPrintDetails();
        }
        catch (System.Exception e)
        {
            Debug.LogError("Could not build PrintDetails: " + e);

            AllSucceeded = false;
        }

        //Debug.Log("Finished downloading everything.");

        //The whole chain has finished and the order panels exist now.
        OnComplete?.Invoke(AllSucceeded);
    }

    //Converting all orders recieved from server into PrintDetails type, for easy creation of OrderPanels.
    void BuildPrintDetails()
    {
        foreach (OrderSummary Order in ConfirmedOrders.Orders)
        {
            Order.Prints.Clear();

            foreach (PrintSummary Print in ConfirmedPrints.Prints)
            {
                if (Print.OrderID != Order.OrderID)
                    continue;

                PrintSettingsSummary Settings = null;

                foreach (PrintSettingsSummary Setting in ConfirmedPrintSettings.PrintSettings)
                {
                    if (Setting.PrintID == Print.PrintID)
                    {
                        Settings = Setting;
                        break;
                    }
                }

                PrintBillsSummary Bill = null;

                foreach (PrintBillsSummary BillInfo in ConfirmedPrintBills.PrintBills)
                {
                    if (BillInfo.PrintID == Print.PrintID)
                    {
                        Bill = BillInfo;
                        break;
                    }
                }

                if (Settings == null || Bill == null)
                {
                    continue;
                }

                PrintDetails Details = new PrintDetails();

                Details.PrintNumber = Print.PrintNumber;
                Details.PrintID = Print.PrintID;

                Details.PDFName = Print.PDFName;

                Details.Pages = Print.TotalPages;

                Details.Copies = Settings.Copies;

                Details.PageSelection =
                    (PageSelectionEnum)Settings.PageSelection;

                Details.SideSelection =
                    (SideSelectionEnum)Settings.SideSelection;

                Details.CollatedOrNot =
                    (CollatedOrNotEnum)Settings.Collated;

                Details.Orientation =
                    (OrientationEnum)Settings.Orientation;

                Details.Margin =
                    (MarginEnum)Settings.Margin;

                Details.PagesPerSheet =
                    (PagesPerSheetEnum)Settings.PagesPerSheet;

                Details.Color =
                    (ColorEnum)Settings.Color;

                Details.EffectiveSheets =
                    Bill.EffectiveSheets;

                Details.BillAmount =
                    Bill.BillAmount;

                Order.Prints.Add(Details);

                //Details.PrintOrderDetails();
            }
        }

        //Debug.Log("Successfully built PrintDetails for every order.");
        //OrderStatusManagerScript.CreateOrderStatusPanels();
        //Scene3ManagerScript.OrdersPage();
    }












    //Gettings the name of the stationery to which the order is assigned.
    [System.Serializable]
    public class GetStationeryNameRequest
    {
        public int OrderID;
    }

    [System.Serializable]
    public class GetStationeryNameResponse
    {
        public bool Success;
        public string Message;
        public string StationeryName;
    }

    public void GetStationeryNameFromOrderID(int OrderID, OrderStatus OrderStatusScript)
    {
        StartCoroutine(GetStationeryNameFromServer(OrderID, OrderStatusScript));
    }
    IEnumerator GetStationeryNameFromServer(int OrderID, OrderStatus OrderStatusScript)
    {
        GetStationeryNameRequest requestData = new GetStationeryNameRequest
        {
            OrderID = OrderID
        };

        string json = JsonUtility.ToJson(requestData);

        using (UnityWebRequest request = new UnityWebRequest("https://printpal-backend.onrender.com/order/getStationeryName", "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);

            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);

                Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
                Scene3ManagerScript.EnableMessagePanel();

                yield break;
            }

            GetStationeryNameResponse response =
                JsonUtility.FromJson<GetStationeryNameResponse>(request.downloadHandler.text);

            if (response.Success)
            {
                //Debug.Log("Stationery Name: " + response.StationeryName);

                OrderStatusScript.StationeryNameText.text = response.StationeryName;
            }
            else
            {
                Debug.LogError(response.Message);

                Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
                Scene3ManagerScript.EnableMessagePanel();
            }
        }
    }











    //Calculate bill
    public void CalculateBill
    (
        BillRequest request,
        string pdfPath,
        System.Action<BillResponse> callback
    )
    {
        StartCoroutine(Coroutine_CalculateBill
        (
            request,
            pdfPath,
            Script1.StationeryID,
            callback
        ));
    }

    IEnumerator Coroutine_CalculateBill
    (
        BillRequest request,
        string pdfPath,
        int stationeryID,
        System.Action<BillResponse> callback
    )
    {
        if (!File.Exists(pdfPath))
        {
            callback(new BillResponse
            {
                Success = false,
                Message = "PDF file not found."
            });

            Scene3ManagerScript.MessageText.text =
                "PDF could not be found, make sure all selected PDFs still exist.";

            Scene3ManagerScript.EnableMessagePanel();

            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnablePrintManager();

            yield break;
        }

        byte[] pdfBytes = File.ReadAllBytes(pdfPath);

        WWWForm form = new WWWForm();

        //--------------------------------------------------
        // PDF
        //--------------------------------------------------

        form.AddBinaryData(
            "PDF",
            pdfBytes,
            Path.GetFileName(pdfPath),
            "application/pdf"
        );

        //--------------------------------------------------
        // Stationery
        // The backend uses this to find the stationery's prices.
        //--------------------------------------------------

        form.AddField("StationeryID", stationeryID);

        //--------------------------------------------------
        // Bill Request
        //--------------------------------------------------

        form.AddField("PageSelection", request.PageSelection);
        form.AddField("PagesPerSheet", request.PagesPerSheet);
        form.AddField("SideSelection", request.SideSelection);
        form.AddField("Color", request.Color);
        form.AddField("Copies", request.Copies);

        using (UnityWebRequest webRequest = UnityWebRequest.Post(
            "https://printpal-backend.onrender.com/calculate-bill",
            form
        ))
        {
            yield return webRequest.SendWebRequest();

            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                BillResponse errorResponse;

                try
                {
                    errorResponse = JsonUtility.FromJson<BillResponse>(
                        webRequest.downloadHandler.text
                    );
                }
                catch
                {
                    errorResponse = new BillResponse
                    {
                        Success = false,
                        Message = webRequest.error
                    };
                }

                Scene3ManagerScript.MessageText.text =
                    "An error occurred, try restarting the app.";

                Scene3ManagerScript.EnableMessagePanel();

                Scene3ManagerScript.DisableAllPanels();
                Scene3ManagerScript.EnablePrintManager();

                callback(errorResponse);
                yield break;
            }

            BillResponse response = JsonUtility.FromJson<BillResponse>(
                webRequest.downloadHandler.text
            );

            callback(response);
        }
    }












    //Used for displaying the names of all registered stationeries.
    public GetStationeriesResponse StationeryResponse;
    public void GetStationeries()
    {
        StartCoroutine(Coroutine_GetStationeries());
    }
    IEnumerator Coroutine_GetStationeries()
    {
        UnityWebRequest request = new UnityWebRequest(
                                                        "https://printpal-backend.onrender.com/stationeries",
                                                        "GET"
                                                     );

        request.downloadHandler = new DownloadHandlerBuffer();

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(request.error);

            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnablePrintBillsManager();

            yield break;
        }

        //Debug.Log(request.downloadHandler.text);

        StationeryResponse =
            JsonUtility.FromJson<GetStationeriesResponse>(
                                                             request.downloadHandler.text
                                                         );

        if (!StationeryResponse.Success)
        {
            Debug.Log("Failed to fetch stationeries.");

            Scene3ManagerScript.MessageText.text = "Failed to fetch stationeries, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnablePrintBillsManager();

            yield break;
        }

        if (StationeryResponse.Stationeries == null
            ||
            StationeryResponse.Stationeries.Length == 0)
        {
            Debug.Log("No stationeries found.");

            Scene3ManagerScript.MessageText.text = "No stationeries found, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnablePrintBillsManager();

            yield break;
        }

        PopulateDropdown();

        Scene3ManagerScript.DisableAllPanels();
        Scene3ManagerScript.EnableStationeryPreferencePanel();
    }
    void PopulateDropdown()
    {
        TMP_Dropdown dropdown = UpdateStationery2Script.StationeryNameDropDown;

        dropdown.ClearOptions();

        foreach (StationeryNameSummary stationery in StationeryResponse.Stationeries)
        {
            dropdown.options.Add(
                new TMP_Dropdown.OptionData(stationery.StationeryName)
            );
        }

        dropdown.RefreshShownValue();
    }





    //Used for updating stationery info through ProfileMenu -> Stationery.
    UpdateStationeryPreferenceRequest Request = new UpdateStationeryPreferenceRequest();
    public IEnumerator UpdateStationeryPreference(int StationeryID)
    {
        //Debug.Log("Chosen StationeryID = " + StationeryID);
        //Debug.Log("User ID = " + Script1.UserID);

        Request.StationeryPreference = StationeryID;
        Request.UserID = Script1.UserID;

        string json = JsonUtility.ToJson(Request);

        byte[] raw = Encoding.UTF8.GetBytes(json);

        UnityWebRequest request = new UnityWebRequest(
                                                        "https://printpal-backend.onrender.com/update-stationeryPreference",
                                                        "POST"
                                                      );

        request.uploadHandler = new UploadHandlerRaw(raw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader(
                                    "Content-Type",
                                    "application/json"
                                );

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(request.error);

            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Scene3ManagerScript.DisableAllPanels();
            Scene3ManagerScript.EnableStationeryPreferencePanel();

            yield break;
        }

        UpdateStationeryPreferenceResponse response =
            JsonUtility.FromJson<UpdateStationeryPreferenceResponse>(
                                                                        request.downloadHandler.text
                                                                    );

        if (response.Success)
        {
            Debug.Log(response.Message);

            Script1.StationeryID = StationeryID;
            Script1.StationeryName = UpdateStationery2Script.StationeryName;

            PrintBillsManagerScript.UpdateStationeryNameInUI();

            Scene3ManagerScript.EnableInvisiblePanel();

            //This retrieve the print prices of the selected stationery.
            PrintPricesScript.Retrieve_Prices();
        }
        else
        {
            Debug.LogError(response.Message);

            Scene3ManagerScript.MessageText.text = "An error occured, try restarting the app.";
            Scene3ManagerScript.EnableMessagePanel();

            Scene3ManagerScript.DisableInvisiblePanel();
        }
    }










    public void GetStationeryPrinters
    (
        int StationeryID,
        System.Action<StationeryPrinterInfo[]> OnComplete
    )
    {
        StartCoroutine
        (
            Coroutine_GetStationeryPrinters
            (
                StationeryID,
                OnComplete
            )
        );
    }
    IEnumerator Coroutine_GetStationeryPrinters
    (
        int StationeryID,
        System.Action<StationeryPrinterInfo[]> OnComplete
    )
    {
        UnityWebRequest Request = UnityWebRequest.Get
        (
            "https://printpal-backend.onrender.com" + "/stationery/printers/" + StationeryID
        );

        yield return Request.SendWebRequest();

        if (Request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError
            (
                "Failed to retrieve stationery printers: " +
                Request.error
            );

            OnComplete?.Invoke(null);

            yield break;
        }

        Debug.Log
        (
            "Stationery Printers Response =\n" +
            Request.downloadHandler.text
        );

        GetStationeryPrintersResponse Response =
            JsonUtility.FromJson<GetStationeryPrintersResponse>
            (
                Request.downloadHandler.text
            );

        if (Response == null)
        {
            Debug.LogError
            (
                "Failed to parse stationery printers response."
            );

            OnComplete?.Invoke(null);

            yield break;
        }

        if (!Response.Success)
        {
            Debug.LogError
            (
                "Failed to retrieve stationery printers: " +
                Response.Message
            );

            OnComplete?.Invoke(null);

            yield break;
        }

        if (Response.Printers == null)
        {
            Debug.LogWarning
            (
                "Stationery printer list is null."
            );

            OnComplete?.Invoke
            (
                new StationeryPrinterInfo[0]
            );

            yield break;
        }

        OnComplete?.Invoke(Response.Printers);
    }










    //====================================
    //Getting the stationery's prices =
    //====================================

    //These are the four prices of a stationery, in rupees per printed sheet.
    //The field names must match the names the backend sends, so don't rename them.
    [System.Serializable]
    public class PricingValues
    {
        public double PriceSingleSidedColor;
        public double PriceDoubleSidedColor;
        public double PriceSingleSidedBW;
        public double PriceDoubleSidedBW;
    }

    //This is the backend's reply to GET /stationery/pricing/:StationeryID.
    //Message is only filled when something goes wrong (for example "Stationery not found.").
    [System.Serializable]
    public class PricingResponse
    {
        public bool Success;
        public string Message;

        public int StationeryID;
        public string StationeryName;

        public PricingValues Pricing;
    }


    //This function can be called from PrintPrices.cs. It starts the coroutine which gets the prices from the backend.
    //OnComplete (optional) is called with true and the prices if they were received, or with false and null if not.
    public void GetPricing
    (
        int stationeryID,
        System.Action<bool, PricingValues> OnComplete = null
    )
    {
        StartCoroutine
        (
            Coroutine_GetPricing
            (
                stationeryID,
                OnComplete
            )
        );
    }


    //This gets the prices of one stationery from the backend.
    IEnumerator Coroutine_GetPricing
    (
        int stationeryID,
        System.Action<bool, PricingValues> OnComplete
    )
    {
        using (UnityWebRequest request = UnityWebRequest.Get(
            "https://printpal-backend.onrender.com/stationery/pricing/" + stationeryID))
        {
            yield return request.SendWebRequest();

            //Reading the backend's reply. If it wasn't JSON, response stays null.
            PricingResponse response = null;

            try
            {
                response = JsonUtility.FromJson<PricingResponse>(
                    request.downloadHandler.text
                );
            }
            catch
            {
                //The reply wasn't JSON.
            }

            if (request.result == UnityWebRequest.Result.Success && response != null && response.Success && response.Pricing != null)
            {
                //Debug.Log("Prices received.");

                OnComplete?.Invoke(true, response.Pricing);
            }
            else
            {
                //Using the backend's message if it sent one.
                string errorMessage = request.error;

                if (response != null && !string.IsNullOrEmpty(response.Message))
                {
                    errorMessage = response.Message;
                }

                Debug.LogError("Getting prices failed: " + errorMessage);

                OnComplete?.Invoke(false, null);
            }
        }
    }











    //New stuff =
    // Home page refreshing stuff

    private Coroutine HomePageRefreshCoroutine;

    private bool IsRefreshingHomePage = false;

    public void StartHomePageRefreshing()
    {
        if (HomePageRefreshCoroutine != null) return;

        HomePageRefreshCoroutine = StartCoroutine(Coroutine_HomePageRefreshing());
    }

    public void StopHomePageRefreshing()
    {
        if (HomePageRefreshCoroutine == null) return;

        StopCoroutine(HomePageRefreshCoroutine);

        HomePageRefreshCoroutine = null;
    }

    IEnumerator Coroutine_HomePageRefreshing()
    {
        while (true)
        {
            // Don't start another refresh while one is already running.
            if (!IsRefreshingHomePage)
            {
                IsRefreshingHomePage = true;

                Get_OrderInfo();

                // Wait until Update_OrderInfo() finishes.
                while (IsRefreshingHomePage)
                {
                    yield return null;
                }
            }

            yield return new WaitForSeconds(5f);
        }
    }

    private void Get_OrderInfo()
    {
        StartCoroutine(Coroutine_Get_OrderInfo());
    }

    private IEnumerator Coroutine_Get_OrderInfo()
    {
        //Another download is already running ( e.g. the user just opened Active Orders ). Skip this refresh, the next one will catch up.
        if (OrdersDownloading)
        {
            IsRefreshingHomePage = false;

            yield break;
        }

        IsRefreshingHomePage = true;

        bool Success = false;
        yield return StartCoroutine
        (
            GetOrders
            (
                Result => Success = Result
            )
        );

        if (!Success)
        {
            RefreshFailed();

            IsRefreshingHomePage = false;

            yield break;
        }


        //Notification generation function.


        //The user is already looking at the page, so only the panels are brought up to date.
        //( OrdersPage() is NOT called here anymore, it disables and re-enables every panel, which made the screen flicker every refresh. )
        if (Scene3ManagerScript.Is_ActiveOrdersPage_Active())
        {
            OrderStatusManagerScript.Create_ActiveOrdersStatus_Panels();
        }
        else if (Scene3ManagerScript.Is_OrderHistoryPage_Active())
        {
            OrderStatusManagerScript.Create_OrderHistoryStatus_Panels();
        }

        IsRefreshingHomePage = false;
    }

    private void RefreshFailed()
    {
        //Only tells the user. It must not call DisableAllPanels(), that would blank whatever page the user is on because of one failed background refresh.
        Scene3ManagerScript.MessageText.text = "Something went wrong, try again later.";
        Scene3ManagerScript.EnableMessagePanel();
    }







    public bool Does_ActiveOrdersExist()
    {
        foreach(OrderSummary Order in ConfirmedOrders.Orders)
        {
            if(Order.Status == 0 || Order.Status == 1 || Order.Status == 3)
            {
                return true;
            }
        }

        return false;
    }

    public bool Does_OrderHistoryExist()
    {
        foreach (OrderSummary Order in ConfirmedOrders.Orders)
        {
            if (Order.Status == 2)
            {
                return true;
            }
        }

        return false;
    }
}