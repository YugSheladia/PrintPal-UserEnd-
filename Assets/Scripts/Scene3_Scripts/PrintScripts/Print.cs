//Scrtip4

using TMPro;
using UnityEngine;
using System.IO;


public class Print : MonoBehaviour
{
    [Header("Scene5Manager stuff")]
    Scene3Manager Scene3ManagerScript;
    Scene3_Backend Scene3_BackendScript;


    [Header("PrintManager stuff")]
    PrintManager PrintManagerScript;


    [Header("Print stuff")]
    [SerializeField] private TMP_Text PrintNumberText;
    [SerializeField] private TMP_Text PDFNameText;


    [Header("PrintSettings stuff")]
    [SerializeField] private GameObject PrintSettingsPrefab;
    private Transform PrintSettingsParentTransform;
    GameObject PrintSettingsObject;
    PrintSettings PrintSettingsScript;


    [Header("Other stuff")]
    private PrintDetails PrintDetailsObject;



    [SerializeField] public GameObject PDFNotAttachedPanel;
    [SerializeField] public GameObject PDFAttachedPanel;





    //functions called by PrintManager ->
    public void InitializeRequiredScripts(
                                            Scene3Manager Scene3ManagerScript,
                                            Scene3_Backend Scene3_BackendScript,
                                            PrintManager PrintManagerScript,
                                            Transform PrintSettingsParentTransform
                                         )
    {
        this.Scene3ManagerScript = Scene3ManagerScript;
        this.Scene3_BackendScript = Scene3_BackendScript;
        this.PrintManagerScript = PrintManagerScript;
        this.PrintSettingsParentTransform = PrintSettingsParentTransform;
    }
    public void SetOrderData(PrintDetails PrintData)
    {
        this.PrintDetailsObject = PrintData;
    }
    public void SetPrintNumberInUI()
    {
        PrintNumberText.text = (PrintDetailsObject.PrintNumber + 1).ToString();
    }
    public PrintDetails GetOrderData()
    {
        return PrintDetailsObject;
    }



    public void ClickedSelectPDFFile()
    {
        SelectPDF();
    }
    //Which way a PDF is picked depends on the device =
    //
    //Computers ( Windows / Mac / Linux, and the Unity Editor ) = a normal 'Open file' window.
    //                                                            Needs the 'UnityStandaloneFileBrowser' package, and the
    //                                                            scripting define PRINTPAL_SFB ( Project Settings > Player ).
    //Phones ( Android / iOS )                                 = the phone's own file picker ( NativeFilePicker ).
    //Web build ( WebGL )                                      = the browser's file window ( WebFilePicker ).
    //
    //Every way ends in PDFPicked(), so what happens after a PDF is chosen is written only once.
    public void SelectPDF()
    {
#if (UNITY_EDITOR || UNITY_STANDALONE) && PRINTPAL_SFB

        SelectPDF_Computer();

#elif UNITY_ANDROID || UNITY_IOS

        SelectPDF_Phone();

#elif UNITY_WEBGL

        SelectPDF_Web();

#else

        Debug.LogWarning("Picking a PDF is not set up for this platform yet.");

#endif
    }



#if (UNITY_EDITOR || UNITY_STANDALONE) && PRINTPAL_SFB

    private void SelectPDF_Computer()
    {
        //Title, start folder ( "" = the last one used ), extension, multiple files.
        string[] Paths = SFB.StandaloneFileBrowser.OpenFilePanel("Select a PDF", "", "pdf", false);

        //Closing the window without choosing gives an empty list.
        if (Paths == null || Paths.Length == 0)
        {
            Debug.Log("No file selected.");
            return;
        }

        PDFPicked(Paths[0]);
    }

#endif



#if UNITY_ANDROID || UNITY_IOS

    private void SelectPDF_Phone()
    {
        //Android wants a MIME type, iOS wants a UTI ( "com.adobe.pdf" ), so both are given.
        string[] AllowedTypes;

#if UNITY_IOS
        AllowedTypes = new string[] { "com.adobe.pdf" };
#else
        AllowedTypes = new string[] { "application/pdf" };
#endif

        NativeFilePicker.PickFile(
            (path) =>
            {
                if (string.IsNullOrEmpty(path))
                {
                    Debug.Log("No file selected.");
                    return;
                }

                PDFPicked(path);
            },
            AllowedTypes);
    }

#endif



#if UNITY_WEBGL

    //The web build uses the browser's own file window ( see WebFilePicker.cs ). The PDF is saved inside the web build's
    //file system, and its path is handed to PDFPicked() like on the other platforms.
    private void SelectPDF_Web()
    {
        WebFilePicker.PickPDF
        (
            (path) =>
            {
                if (string.IsNullOrEmpty(path))
                {
                    Debug.Log("No file selected.");
                    return;
                }

                PDFPicked(path);
            }
        );
    }

#endif



    //Called by every way of picking a PDF, with the path of the chosen file.
    private void PDFPicked(string path)
    {
        //A phone's picker can hand over any file type ( and a window on a computer can be made to ), so this is checked here.
        if (!File.Exists(path) || !path.EndsWith(".pdf", System.StringComparison.OrdinalIgnoreCase))
        {
            //( Only logged. Show a message to the customer here, with whatever message panel your customer app has. )
            Debug.LogWarning("The chosen file is not a PDF: " + path);

            return;
        }

        //Debug.Log("Selected PDF:");
        //Debug.Log(path);

        PrintDetailsObject.PDFFilePath = path;
        PrintDetailsObject.PDFName = Path.GetFileName(path);

        PDFNameText.text = Path.GetFileName(path);

        PDFNotAttachedPanel.SetActive(false);
        PDFAttachedPanel.SetActive(true);
    }




    public void ClickedPrintSettingsButton()
    {
        if (PrintSettingsObject)
        {

        }
        else
        {
            PrintSettingsObject = Instantiate(PrintSettingsPrefab, PrintSettingsParentTransform);
            PrintSettingsScript = PrintSettingsObject.GetComponent<PrintSettings>();

            PrintSettingsScript.InitialiseScene5ManagerScript(Scene3ManagerScript);
            PrintSettingsScript.SetPrintScript(this);
        }

        Scene3ManagerScript.DisableAllPanels();
        EnablePrintSettings();

        //Scene3ManagerScript.DisablePrintManager();
    }
    public void EnablePrintSettings()
    {
        PrintSettingsObject.SetActive(true);
    }
    public void DisablePrintSettings()
    {
        PrintSettingsObject.SetActive(false);
    }



    public void ClickedRemoveOrderButton()
    {
        if (PrintSettingsScript != null)
        {
            Destroy(PrintSettingsScript.gameObject);
        }

        PrintManagerScript.RemoveOrder(this);

        Destroy(gameObject);
    }




    public void DestroyOrderSettingsObject()
    {
        if (PrintSettingsObject != null)
        {
            Destroy(PrintSettingsObject);
        }
    }
}


/*
 * Template height = Height of the dropdown popup.
 * 
 * Item height = Height of each option, and decides how close each items are to each other.
 * 
 * Content height = It is an invisible container containing all items.
 * Consider each item height = 80 px, and there are 5 such items... then 5*80 = 400 px
 * Therefore Content height should be = 400 px.
 * 
 * Example -
 * DropDownObject height = 100
 * font size = 48
 * 
 * Template height = 200
 * Content = 100
 * Item = 100
*/