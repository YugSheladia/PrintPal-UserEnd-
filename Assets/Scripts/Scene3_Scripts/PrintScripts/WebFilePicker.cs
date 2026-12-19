//namespaces =
using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;





//Lets a customer choose a PDF in the WEB build ( WebGL ).
//
//How it works =
//1. PickPDF() asks the browser to open its 'choose a file' window ( through WebFilePicker.jslib ).
//2. The browser gives back a temporary address for the chosen file ( a 'blob' address ) and its name.
//3. This script downloads the file's bytes from that address, saves them as a real file inside the web build's
//   own file system ( persistentDataPath ), and calls OnComplete with that file's path.
//
//So the rest of the app can keep working with a normal file path, like on Windows and phones.
//
//This object creates itself the first time PickPDF() is called, so nothing has to be added to the scene.
public class WebFilePicker : MonoBehaviour
{
    //The biggest PDF accepted. Bigger files are refused so the browser doesn't run out of memory.
    const long MaxPDFBytes = 50L * 1024L * 1024L;

    static WebFilePicker Instance;
    static Action<string> OnPicked;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    static extern void PrintPal_OpenPDFPicker(string ObjectName, string MethodName);

    [DllImport("__Internal")]
    static extern void PrintPal_RevokeURL(string Url);
#endif





    //Opens the browser's file window. OnComplete gets the path of the saved PDF, or null if nothing was picked / it failed.
    //Must be called from a button click ( browsers only allow the window right after the user taps ).
    public static void PickPDF(Action<string> OnComplete)
    {
        OnPicked = OnComplete;

        if (Instance == null)
        {
            GameObject Obj = new GameObject("WebFilePicker");

            DontDestroyOnLoad(Obj);

            Instance = Obj.AddComponent<WebFilePicker>();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        PrintPal_OpenPDFPicker(Instance.gameObject.name, nameof(OnFileChosen));
#else
        Debug.LogWarning("WebFilePicker only works in a WebGL build.");

        Finish(null);
#endif
    }



    //Called by the browser ( through SendMessage ) with "blobAddress|fileName", or "" if nothing was chosen.
    public void OnFileChosen(string Message)
    {
        if (string.IsNullOrEmpty(Message))
        {
            Debug.Log("No file selected.");

            Finish(null);
            return;
        }

        int Separator = Message.IndexOf('|');

        if (Separator <= 0)
        {
            Debug.LogWarning("WebFilePicker: unexpected message from the browser.");

            Finish(null);
            return;
        }

        string Url = Message.Substring(0, Separator);
        string FileName = Message.Substring(Separator + 1);

        StartCoroutine(Coroutine_ReadFile(Url, FileName));
    }



    IEnumerator Coroutine_ReadFile(string Url, string FileName)
    {
        using (UnityWebRequest Request = UnityWebRequest.Get(Url))
        {
            yield return Request.SendWebRequest();

#if UNITY_WEBGL && !UNITY_EDITOR
            PrintPal_RevokeURL(Url);
#endif

            if (Request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Couldn't read the chosen file: " + Request.error);

                Finish(null);
                yield break;
            }

            byte[] Bytes = Request.downloadHandler.data;

            if (Bytes == null || Bytes.Length == 0)
            {
                Debug.LogWarning("The chosen file is empty.");

                Finish(null);
                yield break;
            }

            if (Bytes.LongLength > MaxPDFBytes)
            {
                Debug.LogWarning("The chosen PDF is too big ( " + Bytes.LongLength + " bytes ).");

                Finish(null);
                yield break;
            }

            string SafeName = MakeSafeFileName(FileName);

            if (!SafeName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning("The chosen file is not a PDF: " + FileName);

                Finish(null);
                yield break;
            }

            try
            {
                string Folder = Path.Combine(Application.persistentDataPath, "WebPicked");

                Directory.CreateDirectory(Folder);

                string Path_ = Path.Combine(Folder, SafeName);

                File.WriteAllBytes(Path_, Bytes);

                Finish(Path_);
            }
            catch (Exception Error)
            {
                Debug.LogError("Couldn't save the chosen PDF: " + Error.Message);

                Finish(null);
            }
        }
    }



    //Removes anything from a file name which can't be used in a path.
    static string MakeSafeFileName(string FileName)
    {
        string Name = Path.GetFileName(FileName ?? "");

        foreach (char Bad in Path.GetInvalidFileNameChars())
        {
            Name = Name.Replace(Bad, '_');
        }

        return Name;
    }



    static void Finish(string Path)
    {
        Action<string> Callback = OnPicked;

        OnPicked = null;

        Callback?.Invoke(Path);
    }
}